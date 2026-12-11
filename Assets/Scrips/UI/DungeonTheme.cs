using Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Theme "Deep Dungeon": đá tối, viền đồng, đuốc cam.
    /// Panel / nút / slider màu mặc định dùng ảnh skin 9-slice ở Resources/UI/Skin. Chỗ còn lại (viền Border/Frame đổi màu
    /// tier/hero lúc chạy, lá bài, nền phủ kín màn) hoặc khi thiếu ảnh: sprite đá vát góc (ShapeFactory.Plate) tô bằng Image.color.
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

        // Ảnh skin gen to (~450px): thu viền 9-slice còn 1/2.5 cho vừa nút cao 80px
        const float SkinScale = 2.5f;
        // Khung ô trang bị (cao 140-170px, chứa 3 dòng chữ): viền mảnh hơn, thanh đồng ~17px (GearSlotView.PadX/PadY tính theo số này)
        public const float GearFrameScale = 3.5f;

        static Sprite SkinArt(string name) => Resources.Load<Sprite>("UI/Skin/" + name);

        public static void Skin(Transform root)
        {
            // slider trước, để Background của slider không bị lấy làm panel
            foreach (var s in root.GetComponentsInChildren<Slider>(true))
            {
                var bg = s.transform.Find("Background");
                if (bg != null && bg.TryGetComponent(out Image track) && UseSkin(track, SkinArt("ui_slider_track")))
                {
                    track.rectTransform.anchorMin = Vector2.zero;   // khung rãnh cần cả chiều cao slider, nửa giữa mặc định bị ép dẹt
                    track.rectTransform.anchorMax = Vector2.one;
                }
                if (s.fillRect && s.fillRect.TryGetComponent(out Image f)) f.color = Torch;
                if (s.handleRect && s.handleRect.TryGetComponent(out Image h))
                {
                    var knob = SkinArt("ui_slider_handle");
                    if (knob != null)
                    {
                        h.sprite = knob;
                        h.type = Image.Type.Simple;
                        h.preserveAspect = true;
                        h.color = Color.white;
                        var size = h.rectTransform.sizeDelta;
                        h.rectTransform.sizeDelta = new Vector2(Mathf.Max(size.x, ((RectTransform)s.transform).rect.height), size.y);   // núm tròn to bằng chiều cao slider
                    }
                    else { h.sprite = ShapeFactory.Plate; h.type = Image.Type.Sliced; h.color = Bronze; }
                }
            }

            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.sprite != null || System.Array.Exists(Keep, k => img.name.Contains(k))) continue;
                var button = img.GetComponent<Button>();
                if (button != null) SkinButton(button, img);
                else if (img.color.a < 0.9f) img.color = new Color(Shadow.r, Shadow.g, Shadow.b, Mathf.Max(img.color.a, 0.8f)); // lớp phủ tối
                else
                {
                    bool skinned = Skinnable(img) && !FullScreen(img)
                        && UseSkin(img, SkinArt(img.name.Contains("Inner") ? "ui_panel_inner" : "ui_panel"),
                                   img.GetComponentInParent<GearSlotView>(true) != null ? GearFrameScale : SkinScale);
                    if (!skinned)
                    {
                        img.sprite = ShapeFactory.Plate;
                        img.type = Image.Type.Sliced;
                        // màu mặc định (tối/xám) → đá; màu có chủ ý (tier, hero) → giữ, chỉ thêm vân đá
                        if (Saturation(img.color) < 0.25f) img.color = img.name.Contains("Inner") ? StoneDark : Stone;
                    }
                }
            }

            // Font chung của game = font mặc định trong TMP Settings (Magicmedieval); chữ trong prefab còn trỏ font cũ thì đổi
            var gameFont = TMP_Settings.defaultFontAsset;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (gameFont != null && t.font != gameFont) t.font = gameFont;   // đổi font cũng đổi về material mặc định của font (mặt chữ trắng)
                if (t.name.Contains("Title"))
                {
                    t.color = Torch;
                    t.characterSpacing = 6f;
                    t.fontStyle |= FontStyles.UpperCase;
                }
                else if (Saturation(t.color) < 0.2f && t.color.grayscale > 0.6f) t.color = Parchment; // chữ trắng mặc định
            }
        }

        /// <summary>Gắn ảnh skin 9-slice, bỏ tô màu. False nếu thiếu ảnh (chỗ gọi dùng đá vát).</summary>
        static bool UseSkin(Image img, Sprite s, float scale = SkinScale)
        {
            if (s == null) return false;
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = scale;
            img.color = Color.white;
            return true;
        }

        // Chỉ chỗ màu mặc định (xám / xanh đá của prefab). Border/Frame đổi màu tier/hero lúc chạy; lá bài phải giống lá trong trận.
        static bool Skinnable(Image img) =>
            Saturation(img.color) < 0.4f && !img.name.Contains("Border") && !img.name.Contains("Frame")
            && img.GetComponentInParent<CardUiView>(true) == null;

        // Nền phủ kín màn (Background, Chooser...): khung skin sẽ dính sát mép màn hình
        static bool FullScreen(Image img) =>
            img.rectTransform.anchorMin == Vector2.zero && img.rectTransform.anchorMax == Vector2.one;

        static void SkinButton(Button b, Image img)
        {
            bool skinned = Skinnable(img) && UseSkin(img, SkinArt("ui_button"));
            if (!skinned)
            {
                img.sprite = ShapeFactory.Plate;
                img.type = Image.Type.Sliced;
                if (Saturation(img.color) < 0.25f) img.color = StoneWarm;
                if (!img.TryGetComponent(out Outline o)) o = img.gameObject.AddComponent<Outline>();
                o.effectColor = Bronze;
                o.effectDistance = new Vector2(2f, -2f);
            }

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
