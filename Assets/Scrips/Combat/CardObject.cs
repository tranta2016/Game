using UnityEngine;
using UnityEngine.Rendering;
using TMPro;

namespace Combat
{
    /// <summary>
    /// Hiển thị một lá bài trên bàn và tự trượt mượt tới vị trí đích.
    /// Base = lá gốc trong bộ bài; Shown = lá đang hiển thị (có thể là Dread khi chủ lá phát điên).
    /// </summary>
    public class CardObject : MonoBehaviour
    {
        public const float Width = 2.0f;
        public const float Height = 2.8f;

        public CardData Base { get; private set; }
        public CardData Shown { get; private set; }

        public Vector3 targetPos;
        public Quaternion targetRot = Quaternion.identity;
        public float targetScale = 1f;
        public float moveSpeed = 14f;

        SortingGroup group;
        BoxCollider2D hitbox;
        Transform visuals;
        SpriteRenderer glow;
        TextMeshPro descText, costText;

        public int SortOrder
        {
            get => group.sortingOrder;
            set => group.sortingOrder = value;
        }

        public void Build(CardData baseData, CardData shown)
        {
            Base = baseData;
            group = gameObject.AddComponent<SortingGroup>();
            hitbox = gameObject.AddComponent<BoxCollider2D>();
            hitbox.size = new Vector2(Width, Height);
            SetShown(shown);
        }

        /// <summary>Đổi lá đang hiển thị (vd biến thành Dread hoặc trở lại bình thường).</summary>
        public void SetShown(CardData data)
        {
            bool wasPlayable = glow != null && glow.enabled;
            Shown = data;
            if (visuals != null) Destroy(visuals.gameObject);
            visuals = new GameObject("Visuals").transform;
            visuals.SetParent(transform, false);

            Color frame = data.FrameColor;

            glow = ShapeFactory.MakeSprite(visuals, "Glow", ShapeFactory.Plate, new Color(0.4f, 1f, 0.5f, 0.85f),
                new Vector2(Width + 0.18f, Height + 0.18f), Vector3.zero, 0);
            ShapeFactory.MakeSprite(visuals, "Frame", ShapeFactory.Plate, frame,
                new Vector2(Width, Height), Vector3.zero, 1);
            ShapeFactory.MakeSprite(visuals, "Inner", ShapeFactory.Plate,
                data.isDebuff ? new Color(0.09f, 0.04f, 0.1f) : new Color(0.13f, 0.13f, 0.16f),
                new Vector2(Width - 0.16f, Height - 0.16f), Vector3.zero, 2);
            var art = GameArt.ArtLibrary.Card(data);
            ShapeFactory.MakeSprite(visuals, "Art", art != null ? art : ShapeFactory.Plate, art != null ? Color.white : data.ArtColor,
                new Vector2(Width - 0.4f, 0.9f), new Vector3(0, 0.33f, 0), 3);

            ShapeFactory.MakeText(visuals, "Title", data.title, 2.8f, Color.white,
                new Vector3(0, 1.08f, 0), 4, new Vector2(Width - 0.5f, 0.45f), FontStyles.Bold);
            ShapeFactory.MakeText(visuals, "Type", $"{data.type} · {HeroInfo.Name(data.owner)}", 1.8f,
                Color.Lerp(HeroInfo.Color(data.owner), Color.white, 0.5f),
                new Vector3(0, -0.3f, 0), 4, new Vector2(Width, 0.3f), FontStyles.Italic);
            descText = ShapeFactory.MakeText(visuals, "Desc", "", 2.0f, Color.white,
                new Vector3(0, -0.85f, 0), 4, new Vector2(Width - 0.3f, 0.95f));

            ShapeFactory.MakeSprite(visuals, "CostOrb", ShapeFactory.Circle, new Color(0.95f, 0.75f, 0.2f),
                new Vector2(0.62f, 0.62f), new Vector3(-Width / 2f + 0.12f, Height / 2f - 0.12f, 0), 5);
            costText = ShapeFactory.MakeText(visuals, "Cost", data.cost.ToString(), 3.6f, Color.black,
                new Vector3(-Width / 2f + 0.12f, Height / 2f - 0.12f, 0), 6, new Vector2(0.6f, 0.6f), FontStyles.Bold);

            glow.enabled = wasPlayable;
        }

        /// <summary>teamStrength = Strength chung + damage vũ khí của chủ lá; bonusBlock = Block từ áo.</summary>
        public void RefreshText(int teamStrength, int bonusBlock = 0)
        {
            descText.text = Shown.Describe(teamStrength, bonusBlock);
            costText.text = Shown.cost.ToString();
        }

        public void SetPlayable(bool on) => glow.enabled = on;

        public void SetInteractable(bool on) => hitbox.enabled = on;

        public void SnapToTarget()
        {
            transform.position = targetPos;
            transform.rotation = targetRot;
            transform.localScale = Vector3.one * targetScale;
        }

        void Update()
        {
            float k = 1f - Mathf.Exp(-moveSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, targetPos, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, k);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, k);
        }
    }
}
