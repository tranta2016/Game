using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using TMPro;

namespace Combat
{
    /// <summary>Nhân vật trong trận (người chơi hoặc quái): máu, giáp, sức mạnh và phần hiển thị.</summary>
    public class Combatant : MonoBehaviour
    {
        public string displayName;
        public int maxHp;
        public int hp;
        public int block;
        public int strength;
        public int weak;    // số lượt còn bị Weak (gây ít sát thương hơn)
        public int vulnerable;  // số lượt còn bị Vulnerable (nhận +50% sát thương)
        public int bleed;       // mất máu bằng Bleed lúc hành động, rồi Bleed −1

        public bool IsDead => hp <= 0;

        protected SpriteRenderer body;
        protected Color bodyColor;
        protected Color spriteTint = Color.white;
        Transform hpFill;
        float barWidth;
        float barY;
        TextMeshPro hpText, blockText, statusText;
        GameObject blockBadge;
        // Hàng icon trạng thái (Strength, Weak...). Không có sprite thì dùng dòng chữ statusText cũ.
        Transform statusRow;
        readonly List<SpriteRenderer> statusIcons = new List<SpriteRenderer>();
        readonly List<TextMeshPro> statusNums = new List<TextMeshPro>();
        readonly List<string> statusTips = new List<string>();   // giải thích từng icon đang hiện (tooltip khi rê chuột)
        const float StatusIcon = 0.42f, StatusGap = 0.1f;
        Vector3 homePos;
        Transform rig;   // khung thở (idle), neo ở chân

        public BoxCollider2D Hitbox { get; private set; }
        public Transform Visual => body.transform;   // hình thân, dùng cho hiệu ứng nhún
        protected float BarWidth => barWidth;
        protected float BarY => barY;

        /// <param name="hudOnTop">true: thanh máu, tên, trạng thái nằm trên đầu (dùng cho quái).</param>
        /// <param name="maxBarWidth">Giới hạn bề ngang thanh máu (nhiều quái đứng sát nhau thì thanh máu co lại).</param>
        public virtual void Build(string name, int hpMax, Color color, Sprite sprite, Vector2 size, bool hudOnTop = false,
            float maxBarWidth = float.MaxValue, float breathe = 0.05f)
        {
            displayName = name;
            maxHp = hp = hpMax;
            bodyColor = color;
            homePos = transform.position;

            body = ShapeFactory.MakeSprite(transform, "Body", sprite != null ? sprite : ShapeFactory.Circle,
                sprite != null ? Color.white : color, size, Vector3.zero, 10);
            rig = CombatFx.Idle(body.transform, -size.y / 2f, breathe);

            barWidth = Mathf.Min(Mathf.Max(1.8f, size.x), maxBarWidth);
            float hudK = Mathf.Min(1f, barWidth / 1.8f);   // thanh máu bị co thì chữ máu/tên co theo
            barY = hudOnTop ? size.y / 2f + 0.35f : -size.y / 2f - 0.7f;
            float nameY = hudOnTop ? barY + 0.36f : -size.y / 2f - 0.25f;
            float statusY = hudOnTop ? barY + 0.7f : barY - 0.4f;
            float blockX = hudOnTop ? barWidth / 2f + 0.32f : -barWidth / 2f - 0.3f;

            var nameText = ShapeFactory.MakeText(transform, "Name", name, (hudOnTop ? 2.4f : 3f) * hudK, Color.white,
                new Vector3(0, nameY, 0), 12, new Vector2(Mathf.Min(4f, barWidth + 1.4f), 0.5f), FontStyles.Bold);
            if (hudK < 1f)
            {
                // Tên dài tự co cho vừa khoảng trống thay vì tràn sang quái bên cạnh
                nameText.textWrappingMode = TextWrappingModes.NoWrap;
                nameText.enableAutoSizing = true;
                nameText.fontSizeMax = nameText.fontSize;
                nameText.fontSizeMin = 1.2f;
            }

            // Thanh máu
            ShapeFactory.MakeSprite(transform, "HpBack", ShapeFactory.Square, new Color(0.1f, 0.1f, 0.1f, 0.9f),
                new Vector2(barWidth + 0.08f, 0.32f), new Vector3(0, barY, 0), 11);
            hpFill = ShapeFactory.MakeSprite(transform, "HpFill", ShapeFactory.Square, new Color(0.8f, 0.15f, 0.15f),
                new Vector2(barWidth, 0.24f), new Vector3(0, barY, 0), 12).transform;
            CombatArt.Frame(transform, "hp_bar_frame", new Vector2(barWidth, 0.24f), new Vector3(0, barY, 0), 13);
            hpText = ShapeFactory.MakeText(transform, "HpText", "", 2.4f * hudK, Color.white,
                new Vector3(0, barY, 0), 14, new Vector2(barWidth, 0.4f), FontStyles.Bold);

            // Huy hiệu giáp bên trái thanh máu
            blockBadge = new GameObject("Block");
            blockBadge.transform.SetParent(transform, false);
            blockBadge.transform.localPosition = new Vector3(blockX, barY, 0);
            CombatArt.Make(blockBadge.transform, "Icon", "block_shield", ShapeFactory.Circle, new Color(0.3f, 0.6f, 0.95f),
                new Vector2(0.62f, 0.62f), Vector3.zero, 14);
            blockText = ShapeFactory.MakeText(blockBadge.transform, "Value", "", 2.6f, Color.white,
                Vector3.zero, 15, new Vector2(0.6f, 0.5f), FontStyles.Bold);
            blockText.outlineWidth = 0.25f;
            blockText.outlineColor = Color.black;

            statusText = ShapeFactory.MakeText(transform, "Status", "", 2.2f, new Color(1f, 0.85f, 0.4f),
                new Vector3(0, statusY, 0), 13, new Vector2(3, 0.4f));
            if (CombatArt.Get("status_strength") != null && CombatArt.Get("status_weak") != null)
            {
                statusRow = new GameObject("Statuses").transform;
                statusRow.SetParent(transform, false);
                statusRow.localPosition = new Vector3(0, statusY, 0);
            }

            Hitbox = gameObject.AddComponent<BoxCollider2D>();
            Hitbox.size = size;

            Refresh();
        }

        /// <summary>Lắc lư nhẹ quanh chân (dùng cho quái nổi trên nước). Hiệu ứng chết tự dừng tween này.</summary>
        public void Sway(float degrees) => CombatFx.Sway(rig, degrees);

        public void Refresh()
        {
            float ratio = maxHp > 0 ? (float)hp / maxHp : 0f;
            float w = barWidth * ratio;
            hpFill.localScale = new Vector3(w / ShapeFactory.Square.bounds.size.x, hpFill.localScale.y, 1);
            hpFill.localPosition = new Vector3(-barWidth / 2f + w / 2f, hpFill.localPosition.y, 0);
            hpText.text = $"{hp}/{maxHp}";

            blockBadge.SetActive(block > 0);
            blockText.text = block.ToString();

            if (statusRow != null)
            {
                statusText.text = "";
                RefreshStatusIcons();
                return;
            }
            string s = strength != 0 ? $"Strength {strength:+#;-#}" : "";
            if (weak > 0) s += (s.Length > 0 ? "  " : "") + $"<color=#9FD3FF>Weak {weak}</color>";
            if (vulnerable > 0) s += (s.Length > 0 ? "  " : "") + $"<color=#FF9F6A>Vuln {vulnerable}</color>";
            if (bleed > 0) s += (s.Length > 0 ? "  " : "") + $"<color=#FF5A5A>Bleed {bleed}</color>";
            statusText.text = s;
        }

        void RefreshStatusIcons()
        {
            var items = new List<(string sprite, string label, string tip)>();
            if (strength != 0) items.Add(("status_strength", strength.ToString("+#;-#"),
                $"<b>Strength {strength:+#;-#}</b>: deals {Mathf.Abs(strength)} {(strength > 0 ? "more" : "less")} damage with every hit."));
            if (weak > 0) items.Add(("status_weak", weak.ToString(), $"<b>Weak {weak}</b>: {Glossary.Keyword["Weak"]}"));
            if (vulnerable > 0) items.Add(("status_vulnerable", vulnerable.ToString(), $"<b>Vulnerable {vulnerable}</b>: {Glossary.Keyword["Vulnerable"]}"));
            if (bleed > 0) items.Add(("status_poison", bleed.ToString(), $"<b>Bleed {bleed}</b>: {Glossary.Keyword["Bleed"]}"));   // chưa có icon Bleed riêng: dùng tạm icon poison
            ShowStatusIcons(statusRow, statusIcons, statusNums, statusTips, items, centered: true, order: 13);
        }

        /// <summary>
        /// Hàng icon trạng thái, số ở góc dưới phải, kèm câu giải thích cho tooltip (tips cùng thứ tự với icon đang bật).
        /// Dùng cho quái (centered: căn giữa dưới thân) và thanh máu chung của đội (xếp từ gốc sang phải).
        /// </summary>
        internal static void ShowStatusIcons(Transform row, List<SpriteRenderer> icons, List<TextMeshPro> nums, List<string> tips,
            List<(string sprite, string label, string tip)> items, bool centered, int order)
        {
            tips.Clear();
            foreach (var it in items) tips.Add(it.tip);
            while (icons.Count < items.Count)
            {
                int i = icons.Count;
                var icon = ShapeFactory.MakeSprite(row, "Status" + i, ShapeFactory.Square, Color.white,
                    Vector2.one * StatusIcon, Vector3.zero, order);
                var num = ShapeFactory.MakeText(row, "StatusNum" + i, "", 1.8f, Color.white,
                    Vector3.zero, order + 1, new Vector2(0.5f, 0.3f), FontStyles.Bold);
                num.outlineWidth = 0.3f;
                num.outlineColor = Color.black;
                num.alignment = TextAlignmentOptions.BottomRight;
                icons.Add(icon);
                nums.Add(num);
            }

            float total = items.Count * StatusIcon + Mathf.Max(0, items.Count - 1) * StatusGap;
            float start = centered ? -total / 2f : 0f;
            for (int i = 0; i < icons.Count; i++)
            {
                bool on = i < items.Count;
                icons[i].enabled = on;
                nums[i].enabled = on;
                if (!on) continue;
                float x = start + StatusIcon / 2f + i * (StatusIcon + StatusGap);
                CombatArt.Swap(icons[i], CombatArt.Get(items[i].sprite), Vector2.one * StatusIcon);
                icons[i].transform.localPosition = new Vector3(x, 0, 0);
                nums[i].text = items[i].label;
                nums[i].transform.localPosition = new Vector3(x + 0.1f, -0.1f, 0);
            }
        }

        /// <summary>Giải thích trạng thái có icon nằm dưới điểm p (toạ độ world), null nếu không trỏ vào icon nào.</summary>
        internal string StatusTipAt(Vector3 p)
        {
            for (int i = 0; i < statusTips.Count && i < statusIcons.Count; i++)
                if (statusIcons[i].enabled && Over(statusIcons[i].bounds, p)) return statusTips[i];
            return null;
        }

        /// <summary>p nằm trong hình chữ nhật của bounds trên mặt phẳng 2D (bỏ trục z), nới thêm pad cho icon nhỏ dễ trỏ.</summary>
        internal static bool Over(Bounds b, Vector3 p, float pad = 0.05f) =>
            Mathf.Abs(p.x - b.center.x) <= b.extents.x + pad && Mathf.Abs(p.y - b.center.y) <= b.extents.y + pad;

        /// <summary>Nhận sát thương, giáp hấp thụ trước. Trả về lượng máu thực sự mất.</summary>
        public int TakeDamage(int amount)
        {
            amount = Mathf.Max(0, amount);
            int absorbed = Mathf.Min(block, amount);
            block -= absorbed;
            int lost = Mathf.Min(hp, amount - absorbed);
            hp -= lost;
            Refresh();

            if (lost > 0) FloatingText.Spawn(transform.position + Vector3.up * 0.8f, lost.ToString(), new Color(1f, 0.35f, 0.3f));
            else if (absorbed > 0) FloatingText.Spawn(transform.position + Vector3.up * 0.8f, "Blocked", new Color(0.5f, 0.75f, 1f));

            if (lost > 0) OnDamaged(); // trước Hit để nháy về đúng màu mới
            CombatFx.Hit(transform, homePos, body, body.sprite == ShapeFactory.Circle ? bodyColor : spriteTint);
            return lost;
        }

        protected virtual void OnDamaged() { }

        /// <summary>Mất máu trực tiếp, không qua giáp (Bleed).</summary>
        public void LoseHp(int amount, string reason)
        {
            int lost = Mathf.Min(hp, Mathf.Max(0, amount));
            hp -= lost;
            Refresh();
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"-{lost} ({reason})", new Color(1f, 0.35f, 0.35f), 3f);
            if (lost > 0) OnDamaged();
        }

        public void GainBlock(int amount)
        {
            block += amount;
            Refresh();
            GameAudio.Sfx.Play(GameAudio.Sfx.BlockGain);
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{amount} Block", new Color(0.5f, 0.75f, 1f));
        }

        public void GainStrength(int amount)
        {
            strength += amount;
            Refresh();
            GameAudio.Sfx.Play(GameAudio.Sfx.Buff);
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{amount} Strength", new Color(1f, 0.85f, 0.4f));
        }

        public void ClearBlock()
        {
            block = 0;
            Refresh();
        }

        /// <summary>Lấy đà rồi lao về phía mục tiêu; trả về lúc chạm (hiệu ứng tấn công).</summary>
        public IEnumerator Lunge(Vector3 toward) => CombatFx.Lunge(transform, homePos, body.transform, toward);

        public IEnumerator FadeOut()
        {
            if (Hitbox) Hitbox.enabled = false;
            yield return CombatFx.Die(transform, homePos, rig, body).WaitForCompletion();
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        }
    }
}
