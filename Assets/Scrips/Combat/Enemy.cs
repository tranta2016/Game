using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace Combat
{
    /// <summary>Scream: cả đội +Sanity · Curse: nhét lá Brine vào chồng bỏ bài · Weaken: đội bị Weak.</summary>
    public enum IntentType { Attack, Defend, Buff, Scream, Curse, Weaken }

    /// <summary>Một hành động mà quái báo trước cho lượt sau.</summary>
    [System.Serializable]
    public struct Intent
    {
        public IntentType type;
        public int value;
        public int times;

        public static Intent Attack(int dmg, int times = 1) => new Intent { type = IntentType.Attack, value = dmg, times = times };
        public static Intent Defend(int block) => new Intent { type = IntentType.Defend, value = block, times = 1 };
        public static Intent Buff(int str) => new Intent { type = IntentType.Buff, value = str, times = 1 };
        public static Intent Scream(int sanity) => new Intent { type = IntentType.Scream, value = sanity, times = 1 };
        public static Intent Curse(int cards) => new Intent { type = IntentType.Curse, value = cards, times = 1 };
        public static Intent Weaken(int turns) => new Intent { type = IntentType.Weaken, value = turns, times = 1 };
    }

    /// <summary>Quái: chuỗi hành động lặp lại, hiển thị ý định. Cách tấn công do CombatManager xử lý.</summary>
    public class Enemy : Combatant
    {
        public List<Intent> pattern = new List<Intent>();
        public Intent current;
        public float weakMultiplier = 0.75f;
        public List<Intent> phase2;   // null = không có phase 2; dưới 50% máu thì đổi sang chuỗi này
        /// <summary>Hero (theo Hero) mà đòn tấn công đang báo sẽ đánh, chọn cùng lúc với intent; −1 = không tấn công.
        /// CombatManager có thể đổi (Guardian's Vow); Taunt ghi đè lúc đánh.</summary>
        public int target = -1;
        /// <summary>Siren's Lure: đòn luôn nhắm hero có Sanity cao nhất (CombatManager.ResolveTargets).</summary>
        public bool lure;
        bool enraged;
        int index;
        SpriteRenderer targetDot;
        TextMeshPro targetText;

        SpriteRenderer intentBg;
        TextMeshPro intentText;
        bool intentIcons;                      // true: icon + số (sprite trong Resources/UI/Combat), false: khung chữ cũ
        const float IntentIconSize = 0.31f;
        const float IntentW = 0.7f, IntentGap = 0.12f;
        const float BlockReach = 0.63f;   // huy hiệu giáp chìa ra bên phải thanh máu (0.32 + nửa icon 0.31)
        SpriteRenderer targetRing;

        /// <param name="hudWidth">Bề ngang tối đa cho cả cụm intent + thanh máu + giáp (≈ khoảng cách tới quái bên cạnh).</param>
        public void Setup(string name, int hpMax, Color color, Sprite sprite, Vector2 size, List<Intent> intents,
            float hudWidth = float.MaxValue, float breathe = 0.05f)
        {
            float maxBar = Mathf.Max(1f, hudWidth - IntentW - IntentGap - BlockReach);
            Build(name, hpMax, color, sprite, size, hudOnTop: true, maxBarWidth: maxBar, breathe: breathe);
            pattern = intents;

            // Ô intent nằm bên trái thanh máu, trên đầu quái
            const float intentW = IntentW;
            Vector3 intentPos = new Vector3(-BarWidth / 2f - intentW / 2f - IntentGap, BarY, 0);
            intentIcons = CombatArt.Get("intent_attack") != null;
            if (intentIcons)
            {
                // Icon bên trái, số bên phải
                var iconPos = intentPos + Vector3.left * 0.18f;
                intentBg = ShapeFactory.MakeSprite(transform, "IntentIcon", CombatArt.Get("intent_attack"), Color.white,
                    CombatArt.Fit(CombatArt.Get("intent_attack"), Vector2.one * IntentIconSize), iconPos, 14);
                intentText = ShapeFactory.MakeText(transform, "Intent", "", 1.5f, Color.white,
                    intentPos + Vector3.right * 0.15f, 15, new Vector2(0.45f, 0.25f), FontStyles.Bold);
                intentText.outlineWidth = 0.25f;
                intentText.outlineColor = Color.black;
            }
            else
            {
                intentBg = ShapeFactory.MakeSprite(transform, "IntentBg", ShapeFactory.Plate, Color.white,
                    new Vector2(intentW, 0.25f), intentPos, 14);
                intentText = ShapeFactory.MakeText(transform, "Intent", "", 1.15f, Color.white,
                    intentPos, 15, new Vector2(intentW, 0.23f), FontStyles.Bold);
            }

            targetRing = ShapeFactory.MakeSprite(transform, "TargetRing", ShapeFactory.Circle, new Color(1f, 0.9f, 0.3f, 0.35f),
                size * 1.35f, Vector3.zero, 9);
            targetRing.enabled = false;

            // Chấm màu + chữ cái của hero bị nhắm, ngay dưới ô intent
            var dotPos = intentPos + Vector3.down * 0.3f;
            targetDot = ShapeFactory.MakeSprite(transform, "TargetDot", ShapeFactory.Circle, Color.white,
                Vector2.one * 0.26f, dotPos, 14);
            targetText = ShapeFactory.MakeText(transform, "TargetLetter", "", 1.4f, Color.white,
                dotPos, 15, new Vector2(0.26f, 0.26f), FontStyles.Bold);
            targetText.outlineWidth = 0.25f;
            targetText.outlineColor = Color.black;

            RollIntent();
        }

        /// <summary>Hiện hero sẽ bị đánh (h &lt; 0: ẩn).</summary>
        public void ShowTarget(int h)
        {
            if (targetDot == null) return;
            bool on = h >= 0 && !IsDead;
            targetDot.enabled = on;
            targetText.enabled = on;
            if (!on) return;
            targetDot.color = HeroInfo.Color((Hero)h);
            targetText.text = HeroInfo.Name((Hero)h).Substring(0, 1);
        }

        /// <summary>Sát thương mỗi đòn của intent tấn công hiện tại (có tính Strength và Weak).</summary>
        public int AttackDamage()
        {
            int dmg = current.value + strength;
            if (weak > 0) dmg = Mathf.FloorToInt(dmg * weakMultiplier);
            return Mathf.Max(0, dmg);
        }

        protected override void OnDamaged()
        {
            if (phase2 == null || enraged || IsDead || hp * 2 > maxHp) return;
            enraged = true;
            pattern = phase2;
            index = 0;
            bodyColor = Color.Lerp(bodyColor, Color.red, 0.5f);
            spriteTint = new Color(1f, 0.6f, 0.6f);
            FloatingText.Spawn(transform.position + Vector3.up * 1.6f, "ENRAGED!", new Color(1f, 0.3f, 0.2f), 5f);
            RollIntent(); // đổi ngay intent đang báo
        }

        public void SetTargeted(bool on)
        {
            if (targetRing) targetRing.enabled = on;
        }

        public void RollIntent()
        {
            if (pattern.Count == 0) return;
            current = pattern[index % pattern.Count];
            index++;
            target = current.type == IntentType.Attack ? RunMap.GameRng.Range(0, HeroInfo.Count) : -1;
            RefreshIntent();
        }

        public void RefreshIntent()
        {
            if (intentIcons)
            {
                RefreshIntentIcon();
                return;
            }
            switch (current.type)
            {
                case IntentType.Attack:
                    int dmg = AttackDamage();
                    intentText.text = current.times > 1 ? $"ATK {dmg}x{current.times}" : $"ATK {dmg}";
                    intentBg.color = new Color(0.75f, 0.2f, 0.2f);
                    break;
                case IntentType.Defend:
                    intentText.text = "DEFEND";
                    intentBg.color = new Color(0.25f, 0.5f, 0.85f);
                    break;
                case IntentType.Buff:
                    intentText.text = "BUFF";
                    intentBg.color = new Color(0.8f, 0.6f, 0.15f);
                    break;
                default:
                    intentText.text = DebuffLabel();
                    intentBg.color = new Color(0.55f, 0.25f, 0.7f);
                    break;
            }
        }

        string DebuffLabel() => current.type switch
        {
            IntentType.Scream => $"+{current.value} SAN",
            IntentType.Curse => $"+{current.value} Brine",
            _ => $"Weak {current.value}",
        };

        void RefreshIntentIcon()
        {
            string icon;
            switch (current.type)
            {
                case IntentType.Attack:
                    int dmg = AttackDamage();
                    icon = current.times > 1 ? "intent_multi" : "intent_attack";
                    intentText.text = current.times > 1 ? $"{dmg}x{current.times}" : dmg.ToString();
                    intentText.color = new Color(1f, 0.85f, 0.8f);
                    break;
                case IntentType.Defend:
                    icon = "intent_defend";
                    intentText.text = current.value.ToString();
                    intentText.color = new Color(0.75f, 0.88f, 1f);
                    break;
                case IntentType.Buff:
                    icon = "intent_buff";
                    intentText.text = $"+{current.value}";
                    intentText.color = new Color(1f, 0.9f, 0.55f);
                    break;
                default: // Scream / Curse / Weaken
                    icon = "intent_debuff";
                    intentText.text = DebuffLabel();
                    intentText.color = new Color(0.9f, 0.7f, 1f);
                    break;
            }
            intentBg.color = Color.white;
            CombatArt.Swap(intentBg, CombatArt.Or(icon, CombatArt.Get("intent_unknown")), Vector2.one * IntentIconSize);
        }

        /// <summary>
        /// Giải thích ý định khi chuột trỏ vào icon / số ý định (toạ độ world p), null nếu không trỏ vào.
        /// targetName: hero sẽ bị đánh, null nếu chưa chốt (không gọi TargetOf ở đây: nó có thể tung random của trận).
        /// </summary>
        internal string IntentTipAt(Vector3 p, string targetName)
        {
            if (!intentBg.enabled) return null;
            bool over = Over(intentBg.bounds, p) || (intentText.enabled && Over(intentText.GetComponent<Renderer>().bounds, p));
            if (!over) return null;
            int v = current.value;
            return current.type switch
            {
                IntentType.Attack => $"<b>Attack</b>: deals {AttackDamage()} damage{(current.times > 1 ? $" {current.times} times" : "")}"
                    + (targetName != null ? $" to {targetName}" : "") + ". Unblocked damage also raises Sanity."
                    + (lure ? "\n<b>Siren's Lure</b>: always attacks the hero with the highest Sanity." : ""),
                IntentType.Defend => $"<b>Defend</b>: gains {v} Block.",
                IntentType.Buff => $"<b>Buff</b>: gains {v} Strength (+{v} damage on every hit).",
                IntentType.Scream => $"<b>Scream</b>: every hero gains {v} Sanity.",
                IntentType.Curse => $"<b>Curse</b>: adds {Mathf.Max(1, v)} Brine to your discard pile. Brine costs 1, does nothing and is removed when played.",
                IntentType.Weaken => $"<b>Weaken</b>: the team gets Weak {v}: your cards deal 25% less damage.",
                _ => null,
            };
        }

        public void HideIntent()
        {
            intentBg.enabled = false;
            intentText.enabled = false;
            ShowTarget(-1);
        }

        public void ApplyVulnerable(int turns)
        {
            vulnerable += turns;
            Refresh();
            FloatingText.Spawn(transform.position + Vector3.up * 1.2f, $"Vulnerable {turns}", new Color(1f, 0.62f, 0.4f), 3.5f);
        }

        public void ApplyBleed(int amount)
        {
            bleed += amount;
            Refresh();
        }

        public void ApplyWeak(int turns)
        {
            weak += turns;
            Refresh();
            RefreshIntent();
            FloatingText.Spawn(transform.position + Vector3.up * 1.2f, $"Weak {turns}", new Color(0.6f, 0.85f, 1f), 3.5f);
        }

        /// <summary>Gọi sau khi quái hành động xong: giảm thời gian Weak và Vulnerable.</summary>
        public void TickWeak()
        {
            if (weak > 0) weak--;
            if (vulnerable > 0) vulnerable--;
            Refresh();
        }
    }
}
