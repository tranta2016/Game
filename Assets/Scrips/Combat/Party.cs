using UnityEngine;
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
        public HeroUnit[] heroes = new HeroUnit[HeroInfo.Count];

        public bool IsDead => hp <= 0;

        Transform hpFill;
        float barWidth;
        TextMeshPro hpText, blockText, statusText;
        GameObject blockBadge;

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
            hpText = ShapeFactory.MakeText(transform, "HpText", "", 2.8f, Color.white,
                Vector3.zero, 63, new Vector2(width, 0.4f), FontStyles.Bold);
            hpText.outlineWidth = 0.15f;
            hpText.outlineColor = Color.black;

            blockBadge = new GameObject("Block");
            blockBadge.transform.SetParent(transform, false);
            blockBadge.transform.localPosition = new Vector3(-width / 2f - 0.35f, 0, 0);
            ShapeFactory.MakeSprite(blockBadge.transform, "Icon", ShapeFactory.Circle, new Color(0.3f, 0.6f, 0.95f),
                new Vector2(0.6f, 0.6f), Vector3.zero, 14);
            blockText = ShapeFactory.MakeText(blockBadge.transform, "Value", "", 2.8f, Color.white,
                Vector3.zero, 15, new Vector2(0.6f, 0.5f), FontStyles.Bold);

            // Strength chung ghi bên phải thanh máu
            statusText = ShapeFactory.MakeText(transform, "Status", "", 2.2f, new Color(1f, 0.85f, 0.4f),
                new Vector3(width / 2f + 1.1f, 0, 0), 63, new Vector2(2f, 0.35f), FontStyles.Bold);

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
            statusText.text = strength != 0 ? $"Strength {strength:+#;-#}" : "";
        }

        /// <summary>Một nhân vật bị đánh: Block chung đỡ trước, phần còn lại trừ vào máu chung.</summary>
        public HitResult TakeHit(HeroUnit target, int amount)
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
            target.Flash();
            return r;
        }

        public void GainBlock(int amount)
        {
            block += amount;
            Refresh();
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{amount} Block", new Color(0.5f, 0.75f, 1f));
        }

        public void GainStrength(int amount)
        {
            strength += amount;
            Refresh();
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{amount} Strength", new Color(1f, 0.85f, 0.4f));
        }

        public void Heal(int amount)
        {
            int healed = Mathf.Min(amount, maxHp - hp);
            hp += healed;
            Refresh();
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"+{healed} HP", new Color(0.45f, 1f, 0.5f));
        }

        /// <summary>Mất máu trực tiếp, không qua Block (vd giữ lá Dread cuối lượt).</summary>
        public void LoseHp(int amount, string reason)
        {
            int lost = Mathf.Min(hp, amount);
            hp -= lost;
            Refresh();
            FloatingText.Spawn(transform.position + Vector3.up * 0.8f, $"-{lost} HP ({reason})", new Color(1f, 0.4f, 0.6f), 3.5f);
        }

        public void ClearBlock()
        {
            block = 0;
            Refresh();
        }
    }
}
