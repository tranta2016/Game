using UnityEngine;
using GameAudio;
using TMPro;

namespace Combat
{
    /// <summary>Phần dùng chung của cả đội: máu, Block, Strength.</summary>
    public class Party : MonoBehaviour
    {
        public int maxHp;
        public int hp;
        public int block;
        public int strength;
        public int thorns;        // quái đánh trúng hero thì nhận lại; hết khi bắt đầu lượt người chơi
        public int ward;          // chặn Sanity sắp tăng; hết khi bắt đầu lượt người chơi
        public int weak;          // quái gây: lá của đội gây ít hơn 25% sát thương; giảm 1 cuối lượt người chơi
        public int blockPerTurn;  // Power (Iron Skin): đầu mỗi lượt +Block
        public int wardPerTurn;   // Power (Sanctuary Sigil): đầu mỗi lượt +Ward
        public HeroUnit[] heroes = new HeroUnit[HeroInfo.Count];

        public bool IsDead => hp <= 0;

        Transform hpFill;
        float barWidth;
        TextMeshPro hpText, blockText, statusText;
        GameObject blockBadge;
        Transform statusRow;   // icon trạng thái chung (sau khiên); null = thiếu ảnh icon, dùng dòng chữ statusText
        readonly System.Collections.Generic.List<SpriteRenderer> statusIcons = new System.Collections.Generic.List<SpriteRenderer>();
        readonly System.Collections.Generic.List<TextMeshPro> statusNums = new System.Collections.Generic.List<TextMeshPro>();
        readonly System.Collections.Generic.List<string> statusTips = new System.Collections.Generic.List<string>();

        public struct HitResult
        {
            public int blocked;
            public int lost;
        }

        /// <summary>Tạo thanh máu chung tại vị trí của GameObject này.</summary>
        public void Build(int hpMax, float width)
        {
            maxHp = hp = hpMax;
            barWidth = width;

            // Thanh máu chung dài trên cùng góc trái
            ShapeFactory.MakeSprite(transform, "HpBack", ShapeFactory.Square, new Color(0.08f, 0.08f, 0.1f, 0.9f),
                new Vector2(width + 0.08f, 0.38f), Vector3.zero, 61);
            hpFill = ShapeFactory.MakeSprite(transform, "HpFill", ShapeFactory.Square, new Color(0.3f, 0.75f, 0.35f),
                new Vector2(width, 0.3f), Vector3.zero, 62).transform;
            CombatArt.Frame(transform, "hp_bar_frame", new Vector2(width, 0.3f), Vector3.zero, 63);
            hpText = ShapeFactory.MakeText(transform, "HpText", "", 2.8f, Color.white,
                Vector3.zero, 64, new Vector2(width, 0.4f), FontStyles.Bold);
            hpText.outlineWidth = 0.15f;
            hpText.outlineColor = Color.black;

            // Block chung: khiên ngay bên phải thanh máu (như huy hiệu giáp của quái)
            blockBadge = new GameObject("Block");
            blockBadge.transform.SetParent(transform, false);
            blockBadge.transform.localPosition = new Vector3(width / 2f + 0.5f, 0, 0);   // chừa chốt cuối của khung thanh máu
            CombatArt.Make(blockBadge.transform, "Icon", "block_shield", ShapeFactory.Circle, new Color(0.3f, 0.6f, 0.95f),
                new Vector2(0.62f, 0.62f), Vector3.zero, 65);
            blockText = ShapeFactory.MakeText(blockBadge.transform, "Value", "", 2.6f, Color.white,
                Vector3.zero, 66, new Vector2(0.6f, 0.5f), FontStyles.Bold);
            blockText.outlineWidth = 0.25f;
            blockText.outlineColor = Color.black;

            // Strength / Thorns / Ward / Weak chung: canh trái, sau chỗ của khiên
            statusText = ShapeFactory.MakeText(transform, "Status", "", 2.2f, new Color(1f, 0.85f, 0.4f),
                new Vector3(width / 2f + 0.9f + 1.5f, 0, 0), 63, new Vector2(3f, 0.35f), FontStyles.Bold);
            statusText.alignment = TextAlignmentOptions.Left;
            if (CombatArt.Get("status_strength") != null)
            {
                statusRow = new GameObject("Statuses").transform;
                statusRow.SetParent(transform, false);
                statusRow.localPosition = new Vector3(width / 2f + 0.95f, 0, 0);   // ngay sau chỗ của khiên, xếp sang phải
            }

            Refresh();
        }

        public void Refresh()
        {
            float ratio = maxHp > 0 ? (float)hp / maxHp : 0f;
            float w = barWidth * ratio;
            hpFill.localScale = new Vector3(w / ShapeFactory.Square.bounds.size.x, hpFill.localScale.y, 1);
            hpFill.localPosition = new Vector3(-barWidth / 2f + w / 2f, 0, 0);
            hpText.text = $"HP {hp}/{maxHp}";
            blockBadge.SetActive(block > 0);
            blockText.text = block.ToString();
            if (statusRow != null)
            {
                // Ward chưa có icon riêng: dùng ritual (nến trên vòng rune, như một ấn trấn giữ)
                var items = new System.Collections.Generic.List<(string sprite, string label, string tip)>();
                if (strength != 0) items.Add(("status_strength", strength.ToString("+#;-#"), $"<b>Strength {strength:+#;-#}</b>: {Glossary.Keyword["Strength"]}"));
                if (thorns > 0) items.Add(("status_thorns", thorns.ToString(), $"<b>Thorns {thorns}</b>: {Glossary.Keyword["Thorns"]}"));
                if (ward > 0) items.Add(("status_ritual", ward.ToString(), $"<b>Ward {ward}</b>: {Glossary.Keyword["Ward"]}"));
                if (weak > 0) items.Add(("status_weak", weak.ToString(), $"<b>Weak {weak}</b>: your cards deal 25% less damage. Drops by 1 at the end of your turn."));
                Combatant.ShowStatusIcons(statusRow, statusIcons, statusNums, statusTips, items, centered: false, order: 65);
                statusText.text = "";
                return;
            }
            var parts = new System.Collections.Generic.List<string>();
            if (strength != 0) parts.Add($"Strength {strength:+#;-#}");
            if (thorns > 0) parts.Add($"<color=#C8E08A>Thorns {thorns}</color>");
            if (ward > 0) parts.Add($"<color=#B9A6FF>Ward {ward}</color>");
            if (weak > 0) parts.Add($"<color=#9FD3FF>Weak {weak}</color>");
            statusText.text = string.Join("  ", parts);
        }

        /// <summary>Giải thích trạng thái chung có icon dưới điểm p (toạ độ world), null nếu không trỏ vào icon nào.</summary>
        internal string StatusTipAt(Vector3 p)
        {
            for (int i = 0; i < statusTips.Count && i < statusIcons.Count; i++)
                if (statusIcons[i].enabled && Combatant.Over(statusIcons[i].bounds, p)) return statusTips[i];
            return null;
        }

        public void GainThorns(int amount)
        {
            thorns += amount;
            Refresh();
            Sfx.Play(Sfx.Buff);
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{amount} Thorns", new Color(0.78f, 0.88f, 0.54f));
        }

        public void GainWard(int amount)
        {
            ward += amount;
            Refresh();
            Sfx.Play(Sfx.Buff);
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{amount} Ward", new Color(0.73f, 0.65f, 1f));
        }

        /// <summary>Ward chặn bớt Sanity sắp tăng; trả về phần còn lại.</summary>
        public float AbsorbSanity(float amount)
        {
            if (ward <= 0 || amount <= 0) return amount;
            int used = Mathf.Min(ward, Mathf.CeilToInt(amount));
            ward -= used;
            Refresh();
            return Mathf.Max(0f, amount - used);
        }

        /// <summary>Một nhân vật bị đánh: Block chung đỡ trước, phần còn lại trừ vào máu chung.</summary>
        public HitResult TakeHit(HeroUnit target, int amount, bool multiHit = false)
        {
            amount = Mathf.Max(0, amount);
            var r = new HitResult();
            r.blocked = Mathf.Min(block, amount);
            block -= r.blocked;
            r.lost = Mathf.Min(hp, amount - r.blocked);
            hp -= r.lost;
            Refresh();

            Vector3 at = target.transform.position + Vector3.up * 0.9f;
            if (r.lost > 0) FloatingText.Spawn(at, r.lost.ToString(), new Color(1f, 0.35f, 0.3f));
            else if (r.blocked > 0) FloatingText.Spawn(at, "Blocked", new Color(0.5f, 0.75f, 1f));
            if (r.lost > 0) Sfx.Play(Sfx.Hurt);
            else if (multiHit) Sfx.Play(Sfx.BlockHitMulti, 0.6f);   // bản cắt ngắn + nhỏ hơn để các hit liên tiếp không ngân chồng lên nhau
            else Sfx.Play(Sfx.BlockHit);
            target.Flash();
            return r;
        }

        public void GainBlock(int amount)
        {
            block += amount;
            Refresh();
            Sfx.Play(Sfx.BlockGain);
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{amount} Block", new Color(0.5f, 0.75f, 1f));
        }

        public void GainStrength(int amount)
        {
            strength += amount;
            Refresh();
            Sfx.Play(Sfx.Buff);
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{amount} Strength", new Color(1f, 0.85f, 0.4f));
        }

        public void Heal(int amount)
        {
            int healed = Mathf.Min(amount, maxHp - hp);
            hp += healed;
            Refresh();
            Sfx.Play(Sfx.Heal);
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{healed} HP", new Color(0.45f, 1f, 0.5f));
        }

        /// <summary>Mất máu trực tiếp, không qua Block (vd giữ lá Dread cuối lượt).</summary>
        public void LoseHp(int amount, string reason)
        {
            int lost = Mathf.Min(hp, amount);
            hp -= lost;
            Refresh();
            Sfx.Play(Sfx.Hurt);
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"-{lost} HP ({reason})", new Color(1f, 0.4f, 0.6f), 3.5f);
        }

        public void ClearBlock()
        {
            block = 0;
            Refresh();
        }
    }
}
