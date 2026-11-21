using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace Combat
{
    public enum IntentType { Attack, Defend, Buff }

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
    }

    /// <summary>Quái: chuỗi hành động lặp lại, hiển thị ý định. Cách tấn công do CombatManager xử lý.</summary>
    public class Enemy : Combatant
    {
        public List<Intent> pattern = new List<Intent>();
        public Intent current;
        public float weakMultiplier = 0.75f;
        public List<Intent> phase2;   // null = không có phase 2; dưới 50% máu thì đổi sang chuỗi này
        bool enraged;
        int index;

        SpriteRenderer intentBg;
        TextMeshPro intentText;
        bool intentIcons;                      // true: icon + số (sprite trong Resources/UI/Combat), false: khung chữ cũ
        const float IntentIconSize = 0.62f;
        SpriteRenderer targetRing;

        public void Setup(string name, int hpMax, Color color, Sprite sprite, Vector2 size, List<Intent> intents)
        {
            Build(name, hpMax, color, sprite, size, hudOnTop: true);
            pattern = intents;

            // Ô intent nằm bên trái thanh máu, trên đầu quái
            const float intentW = 1.4f;
            Vector3 intentPos = new Vector3(-BarWidth / 2f - intentW / 2f - 0.12f, BarY, 0);
            intentIcons = CombatArt.Get("intent_attack") != null;
            if (intentIcons)
            {
                // Icon bên trái, số bên phải
                var iconPos = intentPos + Vector3.left * 0.35f;
                intentBg = ShapeFactory.MakeSprite(transform, "IntentIcon", CombatArt.Get("intent_attack"), Color.white,
                    CombatArt.Fit(CombatArt.Get("intent_attack"), Vector2.one * IntentIconSize), iconPos, 14);
                intentText = ShapeFactory.MakeText(transform, "Intent", "", 3f, Color.white,
                    intentPos + Vector3.right * 0.3f, 15, new Vector2(0.9f, 0.5f), FontStyles.Bold);
                intentText.outlineWidth = 0.25f;
                intentText.outlineColor = Color.black;
            }
            else
            {
                intentBg = ShapeFactory.MakeSprite(transform, "IntentBg", ShapeFactory.Plate, Color.white,
                    new Vector2(intentW, 0.5f), intentPos, 14);
                intentText = ShapeFactory.MakeText(transform, "Intent", "", 2.3f, Color.white,
                    intentPos, 15, new Vector2(intentW, 0.45f), FontStyles.Bold);
            }

            targetRing = ShapeFactory.MakeSprite(transform, "TargetRing", ShapeFactory.Circle, new Color(1f, 0.9f, 0.3f, 0.35f),
                size * 1.35f, Vector3.zero, 9);
            targetRing.enabled = false;

            RollIntent();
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
            }
        }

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
                default: // Buff
                    icon = "intent_buff";
                    intentText.text = $"+{current.value}";
                    intentText.color = new Color(1f, 0.9f, 0.55f);
                    break;
            }
            intentBg.color = Color.white;
            CombatArt.Swap(intentBg, CombatArt.Or(icon, CombatArt.Get("intent_unknown")), Vector2.one * IntentIconSize);
        }

        public void HideIntent()
        {
            intentBg.enabled = false;
            intentText.enabled = false;
        }

        public void ApplyWeak(int turns)
        {
            weak += turns;
            Refresh();
            RefreshIntent();
            FloatingText.Spawn(transform.position + Vector3.up * 1.2f, $"Weak {turns}", new Color(0.6f, 0.85f, 1f), 3.5f);
        }

        /// <summary>Gọi sau khi quái hành động xong: giảm thời gian Weak.</summary>
        public void TickWeak()
        {
            if (weak > 0) weak--;
            Refresh();
        }
    }
}
