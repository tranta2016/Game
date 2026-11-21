using Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Theme "Deep Dungeon": đá tối, viền đồng, đuốc cam. Không dùng ảnh: sprite đá vát góc (ShapeFactory.Plate)
    /// tô màu bằng Image.color nên các màu code đặt lúc chạy (màu hero, màu tier) vẫn đúng.
    /// Gọi Skin(root) ở Awake/Start của mỗi prefab UI.
    /// </summary>
    public static class DungeonTheme
    {
        public static readonly Color Stone = new Color(0.20f, 0.18f, 0.17f);
        public static readonly Color StoneDark = new Color(0.10f, 0.09f, 0.08f);
        public static readonly Color StoneWarm = new Color(0.33f, 0.27f, 0.22f);
        public static readonly Color Bronze = new Color(0.66f, 0.47f, 0.24f);
        public static readonly Color Torch = new Color(1f, 0.58f, 0.18f);
        public static readonly Color Ember = new Color(0.78f, 0.30f, 0.12f);
        public static readonly Color Parchment = new Color(0.92f, 0.84f, 0.68f);
        public static readonly Color Shadow = new Color(0.03f, 0.02f, 0.02f);

        // Ảnh có nội dung riêng (chân dung, icon, thanh fill, rương) thì giữ nguyên
        static readonly string[] Keep = { "Icon", "Portrait", "Art", "Glow", "Fill", "Handle", "Body", "Lid", "Lock", "CostOrb", "Band" };

        public static void Skin(Transform root)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.sprite != null || System.Array.Exists(Keep, k => img.name.Contains(k))) continue;
                var button = img.GetComponent<Button>();
                if (button != null) SkinButton(button, img);
                else if (img.color.a < 0.9f) img.color = new Color(Shadow.r, Shadow.g, Shadow.b, Mathf.Max(img.color.a, 0.8f)); // lớp phủ tối
                else
                {
                    img.sprite = ShapeFactory.Plate;
                    img.type = Image.Type.Sliced;
                    // màu mặc định (tối/xám) → đá; màu có chủ ý (tier, hero) → giữ, chỉ thêm vân đá
                    if (Saturation(img.color) < 0.25f) img.color = img.name.Contains("Inner") ? StoneDark : Stone;
                }
            }

            foreach (var s in root.GetComponentsInChildren<Slider>(true))
            {
                if (s.fillRect && s.fillRect.TryGetComponent(out Image f)) f.color = Torch;
                if (s.handleRect && s.handleRect.TryGetComponent(out Image h)) { h.sprite = ShapeFactory.Plate; h.type = Image.Type.Sliced; h.color = Bronze; }
            }

            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.name.Contains("Title"))
                {
                    t.color = Torch;
                    t.characterSpacing = 6f;
                    t.fontStyle |= FontStyles.UpperCase;
                }
                else if (Saturation(t.color) < 0.2f && t.color.grayscale > 0.6f) t.color = Parchment; // chữ trắng mặc định
            }
        }

        static void SkinButton(Button b, Image img)
        {
            img.sprite = ShapeFactory.Plate;
            img.type = Image.Type.Sliced;
            if (Saturation(img.color) < 0.25f) img.color = StoneWarm;
            if (!img.TryGetComponent(out Outline o)) o = img.gameObject.AddComponent<Outline>();
            o.effectColor = Bronze;
            o.effectDistance = new Vector2(2f, -2f);

            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.82f, 0.6f);   // ánh đuốc khi hover
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.7f, 0.55f, 0.45f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            if (!b.TryGetComponent<DungeonButtonFx>(out _)) b.gameObject.AddComponent<DungeonButtonFx>();
        }

        static float Saturation(Color c)
        {
            Color.RGBToHSV(c, out _, out float s, out float v);
            return v < 0.05f ? 0f : s;
        }
    }
}
