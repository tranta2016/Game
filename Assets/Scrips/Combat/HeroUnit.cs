using System.Collections;
using UnityEngine;
using TMPro;

namespace Combat
{
    /// <summary>
    /// Một nhân vật trong đội: hình đứng trên sân + ô chân dung trên thanh HUD
    /// (tên, thanh sanity, trạng thái INSANE / FREE ULT).
    /// </summary>
    public class HeroUnit : MonoBehaviour
    {
        public Hero id;
        public float sanity;
        public float maxSanity = 100f;
        public bool insane;
        public bool freeUlt;    // được dùng Ultimate miễn phí 1 lần sau khi hồi phục

        SpriteRenderer body;
        Sprite normalSprite, panicSprite, ultSprite;
        bool casting;   // đang tung Ultimate
        Color restColor;
        SpriteRenderer madAura;
        Vector3 homePos;

        // Ô chân dung trên HUD
        Transform sanFill;
        float barWidth;
        float barX;
        TextMeshPro sanText, stateText;
        SpriteRenderer panelBorder;

        public void Build(Hero hero, Sprite sprite, Vector2 size, float maxSan, Vector3 portraitPos, float spriteScale = 1f)
        {
            id = hero;
            maxSanity = maxSan;
            homePos = transform.position;
            Color c = HeroInfo.Color(hero);
            restColor = sprite != null ? Color.white : c;

            madAura = ShapeFactory.MakeSprite(transform, "MadAura", ShapeFactory.Circle, new Color(0.6f, 0.1f, 0.8f, 0.45f),
                new Vector2(size.x * 1.45f, size.y * 1.25f), Vector3.zero, 9);
            madAura.enabled = false;

            body = ShapeFactory.MakeSprite(transform, "Body", sprite != null ? sprite : ShapeFactory.Circle,
                restColor, size, Vector3.zero, 10);
            normalSprite = sprite;
            if (sprite != null)
            {
                // Sprite thật: giữ đúng tỉ lệ ảnh (Pixels Per Unit trong Import Settings), pivot ở chân → đặt chân ở đáy khung
                body.transform.localScale = Vector3.one * spriteScale;
                body.transform.localPosition = new Vector3(0, -size.y / 2f, 0);
            }
            CombatFx.Idle(body.transform, -size.y / 2f, 0.025f);

            BuildPortrait(portraitPos, sprite);
            Refresh();
        }

        void BuildPortrait(Vector3 pos, Sprite sprite)
        {
            // Đặt riêng ra ngoài để ô chân dung không rung theo khi nhân vật bị đánh
            var panel = new GameObject($"Portrait_{id}").transform;
            panel.position = pos;

            const float w = 2.5f, h = 0.85f;
            Color c = HeroInfo.Color(id);

            panelBorder = ShapeFactory.MakeSprite(panel, "Border", ShapeFactory.Plate, c, new Vector2(w, h), Vector3.zero, 60);
            ShapeFactory.MakeSprite(panel, "Bg", ShapeFactory.Plate, new Color(0.08f, 0.08f, 0.1f, 0.92f),
                new Vector2(w - 0.08f, h - 0.08f), Vector3.zero, 61);

            // Ô chân dung nhỏ bên trái (hình tạm)
            var faceSprite = GameArt.ArtLibrary.Portrait(id);
            if (faceSprite == null) faceSprite = sprite;   // không dùng ?? với Object của Unity
            var face = ShapeFactory.MakeSprite(panel, "Face", faceSprite != null ? faceSprite : ShapeFactory.Circle,
                faceSprite != null ? Color.white : c, new Vector2(0.62f, 0.62f), new Vector3(-w / 2f + 0.42f, 0, 0), 62);
            if (faceSprite != null)
            {
                // Co đều cho vừa ô 0.62 × 0.62, không kéo méo
                Vector2 n = faceSprite.bounds.size;
                float k = 0.62f / Mathf.Max(n.x, n.y);
                face.transform.localScale = new Vector3(k, k, 1f);
            }

            barX = 0.4f;
            var nameText = ShapeFactory.MakeText(panel, "Name", HeroInfo.Name(id), 2.2f, Color.white,
                new Vector3(barX - 0.2f, 0.19f, 0), 63, new Vector2(1.1f, 0.3f), FontStyles.Bold);
            nameText.alignment = TextAlignmentOptions.Left;
            stateText = ShapeFactory.MakeText(panel, "State", "", 1.7f, new Color(1f, 0.5f, 1f),
                new Vector3(barX + 0.3f, 0.19f, 0), 63, new Vector2(0.9f, 0.3f), FontStyles.Bold);
            stateText.alignment = TextAlignmentOptions.Right;

            barWidth = 1.5f;
            float barY = -0.13f;
            ShapeFactory.MakeSprite(panel, "SanBack", ShapeFactory.Square, new Color(0.2f, 0.2f, 0.24f),
                new Vector2(barWidth, 0.24f), new Vector3(barX, barY, 0), 62);
            sanFill = ShapeFactory.MakeSprite(panel, "SanFill", ShapeFactory.Square, new Color(0.62f, 0.3f, 0.9f),
                new Vector2(barWidth, 0.24f), new Vector3(barX, barY, 0), 63).transform;
            sanText = ShapeFactory.MakeText(panel, "SanText", "", 1.8f, Color.white,
                new Vector3(barX, barY, 0), 64, new Vector2(barWidth, 0.26f), FontStyles.Bold);
        }

        public void Refresh()
        {
            float ratio = maxSanity > 0 ? Mathf.Clamp01(sanity / maxSanity) : 0f;
            float w = barWidth * ratio;
            sanFill.localScale = new Vector3(w / ShapeFactory.Square.bounds.size.x, sanFill.localScale.y, 1);
            sanFill.localPosition = new Vector3(barX - barWidth / 2f + w / 2f, sanFill.localPosition.y, 0);
            sanText.text = $"Sanity {Mathf.CeilToInt(sanity)}/{maxSanity:0}";

            madAura.enabled = insane;
            if (normalSprite != null)
                body.sprite = casting && ultSprite != null ? ultSprite
                            : insane && panicSprite != null ? panicSprite
                            : normalSprite;
            panelBorder.color = insane ? new Color(0.75f, 0.2f, 0.95f) : HeroInfo.Color(id);
            if (insane) stateText.text = "INSANE";
            else if (freeUlt) stateText.text = "<color=#FFD24A>FREE ULT</color>";
            else stateText.text = "";
        }

        /// <summary>Hình khi INSANE. Cần cùng Pixels Per Unit và pivot ở chân như hình thường.</summary>
        public void SetPanicSprite(Sprite s)
        {
            panicSprite = s;
            Refresh();
        }

        /// <summary>Hình khi tung Ultimate. Cần cùng Pixels Per Unit và pivot ở chân như hình thường.</summary>
        public void SetUltSprite(Sprite s) => ultSprite = s;

        public void SetCasting(bool on)
        {
            casting = on;
            Refresh();
        }

        public Transform Visual => body.transform;   // hình thân, dùng cho hiệu ứng nhún

        public void Flash() => CombatFx.Hit(transform, homePos, body, restColor);

        public IEnumerator Lunge(Vector3 toward) => CombatFx.Lunge(transform, homePos, body.transform, toward);
    }
}
