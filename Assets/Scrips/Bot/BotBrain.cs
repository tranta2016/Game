using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Combat;
using RunMap;
using TMPro;
using UnityEngine;

namespace GameBot
{
    /// <summary>
    /// "Bộ não" bot: chọn ô trên bản đồ, nước đi trong trận, và bấm nút trong Shop / Rương / Rest / Event / thưởng (MapPanel thật).
    /// Dùng chung cho AutoPlayBot (Editor, đo cân bằng, pause = 0) và AutoPlayer (Game.exe -autoplay, nghỉ giữa các nước để xem).
    /// note(kind, text) ghi lại lựa chọn: "card", "gear", "removed", "rest", "event", "epiphany" (text "divine" nếu là Divine).
    /// </summary>
    internal static class BotBrain
    {
        const float PanelTimeout = 30f;   // giây thật chờ rương mở xong

        // ───────────────────────── Tình trạng run ─────────────────────────

        public static float HpRatio() => RunState.PartyHp <= 0 || RunState.PartyMaxHp <= 0 ? 1f : (float)RunState.PartyHp / RunState.PartyMaxHp;
        public static float MaxSanity() => RunState.Sanity == null ? 0f : RunState.Sanity.Max();
        public static bool AnyInsane() => RunState.Insane != null && RunState.Insane.Any(x => x);
        public static int TotalScars() => RunState.Scars?.Sum() ?? 0;

        public static MapNode ChooseNode(List<MapNode> options)
        {
            float hp = HpRatio(), san = AnyInsane() ? 1f : MaxSanity();
            float Score(NodeType t) => t switch
            {
                NodeType.Treasure => 10f,
                NodeType.Rest => hp < 0.65f || san >= 0.6f ? 9f : 2f,
                NodeType.Elite => hp > 0.75f ? 7f : hp > 0.5f ? 3f : -5f,
                NodeType.Shop => RunState.Gold >= 120 ? 6f : 1f,
                NodeType.Combat => hp > 0.4f ? 5f : 2f,
                NodeType.Event => 4f,
                _ => 0f,
            };
            return options.OrderByDescending(n => Score(n.type)).ThenBy(n => n.col).First();
        }

        // ───────────────────────── Trận ─────────────────────────

        /// <summary>Nước đi tiếp theo trong lượt: Ultimate (ult >= 0) hoặc một lá (card != null). Cả hai trống = kết thúc lượt.</summary>
        public static void NextMove(CombatManager cm, out int ult, out CardObject card, out Enemy target)
        {
            var alive = cm.enemies.Where(e => !e.IsDead).ToList();
            int need = Mathf.Max(0, alive.Sum(Incoming) - cm.party.block);
            card = null;
            target = null;
            ult = ChooseUlt(cm, need);
            if (ult >= 0) return;
            float bestScore = 0f;
            foreach (var c in cm.hand)
            {
                var d = c.Shown;
                if (d.cost > cm.energy) continue;
                float v = Value(cm, d, alive, need, out var t);
                float s = v / (d.cost + 0.5f);
                if (v > 2f && s > bestScore) { card = c; target = t; bestScore = s; }
            }
        }

        public static int Incoming(Enemy e) =>
            !e.IsDead && e.current.type == IntentType.Attack ? e.AttackDamage() * Mathf.Max(1, e.current.times) : 0;

        static int ChooseUlt(CombatManager cm, int need)
        {
            for (int i = 0; i < HeroInfo.Count; i++) if (cm.CanUseUlt(i) && cm.heroes[i].freeUlt) return i;
            bool lyra = cm.heroes.Any(h => h.insane || h.sanity >= 60f) || cm.party.hp < cm.party.maxHp * 0.5f;
            if (cm.CanUseUlt((int)Hero.Lyra) && lyra) return (int)Hero.Lyra;
            if (cm.CanUseUlt((int)Hero.Brann) && need >= 12) return (int)Hero.Brann;
            if (cm.CanUseUlt((int)Hero.Kael)) return (int)Hero.Kael;   // cost 5 = đầy thanh, để lâu là phí
            return -1;
        }

        /// <summary>Giá trị đánh lá này ngay bây giờ (đơn vị ~ 1 sát thương có ích).</summary>
        static float Value(CombatManager cm, CardData d, List<Enemy> alive, int need, out Enemy target)
        {
            target = null;
            if (d.isDebuff) return 40f;   // Dread: đánh sớm để hồi tỉnh, giữ lại thì mất máu
            if (d.exhaust && d.damage == 0 && d.block == 0) return 2.5f;   // Brine: dọn khi dư Energy
            float v = 0f;
            var gear = d.neutral ? HeroGear.None : RunState.GearOf(d.owner);
            int hits = d.Hits(cm.combo);
            if ((d.damage > 0 || d.blockDamage) && alive.Count > 0)
            {
                int per = d.DamageAt(cm.combo, cm.party.block) + cm.party.strength + gear.Damage;
                if (cm.party.weak > 0) per = Mathf.FloorToInt(per * 0.75f);
                if (d.hitAll) foreach (var e in alive) v += HitValue(e, per, hits) + BleedValue(d, e, hits);
                else
                {
                    float best = float.MinValue;
                    foreach (var e in alive)
                    {
                        float hv = HitValue(e, per, hits) + BleedValue(d, e, hits);
                        if (hv > best) { best = hv; target = e; }
                    }
                    v += best;
                }
            }
            if (d.target == TargetMode.SingleEnemy && target == null)
                target = d.doubleBleed ? alive.OrderByDescending(e => e.bleed).FirstOrDefault()
                                       : alive.OrderByDescending(Incoming).FirstOrDefault();
            if (d.doubleBleed && target != null) v += target.bleed * 1.5f;
            if (d.vulnerable > 0)
                foreach (var e in alive)
                    if (d.hitAll || e == target) v += d.vulnerable * 3f;

            // Đỡ đòn: biết trước ai bị đánh → Block quý hơn khi người bị nhắm đang gần điên
            bool risky = alive.Any(e => Incoming(e) > 0 && cm.TargetOf(e).sanity >= 60f);
            if (d.block > 0)
            {
                int b = d.block + gear.Block;
                v += Mathf.Min(b, need) * (risky ? 1.6f : 1.3f) + Mathf.Max(0, b - need) * 0.15f;
            }
            if (d.weak > 0)
                foreach (var e in alive)
                    if (d.hitAll || e == target) v += Incoming(e) * 0.25f + d.weak;
            if (d.thorns > 0) v += d.thorns * alive.Where(e => Incoming(e) > 0).Sum(e => Mathf.Max(1, e.current.times)) * 0.9f;
            if (d.ward > 0)
            {
                float sanityIncoming = need * 4.5f + alive.Where(e => e.current.type == IntentType.Scream).Sum(e => e.current.value * 3f);
                v += Mathf.Min(d.ward, sanityIncoming) * 0.35f;
            }
            if (d.taunt)
            {
                var brann = cm.heroes[(int)Hero.Brann];
                foreach (var e in alive)
                    if (Incoming(e) > 0 && cm.TargetOf(e) != brann && cm.TargetOf(e).sanity > brann.sanity + 15f)
                        v += Incoming(e) * 0.4f;
            }
            v += d.blockPerTurn * 5f + d.wardPerTurn * 2.5f;
            if (d.sanitySelf > 0) v -= d.sanitySelf * (cm.heroes[(int)d.owner].sanity >= 60f ? 1.5f : 0.3f);
            v += d.strength * 6f;
            v += Mathf.Min(d.heal, cm.party.maxHp - cm.party.hp) * 0.7f;
            foreach (var h in cm.heroes) v += SanityValue(h, d.sanityAll);
            if (d.sanityTop > 0) v += SanityValue(cm.heroes.OrderByDescending(h => h.sanity).First(), d.sanityTop) * 1.2f;
            v += d.draw * 3f + d.energy * 4.5f + d.addCombo * 1.5f;
            if (d.ComboActive(cm.combo)) v += d.comboDraw * 3f + d.comboEnergy * 4.5f;
            return v;
        }

        static float HitValue(Enemy e, int per, int hits)
        {
            if (e.vulnerable > 0) per = Mathf.FloorToInt(per * 1.5f);
            int through = Mathf.Max(0, Mathf.Max(0, per) * hits - e.block);
            bool kill = through >= e.hp;
            return Mathf.Min(through, e.hp) + (kill ? 8f + Incoming(e) * 1.5f : 0f);
        }

        static float BleedValue(CardData d, Enemy e, int hits) => d.bleed > 0 ? d.bleed * hits * 1.5f : 0f;

        static float SanityValue(HeroUnit h, float amount)
        {
            if (amount <= 0 || h.sanity <= 0) return 0f;
            float w = h.insane ? 0.8f : h.sanity >= 60f ? 0.5f : 0.25f;
            return Mathf.Min(amount, h.sanity) * w;
        }

        // ───────────────────────── Đánh giá lá / đồ (ngoài trận) ─────────────────────────

        /// <summary>Giá trị "trung bình" của lá, dùng để chọn thưởng, Epiphany, mua bán.</summary>
        public static float CardValue(CardData d)
        {
            if (d.isDebuff || d.exhaust) return 0f;
            float all = d.hitAll ? 2f : 1f;
            float dmg = (d.blockDamage ? 10f : d.DamageAt(2)) * d.Hits(2) * all;
            float v = dmg + d.block + d.weak * 4f * all + d.strength * 7f + d.heal * 0.8f
                      + d.sanityAll * 0.6f + d.sanityTop * 0.4f + d.draw * 4f + d.energy * 5f + d.addCombo * 2f
                      + (d.retain ? 2f : 0f) + d.comboDraw * 2f + d.comboEnergy * 2.5f
                      + d.vulnerable * 4f * all + d.bleed * d.Hits(2) * 2f + (d.doubleBleed ? 8f : 0f)
                      + d.thorns * 2f + d.ward * 0.8f + (d.taunt ? 4f : 0f)
                      + d.blockPerTurn * 6f + d.wardPerTurn * 3f - d.sanitySelf * 0.5f;
            return v / (d.cost + 0.5f);
        }

        public static float DeckAverage() => RunState.Deck == null || RunState.Deck.Count == 0 ? 0f : RunState.Deck.Average(CardValue);

        /// <summary>Lá bừng tỉnh giữa trận (CombatManager.AutoEpiphany): biến thể tốt nhất.</summary>
        public static CardData PickEpiphany(List<CardData> options) => options.OrderByDescending(CardValue).First();

        static float SetBonus(int pieces) => pieces >= 3 ? 16f : pieces >= 2 ? 8f : 0f;

        static float GearValue(EquipmentData e, Hero h)
        {
            if (e == null) return 0f;
            var deck = RunState.Deck ?? new List<CardData>();
            int attacks = deck.Count(c => !c.neutral && c.owner == h && (c.damage > 0 || c.blockDamage));
            int blocks = deck.Count(c => !c.neutral && c.owner == h && c.block > 0);
            return e.damage * (1.5f + attacks * 0.6f) + e.block * (1f + blocks * 0.6f) + e.hp * 0.6f
                   + e.sanityResist * 40f + (e.fx != ItemFx.None ? 8f : 0f);
        }

        /// <summary>Người mặc tốt nhất cho món đồ và lợi ích so với món đang mặc (tính cả thưởng set).</summary>
        public static (Hero hero, float gain) BestWearer(EquipmentData e)
        {
            Hero bestH = Hero.Kael;
            float best = float.MinValue;
            for (int i = 0; i < HeroInfo.Count; i++)
            {
                var h = (Hero)i;
                if (!e.CanEquip(h)) continue;
                var old = RunState.GearOf(h)[e.slot];
                float gain = GearValue(e, h) - GearValue(old, h);
                if (e.set != null && old?.set != e.set)
                {
                    int n = RunState.SetCount(e.set);
                    gain += SetBonus(n + 1) - SetBonus(n);
                }
                if (old?.set != null && old.set != e.set)
                {
                    int n = RunState.SetCount(old.set);
                    gain += SetBonus(n - 1) - SetBonus(n);
                }
                if (gain > best) { best = gain; bestH = h; }
            }
            return (bestH, best);
        }

        // ───────────────────────── Phòng (MapPanel đã mở) ─────────────────────────

        /// <summary>Nghỉ giữa hai lần bấm: 0 = một frame (đo cân bằng), > 0 = giây (demo để người xem theo kịp).</summary>
        static object Wait(float pause) => pause > 0f ? new WaitForSeconds(pause) : null;

        static MapPanel.Item Option(MapPanel p, string title) => p.items.Find(it =>
            it.card == null && it.gear == null && it.go != null &&
            it.go.GetComponentInChildren<TMP_Text>().text.StartsWith($"<b>{title}</b>"));

        static bool Click(MapPanel.Item it)
        {
            if (it == null || !it.button.interactable) return false;
            it.button.onClick.Invoke();
            return true;
        }

        /// <summary>Bấm nút rời / bỏ qua của panel nếu nó đang hiện.</summary>
        public static void Leave(MapPanel p)
        {
            if (p.leaveButton.gameObject.activeInHierarchy) p.leaveButton.onClick.Invoke();
        }

        /// <summary>Đang có món đồ bày ra: bấm vào rồi chọn người mặc, hoặc bỏ qua nếu không lợi.</summary>
        public static IEnumerator OfferGear(MapPanel p, MapPanel.Item it, float pause, Action<string, string> note)
        {
            var (hero, gain) = BestWearer(it.gear);
            if (gain < 1f)
            {
                Leave(p);
                yield break;
            }
            Click(it);
            yield return Wait(pause);
            if (!p.chooser.activeSelf) yield break;
            note?.Invoke("gear", $"{it.gear.name}→{hero}");
            p.columns[(int)hero].button.onClick.Invoke();
            yield return Wait(pause);
        }

        /// <summary>Rương vừa mở (OpenChest): bấm mở nắp, đợi đồ hiện ra, lấy món đáng lấy.</summary>
        public static IEnumerator Chest(MapPanel p, float pause, Action<string, string> note)
        {
            p.chestButton.onClick.Invoke();
            for (float t = 0f; p.items.Count == 0 && p.IsOpen && t < PanelTimeout; t += Time.unscaledDeltaTime) yield return null;
            yield return Wait(pause);
            var gear = p.items.Find(x => x.gear != null);
            if (gear != null) yield return OfferGear(p, gear, pause, note);
            else yield return PickCard(p, pause, note);
        }

        /// <summary>Đang bày lá để chọn 1 (rương, thưởng sau trận): lấy lá tốt nhất nếu không làm loãng bộ bài, không thì Skip.</summary>
        public static IEnumerator PickCard(MapPanel p, float pause, Action<string, string> note)
        {
            var best = p.items.Where(x => x.card != null).OrderByDescending(x => CardValue(x.card)).FirstOrDefault();
            if (best != null && CardValue(best.card) > DeckAverage() - 0.5f)
            {
                note?.Invoke("card", best.card.title);
                Click(best);
            }
            else Leave(p);
            yield return Wait(pause);
        }

        public static IEnumerator Shop(MapPanel p, float pause, Action<string, string> note)
        {
            yield return Wait(pause);
            // Dịch vụ bỏ lá: bỏ lá yếu nhất nếu nó kéo bộ bài xuống rõ rệt
            var worst = RunState.Deck.Where(c => !c.isDebuff).OrderBy(CardValue).FirstOrDefault();
            if (worst != null && RunState.Deck.Count > 15 && CardValue(worst) < DeckAverage() - 1f
                && Click(Option(p, "Remove a card")))
            {
                yield return Wait(pause);
                var pick = p.items.Where(x => x.card != null).OrderBy(x => CardValue(x.card)).FirstOrDefault();
                if (pick != null) { note?.Invoke("removed", $"{pick.card.title} (shop)"); Click(pick); }
                yield return Wait(pause);
            }

            for (int k = 0; k < 7; k++)
            {
                float avg = DeckAverage();
                MapPanel.Item pick = null;
                float pickScore = 0f;
                foreach (var it in p.items)
                {
                    if (it.sold || it.price > RunState.Gold || (it.card == null && it.gear == null)) continue;
                    float value = it.gear != null ? BestWearer(it.gear).gain - 5f : (CardValue(it.card) - avg) * 4f - 4f;
                    float score = value / it.price;
                    if (value > 0f && score > pickScore) { pick = it; pickScore = score; }
                }
                if (pick == null) break;
                if (pick.card != null) note?.Invoke("card", pick.card.title);
                if (pick.gear != null) yield return OfferGear(p, pick, pause, note);
                else Click(pick);
                yield return Wait(pause);
            }
        }

        public static IEnumerator Rest(MapPanel p, float pause, Action<string, string> note)
        {
            yield return Wait(pause);
            string choice = HpRatio() < 0.55f ? "Rest" : AnyInsane() || MaxSanity() >= 0.5f || TotalScars() >= 2 ? "Therapy" : "Epiphany";
            if (choice == "Epiphany")
            {
                Click(Option(p, "Epiphany"));
                yield return Wait(pause);
                if (!p.items.Exists(x => x.card != null)) choice = "Rest";   // không còn lá bừng tỉnh được
                else yield return AwakenPick(p, pause, note);
            }
            if (choice != "Epiphany") Click(Option(p, choice));
            note?.Invoke("rest", choice);
            yield return Wait(pause);
        }

        /// <summary>Đang hiện danh sách lá để bừng tỉnh: chọn lá được lợi nhất, rồi biến thể tốt nhất.</summary>
        static IEnumerator AwakenPick(MapPanel p, float pause, Action<string, string> note)
        {
            var card = p.items.Where(x => x.card != null)
                .OrderByDescending(x => CardLibrary.AllVariants(x.card.title).Max(CardValue) - CardValue(x.card)).FirstOrDefault();
            if (card == null) yield break;
            Click(card);
            yield return Wait(pause);
            var form = p.items.Where(x => x.card != null).OrderByDescending(x => CardValue(x.card)).FirstOrDefault();
            if (form != null)
            {
                note?.Invoke("epiphany", form.card.divine ? "divine" : "");
                Click(form);
            }
            yield return Wait(pause);
        }

        public static IEnumerator Event(MapPanel p, float pause, Action<string, string> note)
        {
            yield return Wait(pause);
            string title = p.titleText.text;
            string did = "leave";
            if (title.Contains("Chapel"))
            {
                int insane = RunState.Insane == null ? -1 : Array.FindIndex(RunState.Insane, x => x);
                // Cầu nguyện cho người nặng nhất: Sanity + 10% mỗi sẹo
                int top = RunState.Sanity == null ? -1 : Enumerable.Range(0, HeroInfo.Count)
                    .OrderByDescending(i => RunState.Sanity[i] + RunState.ScarCount(i) * 0.1f).First();
                bool prayWorth = top >= 0 && (MaxSanity() >= 0.5f || RunState.ScarCount(top) >= 2);
                if (insane >= 0 && Click(Option(p, "Exorcism")))
                {
                    yield return Wait(pause);
                    if (Click(Option(p, HeroInfo.Name((Hero)insane)))) did = "exorcism";
                }
                else if (prayWorth && Click(Option(p, "Pray")))
                {
                    yield return Wait(pause);
                    if (Click(Option(p, HeroInfo.Name((Hero)top)))) did = "pray";
                }
            }
            else if (title.Contains("Smith"))
            {
                if (RunState.Gold >= 80 && RunState.Deck.Any(CardLibrary.CanAwaken) && Click(Option(p, "Awaken")))
                {
                    yield return Wait(pause);
                    yield return AwakenPick(p, pause, note);
                    did = "awaken";
                }
                else if (RunState.Gold >= 50 && RunState.Deck.Count > 14 && Click(Option(p, "Forget")))
                {
                    yield return Wait(pause);
                    var worst = p.items.Where(x => x.card != null).OrderBy(x => CardValue(x.card)).FirstOrDefault();
                    if (worst != null) { note?.Invoke("removed", worst.card.title); Click(worst); did = "forget"; }
                }
            }
            note?.Invoke("event", $"{title}: {did}");
            yield return Wait(pause);
        }
    }
}
