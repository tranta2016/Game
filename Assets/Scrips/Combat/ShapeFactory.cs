using UnityEngine;
using TMPro;

namespace Combat
{
    /// <summary>
    /// Tạo sprite hình khối (vuông, tròn, bo góc, tam giác) và text bằng code,
    /// để combat chạy được mà không cần art. Sau này thay bằng sprite thật.
    /// </summary>
    public static class ShapeFactory
    {
        static Sprite _square, _circle, _plate, _triangle;

        // "== null" thay vì ??=: sprite tạo lúc chạy bị huỷ khi thoát Play Mode / đổi scene test, biến static vẫn giữ object chết
        public static Sprite Square => _square != null ? _square : _square = MakeSprite(16, (x, y, s) => 1f, Vector4.zero);
        public static Sprite Circle => _circle != null ? _circle : _circle = MakeSprite(128, CircleAlpha, Vector4.zero);
        /// <summary>Tấm đá vát góc, có vân và gờ sáng/tối (xám, tô màu bằng color). Dùng Sliced. Theme Deep Dungeon.</summary>
        public static Sprite Plate => _plate != null ? _plate : _plate = MakePlate();
        public static Sprite Triangle => _triangle != null ? _triangle : _triangle = MakeSprite(64, TriangleAlpha, Vector4.zero);

        delegate float AlphaFn(int x, int y, int size);

        static Sprite MakeSprite(int size, AlphaFn fn, Vector4 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(fn(x, y, size)) * 255));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size, 0,
                SpriteMeshType.FullRect, border);
        }

        static float CircleAlpha(int x, int y, int s)
        {
            float r = s / 2f;
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
            return r - d; // khử răng cưa 1px
        }

        static Sprite MakePlate()
        {
            const int s = 64, cut = 7; // vát góc 45°, không bo tròn
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var rng = new System.Random(7); // cố định để lần nào vân đá cũng giống nhau
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Min(x, s - 1 - x), dy = Mathf.Min(y, s - 1 - y);
                    int edge = Mathf.Min(Mathf.Min(dx, dy), dx + dy - cut); // khoảng cách tới mép (kể cả cạnh vát)
                    if (edge < 0) continue;
                    float v = 0.8f + (float)rng.NextDouble() * 0.12f;           // vân đá
                    if (rng.NextDouble() < 0.04) v -= 0.18f;                     // vết rỗ
                    if (edge < 2) v = 0.4f;                                      // rãnh tối ngoài cùng
                    else if (edge < 4) v = x - y < 0 ? 1f : 0.6f;                // gờ: sáng trên-trái, tối dưới-phải
                    byte b = (byte)(Mathf.Clamp01(v) * 255);
                    px[y * s + x] = new Color32(b, b, b, 255);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s, 0,
                SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
        }

        static float TriangleAlpha(int x, int y, int s)
        {
            // Tam giác chỉ lên trên
            float fy = (y + 0.5f) / s;
            float half = (1f - fy) * 0.5f;
            float fx = (x + 0.5f) / s;
            return (half - Mathf.Abs(fx - 0.5f)) * s;
        }

        /// <summary>Tạo SpriteRenderer con. Sprite bo góc dùng chế độ Sliced để góc không bị méo.</summary>
        public static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, Color color,
            Vector2 size, Vector3 localPos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (sprite == Plate)
            {
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = size;
            }
            else
            {
                Vector2 native = sprite.bounds.size;
                go.transform.localScale = new Vector3(size.x / native.x, size.y / native.y, 1f);
            }
            return sr;
        }

        public static TextMeshPro MakeText(Transform parent, string name, string text, float fontSize, Color color,
            Vector3 localPos, int order, Vector2 box, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = box;
            t.sortingOrder = order;
            UseWhiteFace(t);
            return t;
        }

        /// <summary>Ảnh nền phủ kín khung camera (giữ tỉ lệ, cắt phần thừa), gắn vào camera nên cuộn theo.</summary>
        /// <param name="anchorOnImage">Điểm trên ảnh (0..1) cần ghim vào anchorInWorld (toạ độ so với camera); null = căn giữa.</param>
        public static void MakeBackground(Camera cam, Sprite sprite, Vector2? anchorOnImage = null, Vector2 anchorInWorld = default)
        {
            if (sprite == null) return;
            // -98: nằm trên object "Background" cũ đặt sẵn trong scene (sortingOrder -99)
            var sr = MakeSprite(cam.transform, "Background", sprite, Color.white, Vector2.one, new Vector3(0, 0, 20), -98);
            sr.gameObject.AddComponent<BackgroundFit>().Init(cam, sprite, anchorOnImage, anchorInWorld);
        }

        /// <summary>
        /// Material font mặc định của project đang để Face Color = đen (dùng cho prefab CardView).
        /// Text dựng bằng code (world và uGUI) dùng bản sao Face Color = trắng để màu chữ đúng như code đặt.
        /// </summary>
        public static void UseWhiteFace(TMP_Text t)
        {
            if (t.font == null || t.font.material == null) return;
            // mỗi font một bản: material dính atlas của font, dùng nhầm font khác thì chữ vỡ
            if (!whiteFaces.TryGetValue(t.font, out var m) || m == null)
            {
                m = new Material(t.font.material) { name = "Code Text (white face)" };
                m.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
                whiteFaces[t.font] = m;
            }
            t.fontSharedMaterial = m;
        }

        static readonly System.Collections.Generic.Dictionary<TMP_FontAsset, Material> whiteFaces =
            new System.Collections.Generic.Dictionary<TMP_FontAsset, Material>();
    }
}
