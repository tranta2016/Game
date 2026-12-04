using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Combat;
using NUnit.Framework;
using RunMap;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Bot tự chơi trọn run (map → phòng → trận → boss) bằng code game thật, ghi số liệu cân bằng.
/// Trận: CombatManager thật. Shop/Rương/Rest/Event: MapPanel thật, bot "bấm nút" thay người.
/// Chạy riêng (lâu): unity test "D:/Unity/Game" --mode EditMode --filter AutoPlayBot --timeout 7200
/// Báo cáo: Logs/bot_report.md (+ Logs/bot_runs.json). Không đụng save thật, trả lại cờ gợi ý (Hints).
/// </summary>
public class AutoPlayBot
{
    const int FirstSeed = 1000, StartGold = 100;
    static readonly int Runs = int.TryParse(Environment.GetEnvironmentVariable("BOT_RUNS"), out var r) && r > 0 ? r : 30;
    const float Speed = 100f;            // Time.timeScale tối đa Unity cho phép
    const float StuckSeconds = 120f;     // thời gian thật tối đa chờ một bước trước khi coi là kẹt
    const int MaxTurns = 60;

    static readonly string[] HintIds = { "play", "intent", "endturn", "ultimate" };
    readonly Dictionary<string, int> savedHints = new Dictionary<string, int>();

    // ───────────────────────── Số liệu ─────────────────────────

    [Serializable]
    class FightLog
    {
        public string group, type;
        public int floor, hpBefore, hpAfter, maxHp, turns, insane, ults;
        public bool won;
    }

    [Serializable]
    class RunLog
    {
        public int seed, floor, insane, ults, epiphanies, divines, goldEnd, deckEnd, scarsEnd;
        public bool won;
        public string endedBy = "", aborted = "";
        public float seconds;
        public List<FightLog> fights = new List<FightLog>();
        public List<string> rooms = new List<string>(), restChoices = new List<string>(), events = new List<string>();
        public List<string> cardsAdded = new List<string>(), gear = new List<string>(), removed = new List<string>();
    }

    [Serializable] class RunList { public List<RunLog> runs = new List<RunLog>(); }

    RunLog log;
    FightLog fight;
    CombatManager cm;
    bool aborted;
    readonly List<string> gameErrors = new List<string>();

    // ───────────────────────── Setup ─────────────────────────

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        yield return new EnterPlayMode();
        foreach (var id in HintIds) savedHints[id] = PlayerPrefs.GetInt(GameUI.Hints.Key(id), 0);
        GameUI.ConceptPopup.Suppressed = true;   // bảng giải thích dừng game (timeScale = 0) sẽ treo bot
        RunState.SavePath = Path.Combine(Application.temporaryCachePath, "bot_run.json");
        CombatManager.AutoEpiphany = PickEpiphany;
        LogAssert.ignoreFailingMessages = true;   // lỗi game được ghi vào báo cáo, không làm dừng cả 30 run
        Application.logMessageReceived += OnLog;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Application.logMessageReceived -= OnLog;
        CombatManager.AutoEpiphany = null;
        Time.timeScale = 1f;
        foreach (var kv in savedHints)
            if (kv.Value == 0) PlayerPrefs.DeleteKey(GameUI.Hints.Key(kv.Key));
            else PlayerPrefs.SetInt(GameUI.Hints.Key(kv.Key), kv.Value);
        if (File.Exists(RunState.SavePath)) File.Delete(RunState.SavePath);
        RunState.Clear();
        yield return new ExitPlayMode();
    }

    void OnLog(string msg, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        string first = (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Assets/")) ?? "";
        gameErrors.Add($"seed {log?.seed}: {msg.Split('\n')[0]} @ {first.Trim()}");
    }

    [UnityTest, Explicit("Chạy lâu: --filter AutoPlayBot"), Timeout(int.MaxValue)]
    public IEnumerator PlayRuns()
    {
        var all = new RunList();
        Time.timeScale = Speed;   // cả hoạt cảnh rương / panel trước trận đầu
        for (int i = 0; i < Runs; i++)
        {
            log = new RunLog { seed = FirstSeed + i };
            aborted = false;
            float t0 = Time.realtimeSinceStartup;
            yield return PlayRun(log.seed);
            log.seconds = Time.realtimeSinceStartup - t0;
            all.runs.Add(log);
            Debug.Log($"[Bot] run {i + 1}/{Runs} seed {log.seed}: {(log.won ? "WIN" : "LOSS")} floor {log.floor} " +
                      $"{log.endedBy} {log.aborted} ({log.seconds:0}s)");
            RunState.Clear();
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/bot_runs.json", JsonUtility.ToJson(all, true));
        File.WriteAllText("Logs/bot_report.md", Report(all.runs));
    }

    // ───────────────────────── Một run ─────────────────────────

    IEnumerator PlayRun(int seed)
    {
        RunState.NewRun(seed);
        RunState.Gold = StartGold;
        while (RunState.Active && !aborted)
        {
            var options = RunState.Current == null ? RunState.Map.floors[0] : RunState.Current.next;
            if (options.Count == 0) { log.aborted = "hết đường đi"; break; }
            var node = ChooseNode(options);

            // như MapManager.Choose
            GameRng.Seed(RunState.RoomSeed(node));
            node.visited = true;
            RunState.Current = node;
            RunState.RecoverOnNode();
            log.floor = node.floor;

            var room = node.type == NodeType.Event ? RunState.RollUnknown() : node.type;
            log.rooms.Add(node.type == NodeType.Event ? $"?{room}" : room.ToString());
            switch (room)
            {
                case NodeType.Combat:
                case NodeType.Elite:
                case NodeType.Boss:
                    yield return Fight(node, room);
                    if (!RunState.Active) yield break;     // thua hoặc hạ Boss: GameOver đã xoá run
                    if (RunState.PendingChest)
                    {
                        RunState.PendingChest = false;
                        GameRng.Seed(RunState.RoomSeed(node, 1));
                        yield return Chest("Elite Reward");
                    }
                    break;
                case NodeType.Shop: yield return Shop(); break;
                case NodeType.Treasure: yield return Chest("Treasure"); break;
                case NodeType.Ancient: yield return Chest("Ancient's Blessing"); break;
                case NodeType.Rest: yield return Rest(); break;
                case NodeType.Event: yield return Event(); break;
            }
        }
    }

    float HpRatio() => RunState.PartyHp <= 0 || RunState.PartyMaxHp <= 0 ? 1f : (float)RunState.PartyHp / RunState.PartyMaxHp;
    float MaxSanity() => RunState.Sanity == null ? 0f : RunState.Sanity.Max();
    bool AnyInsane() => RunState.Insane != null && RunState.Insane.Any(x => x);
    int TotalScars() => RunState.Scars?.Sum() ?? 0;

    MapNode ChooseNode(List<MapNode> options)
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

    IEnumerator Fight(MapNode node, NodeType type)
    {
        bool boss = node.type == NodeType.Boss;
        Snapshot();   // GameOver xoá run khi thua / hạ Boss: giữ số liệu trước trận
        SceneManager.LoadScene("SampleScene");
        yield return null;
        yield return null;
        cm = UnityEngine.Object.FindFirstObjectByType<CombatManager>();
        if (cm == null) { Abort("không thấy CombatManager"); yield break; }
        Time.timeScale = Speed;
        yield return WaitIdle();
        if (aborted) yield break;

        fight = new FightLog
        {
            group = string.Join(" + ", cm.enemies.Select(e => e.displayName)),
            type = type.ToString(), floor = node.floor, hpBefore = cm.party.hp, maxHp = cm.party.maxHp,
        };
        log.fights.Add(fight);
        var wasInsane = cm.heroes.Select(h => h.insane).ToArray();

        while (cm.state != CombatManager.State.Over && !aborted)
        {
            if (++fight.turns > MaxTurns) { Abort($"trận quá {MaxTurns} lượt: {fight.group}"); yield break; }
            yield return PlayTurn();
            if (aborted || cm.state == CombatManager.State.Over) break;
            cm.EndPlayerTurn();
            yield return null;
            yield return WaitIdle(wasInsane);
        }
        if (aborted) yield break;

        fight.hpAfter = cm.party.hp;
        fight.won = cm.party.hp > 0 && cm.enemies.TrueForAll(e => e.IsDead);
        if (!fight.won) { log.endedBy = $"{type}: {fight.group}"; yield break; }
        if (boss) { log.won = true; log.endedBy = "Boss"; yield break; }

        // Thưởng sau trận: chọn lá (Card Reward), rồi đồ rơi nếu có
        for (int step = 0; cm.lootOpen && !aborted; step++)
        {
            if (step > 10) { Abort("kẹt ở thưởng sau trận"); yield break; }
            var p = UnityEngine.Object.FindFirstObjectByType<MapPanel>();
            if (p == null) { yield return null; continue; }
            var gear = p.items.Find(x => x.gear != null && !x.sold);
            if (gear != null) yield return OfferGear(p, gear);
            else yield return PickCard(p);
            yield return null;
        }
        Snapshot();
    }

    void Snapshot()
    {
        log.goldEnd = RunState.Gold;
        log.deckEnd = RunState.Deck?.Count ?? 0;
        log.scarsEnd = TotalScars();
    }

    IEnumerator PlayTurn()
    {
        for (int guard = 0; guard < 40 && cm.state == CombatManager.State.PlayerTurn; guard++)
        {
            var alive = cm.enemies.Where(e => !e.IsDead).ToList();
            int need = Mathf.Max(0, alive.Sum(Incoming) - cm.party.block);

            int ult = ChooseUlt(need);
            if (ult >= 0)
            {
                fight.ults++; log.ults++;
                cm.StartCoroutine(cm.UseUltimate(ult));
                yield return null;
                yield return WaitIdle();
                continue;
            }

            CardObject best = null;
            Enemy bestTarget = null;
            float bestScore = 0f;
            foreach (var c in cm.hand)
            {
                var d = c.Shown;
                if (d.cost > cm.energy) continue;
                float v = Value(d, alive, need, out var target);
                float s = v / (d.cost + 0.5f);
                if (v > 2f && s > bestScore) { best = c; bestTarget = target; bestScore = s; }
            }
            if (best == null) yield break;
            cm.StartCoroutine(cm.PlayCard(best, bestTarget));
            yield return null;
            yield return WaitIdle();
        }
    }

    static int Incoming(Enemy e) =>
        !e.IsDead && e.current.type == IntentType.Attack ? e.AttackDamage() * Mathf.Max(1, e.current.times) : 0;

    int ChooseUlt(int need)
    {
        for (int i = 0; i < HeroInfo.Count; i++) if (cm.CanUseUlt(i) && cm.heroes[i].freeUlt) return i;
        bool lyra = cm.heroes.Any(h => h.insane || h.sanity >= 60f) || cm.party.hp < cm.party.maxHp * 0.5f;
        if (cm.CanUseUlt((int)Hero.Lyra) && lyra) return (int)Hero.Lyra;
        if (cm.CanUseUlt((int)Hero.Brann) && need >= 12) return (int)Hero.Brann;
        if (cm.CanUseUlt((int)Hero.Kael)) return (int)Hero.Kael;   // cost 5 = đầy thanh, để lâu là phí
        return -1;
    }

    /// <summary>Giá trị đánh lá này ngay bây giờ (đơn vị ~ 1 sát thương có ích).</summary>
    float Value(CardData d, List<Enemy> alive, int need, out Enemy target)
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
    static float CardValue(CardData d)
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

    float DeckAverage() => RunState.Deck == null || RunState.Deck.Count == 0 ? 0f : RunState.Deck.Average(CardValue);

    CardData PickEpiphany(List<CardData> options)
    {
        var pick = options.OrderByDescending(CardValue).First();
        if (log != null) { log.epiphanies++; if (pick.divine) log.divines++; }
        return pick;
    }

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
    static (Hero hero, float gain) BestWearer(EquipmentData e)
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

    // ───────────────────────── Phòng (MapPanel thật) ─────────────────────────

    bool panelClosed;

    MapPanel OpenPanel()
    {
        panelClosed = false;
        return MapPanel.Spawn();
    }

    void Done() => panelClosed = true;

    IEnumerator Finish(MapPanel p)
    {
        if (!panelClosed && p.leaveButton.gameObject.activeInHierarchy) p.leaveButton.onClick.Invoke();
        yield return WaitUntil(() => panelClosed, "đóng panel");
        if (p != null) UnityEngine.Object.Destroy(p.gameObject);
        yield return null;
    }

    static MapPanel.Item Option(MapPanel p, string title) => p.items.Find(it =>
        it.card == null && it.gear == null && it.go != null &&
        it.go.GetComponentInChildren<TMP_Text>().text.StartsWith($"<b>{title}</b>"));

    static bool Click(MapPanel.Item it)
    {
        if (it == null || !it.button.interactable) return false;
        it.button.onClick.Invoke();
        return true;
    }

    /// <summary>Đang có món đồ bày ra: bấm vào rồi chọn người mặc, hoặc bỏ qua nếu không lợi.</summary>
    IEnumerator OfferGear(MapPanel p, MapPanel.Item it)
    {
        var (hero, gain) = BestWearer(it.gear);
        if (gain < 1f)
        {
            if (p.leaveButton.gameObject.activeInHierarchy) p.leaveButton.onClick.Invoke();
            yield break;
        }
        Click(it);
        yield return null;
        if (!p.chooser.activeSelf) yield break;
        log.gear.Add($"{it.gear.name}→{hero}");
        p.columns[(int)hero].button.onClick.Invoke();
        yield return null;
    }

    IEnumerator Chest(string title)
    {
        var p = OpenPanel();
        yield return null;
        p.OpenChest(title, Done);
        p.chestButton.onClick.Invoke();
        yield return WaitUntil(() => panelClosed || p.items.Count > 0, "mở rương");
        if (aborted) yield break;
        var gear = p.items.Find(x => x.gear != null);
        if (gear != null) yield return OfferGear(p, gear);
        else yield return PickCard(p);
        yield return Finish(p);
    }

    /// <summary>Đang bày lá để chọn 1 (rương, thưởng sau trận): lấy lá tốt nhất nếu không làm loãng bộ bài, không thì Skip.</summary>
    IEnumerator PickCard(MapPanel p)
    {
        var best = p.items.Where(x => x.card != null).OrderByDescending(x => CardValue(x.card)).FirstOrDefault();
        if (best != null && CardValue(best.card) > DeckAverage() - 0.5f)
        {
            log.cardsAdded.Add(best.card.title);
            Click(best);
        }
        else if (p.leaveButton.gameObject.activeInHierarchy) p.leaveButton.onClick.Invoke();
        yield return null;
    }

    IEnumerator Shop()
    {
        var p = OpenPanel();
        yield return null;
        p.OpenShop(Done);

        // Dịch vụ bỏ lá: bỏ lá yếu nhất nếu nó kéo bộ bài xuống rõ rệt
        var worst = RunState.Deck.Where(c => !c.isDebuff).OrderBy(CardValue).FirstOrDefault();
        if (worst != null && RunState.Deck.Count > 15 && CardValue(worst) < DeckAverage() - 1f
            && Click(Option(p, "Remove a card")))
        {
            yield return null;
            var pick = p.items.Where(x => x.card != null).OrderBy(x => CardValue(x.card)).FirstOrDefault();
            if (pick != null) { log.removed.Add($"{pick.card.title} (shop)"); Click(pick); }
            yield return null;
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
            if (pick.card != null) log.cardsAdded.Add(pick.card.title);
            if (pick.gear != null) yield return OfferGear(p, pick);
            else Click(pick);
            yield return null;
        }
        yield return Finish(p);
    }

    IEnumerator Rest()
    {
        var p = OpenPanel();
        yield return null;
        p.OpenRest(Done);
        string choice = HpRatio() < 0.55f ? "Rest" : AnyInsane() || MaxSanity() >= 0.5f || TotalScars() >= 2 ? "Therapy" : "Epiphany";
        if (choice == "Epiphany")
        {
            Click(Option(p, "Epiphany"));
            yield return null;
            if (!p.items.Exists(x => x.card != null)) choice = "Rest";   // không còn lá bừng tỉnh được
            else yield return AwakenPick(p);
        }
        if (choice != "Epiphany") Click(Option(p, choice));
        log.restChoices.Add(choice);
        yield return Finish(p);
    }

    /// <summary>Đang hiện danh sách lá để bừng tỉnh: chọn lá được lợi nhất, rồi biến thể tốt nhất.</summary>
    IEnumerator AwakenPick(MapPanel p)
    {
        var card = p.items.Where(x => x.card != null)
            .OrderByDescending(x => CardLibrary.AllVariants(x.card.title).Max(CardValue) - CardValue(x.card)).FirstOrDefault();
        if (card == null) yield break;
        Click(card);
        yield return null;
        var form = p.items.Where(x => x.card != null).OrderByDescending(x => CardValue(x.card)).FirstOrDefault();
        if (form != null)
        {
            log.epiphanies++;
            if (form.card.divine) log.divines++;
            Click(form);
        }
        yield return null;
    }

    IEnumerator Event()
    {
        var p = OpenPanel();
        yield return null;
        p.OpenEvent(Done);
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
                yield return null;
                if (Click(Option(p, HeroInfo.Name((Hero)insane)))) did = "exorcism";
            }
            else if (prayWorth && Click(Option(p, "Pray")))
            {
                yield return null;
                if (Click(Option(p, HeroInfo.Name((Hero)top)))) did = "pray";
            }
        }
        else if (title.Contains("Smith"))
        {
            if (RunState.Gold >= 80 && RunState.Deck.Any(CardLibrary.CanAwaken) && Click(Option(p, "Awaken")))
            {
                yield return null;
                yield return AwakenPick(p);
                did = "awaken";
            }
            else if (RunState.Gold >= 50 && RunState.Deck.Count > 14 && Click(Option(p, "Forget")))
            {
                yield return null;
                var worst = p.items.Where(x => x.card != null).OrderBy(x => CardValue(x.card)).FirstOrDefault();
                if (worst != null) { log.removed.Add(worst.card.title); Click(worst); did = "forget"; }
            }
        }
        log.events.Add($"{title}: {did}");
        yield return Finish(p);
    }

    // ───────────────────────── Chờ ─────────────────────────

    void Abort(string why)
    {
        aborted = true;
        log.aborted = why;
        Debug.LogWarning($"[Bot] seed {log.seed} dừng: {why}");
    }

    IEnumerator WaitIdle(bool[] wasInsane = null)
    {
        float t = 0f;
        while (cm != null && cm.state != CombatManager.State.PlayerTurn && cm.state != CombatManager.State.Over)
        {
            if (wasInsane != null) TrackInsane(wasInsane);
            t += Time.unscaledDeltaTime;
            if (t > StuckSeconds) { Abort($"kẹt ở {cm.state} (tầng {log.floor})"); yield break; }
            yield return null;
        }
        if (wasInsane != null) TrackInsane(wasInsane);
    }

    void TrackInsane(bool[] was)
    {
        for (int i = 0; i < was.Length; i++)
        {
            bool now = cm.heroes[i].insane;
            if (now && !was[i]) { log.insane++; fight.insane++; }
            was[i] = now;
        }
    }

    IEnumerator WaitUntil(Func<bool> done, string what)
    {
        float t = 0f;
        while (!done())
        {
            t += Time.unscaledDeltaTime;
            if (t > StuckSeconds) { Abort($"kẹt: {what}"); yield break; }
            yield return null;
        }
    }

    // ───────────────────────── Báo cáo ─────────────────────────

    string Report(List<RunLog> runs)
    {
        var sb = new StringBuilder();
        int n = runs.Count, wins = runs.Count(r => r.won);
        var done = runs.Where(r => string.IsNullOrEmpty(r.aborted)).ToList();
        sb.AppendLine($"# Bot report: {n} runs (seed {FirstSeed}..{FirstSeed + n - 1}), Gold đầu {StartGold}");
        sb.AppendLine($"Thắng {wins}/{n} ({100f * wins / Mathf.Max(1, n):0}%) · dừng giữa chừng {n - done.Count} · " +
                      $"thời gian TB {runs.Average(r => r.seconds):0}s/run");
        sb.AppendLine($"Tầng đạt được TB {runs.Average(r => r.floor):0.0} / {RunMap.MapGenerator.Generate(FirstSeed).floors.Count - 1}");

        sb.AppendLine("\n## Chết ở đâu");
        foreach (var g in runs.Where(r => !r.won && string.IsNullOrEmpty(r.aborted)).GroupBy(r => r.endedBy).OrderByDescending(g => g.Count()))
            sb.AppendLine($"- {g.Key}: {g.Count()} (tầng {string.Join(",", g.Select(r => r.floor))})");
        sb.AppendLine("Phân bố tầng chết: " + string.Join(" ", runs.Where(r => !r.won).GroupBy(r => r.floor / 3 * 3)
            .OrderBy(g => g.Key).Select(g => $"[{g.Key}-{g.Key + 2}]={g.Count()}")));

        var fights = runs.SelectMany(r => r.fights).Where(f => f.won || f.hpAfter <= 0).ToList();
        sb.AppendLine("\n## Trận theo loại");
        foreach (var g in fights.GroupBy(f => f.type))
            sb.AppendLine($"- {g.Key}: {g.Count()} trận, mất TB {g.Average(f => f.hpBefore - f.hpAfter):0.0} HP " +
                          $"({g.Average(f => 100f * (f.hpBefore - f.hpAfter) / Mathf.Max(1, f.maxHp)):0}% máu tối đa), " +
                          $"{g.Average(f => f.turns):0.0} lượt, INSANE {g.Sum(f => f.insane)}, thua {g.Count(f => !f.won)}");

        sb.AppendLine("\n## Nhóm quái gây mất máu nhiều nhất (TB HP mất / trận)");
        foreach (var g in fights.GroupBy(f => $"{f.type}: {f.group}").OrderByDescending(g => g.Average(f => f.hpBefore - f.hpAfter)).Take(10))
            sb.AppendLine($"- {g.Key}: {g.Average(f => f.hpBefore - f.hpAfter):0.0} HP, {g.Average(f => f.turns):0.0} lượt, " +
                          $"{g.Count()} trận, thua {g.Count(f => !f.won)}");

        sb.AppendLine("\n## Sanity / Ultimate / Epiphany (TB mỗi run)");
        sb.AppendLine($"- Sẹo còn lại cuối run (cả đội) TB {runs.Average(r => r.scarsEnd):0.0}");
        sb.AppendLine($"- INSANE {runs.Average(r => r.insane):0.0} lần · Ultimate {runs.Average(r => r.ults):0.0} lần · " +
                      $"Epiphany {runs.Average(r => r.epiphanies):0.0} (Divine tổng {runs.Sum(r => r.divines)})");

        sb.AppendLine("\n## Kinh tế / bộ bài");
        sb.AppendLine($"- Gold cuối TB {runs.Average(r => r.goldEnd):0} · bộ bài cuối TB {runs.Average(r => r.deckEnd):0.0} lá");
        sb.AppendLine("- Rest: " + Count(runs.SelectMany(r => r.restChoices)));
        sb.AppendLine("- Event: " + Count(runs.SelectMany(r => r.events)));
        sb.AppendLine("- Phòng đã vào: " + Count(runs.SelectMany(r => r.rooms)));
        sb.AppendLine("- Lá thêm vào: " + Count(runs.SelectMany(r => r.cardsAdded)));
        sb.AppendLine("- Lá bỏ đi: " + Count(runs.SelectMany(r => r.removed)));
        sb.AppendLine("- Trang bị mặc: " + Count(runs.SelectMany(r => r.gear).Select(g => g.Split('→')[0])));

        sb.AppendLine("\n## Dừng giữa chừng / lỗi game");
        foreach (var r in runs.Where(r => !string.IsNullOrEmpty(r.aborted))) sb.AppendLine($"- seed {r.seed}: {r.aborted}");
        foreach (var g in gameErrors.GroupBy(e => e.Substring(e.IndexOf(':') + 1)).Take(20))
            sb.AppendLine($"- x{g.Count()} {g.First()}");
        return sb.ToString();
    }

    static string Count(IEnumerable<string> items) =>
        string.Join(", ", items.GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"));
}
