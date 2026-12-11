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

        // (tâm, cỡ) các ô trong ảnh khung card_frame, đo từ ảnh 374x531. Lá uGUI (CardUiView, 200x280 px) dùng cùng số x100.
        internal static readonly (Vector2 pos, Vector2 size)
            FramedArt = (new Vector2(0, 0.47f), new Vector2(1.4f, 0.78f)),    // phủ kín ô tranh, phần thừa nằm dưới khung
            FramedTitle = (new Vector2(0, 1.14f), new Vector2(1.2f, 0.26f)),  // băng tên
            FramedType = (new Vector2(0, 0f), new Vector2(1.6f, 0.22f)),      // dải tối giữa ô tranh và ô chữ
            FramedDesc = (new Vector2(0, -0.67f), new Vector2(1.5f, 0.95f));  // ô chữ

        public CardData Base { get; private set; }
        public CardData Shown { get; private set; }

        public Vector3 targetPos;
        public Quaternion targetRot = Quaternion.identity;
        public float targetScale = 1f;
        public float moveSpeed = 14f;

        SortingGroup group;
        BoxCollider2D hitbox;
        Transform visuals;
        SpriteRenderer glow, rim;
        static readonly Color RimColor = new Color(1f, 0.84f, 0.3f);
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

        /// <summary>Đổi lá gốc (Epiphany bừng tỉnh lá đang trên tay).</summary>
        public void SetBase(CardData baseData, CardData shown)
        {
            Base = baseData;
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
                new Vector2(Width + 0.18f, Height + 0.18f), Vector3.zero, -1);
            // Lá đã Epiphany: viền vàng sáng (nhấp nháy trong Update)
            rim = data.upgraded
                ? ShapeFactory.MakeSprite(visuals, "EpiphanyRim", ShapeFactory.Plate, RimColor,
                    new Vector2(Width + 0.12f, Height + 0.12f), Vector3.zero, 0)
                : null;
            // Ảnh khung card_frame có ô trống cho tranh và chữ: vẽ đè lên tranh (Inner lót dưới cùng)
            var frameArt = CombatArt.Get("card_frame");
            bool framed = frameArt != null;
            ShapeFactory.MakeSprite(visuals, "Frame", framed ? frameArt : ShapeFactory.Plate, frame,
                new Vector2(Width, Height), Vector3.zero, framed ? 3 : 1);
            ShapeFactory.MakeSprite(visuals, "Inner", ShapeFactory.Plate,
                data.isDebuff ? new Color(0.09f, 0.04f, 0.1f) : new Color(0.13f, 0.13f, 0.16f),
                new Vector2(Width - 0.16f, Height - 0.16f), Vector3.zero, framed ? 1 : 2);
            var artBox = framed ? FramedArt : (pos: new Vector2(0, 0.33f), size: new Vector2(Width - 0.4f, 0.9f));
            var titleBox = framed ? FramedTitle : (pos: new Vector2(0, 1.08f), size: new Vector2(Width - 0.5f, 0.45f));
            var typeBox = framed ? FramedType : (pos: new Vector2(0, -0.3f), size: new Vector2(Width, 0.3f));
            var descBox = framed ? FramedDesc : (pos: new Vector2(0, -0.85f), size: new Vector2(Width - 0.3f, 0.95f));
            var art = GameArt.ArtLibrary.Card(data);
            ShapeFactory.MakeSprite(visuals, "Art", art != null ? art : ShapeFactory.Plate, art != null ? Color.white : data.ArtColor,
                artBox.size, artBox.pos, framed ? 2 : 3);

            var title = ShapeFactory.MakeText(visuals, "Title", data.title, 2.8f, Color.white,
                titleBox.pos, 4, titleBox.size, FontStyles.Bold);
            // Tên dài: thu chữ nhỏ lại cho vừa một dòng thay vì xuống dòng tràn khung
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 1.4f;
            title.fontSizeMax = 2.8f;
            title.characterWidthAdjustment = 30f;   // tên dài: ép bề ngang chữ trước, rồi mới thu cỡ chữ
            if (framed) { title.outlineWidth = 0.2f; title.outlineColor = Color.black; }   // chữ trắng trên băng đá đã tô màu
            ShapeFactory.MakeText(visuals, "Type", $"{data.type} · {data.OwnerName}", framed ? 1.5f : 1.8f,
                Color.Lerp(data.OwnerColor, Color.white, 0.5f),
                typeBox.pos, 4, typeBox.size, FontStyles.Italic);
            descText = ShapeFactory.MakeText(visuals, "Desc", "", 2.0f, Color.white,
                descBox.pos, 4, descBox.size);

            CombatArt.Make(visuals, "CostOrb", "card_cost_orb", ShapeFactory.Circle, new Color(0.95f, 0.75f, 0.2f),
                new Vector2(0.62f, 0.62f), new Vector3(-Width / 2f + 0.12f, Height / 2f - 0.12f, 0), 5);
            costText = ShapeFactory.MakeText(visuals, "Cost", data.cost.ToString(), 3.6f, Color.black,
                new Vector3(-Width / 2f + 0.12f, Height / 2f - 0.12f, 0), 6, new Vector2(0.6f, 0.6f), FontStyles.Bold);
            var gem = RarityArt(data.rarity);
            if (gem != null)
                ShapeFactory.MakeSprite(visuals, "Rarity", gem, Color.white, CombatArt.Fit(gem, new Vector2(0.32f, 0.32f)),
                    new Vector3(0, -Height / 2f + 0.07f, 0), 5);

            glow.enabled = wasPlayable;
        }

        /// <summary>Viên đá độ hiếm giữa mép dưới lá (Resources/UI/Combat/rarity_common|uncommon|rare); lá khởi đầu không có.</summary>
        public static Sprite RarityArt(CardRarity r) =>
            r == CardRarity.Starter ? null : CombatArt.Get("rarity_" + r.ToString().ToLowerInvariant());

        /// <summary>teamStrength = Strength chung + damage vũ khí của chủ lá; bonusBlock = Block từ áo.</summary>
        public void RefreshText(int teamStrength, int bonusBlock = 0, int combo = -1, int partyBlock = -1)
        {
            descText.text = Shown.Describe(teamStrength, bonusBlock, combo, partyBlock);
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
            if (rim != null)
            {
                var c = RimColor;
                c.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
                rim.color = c;
            }
        }
    }
}
