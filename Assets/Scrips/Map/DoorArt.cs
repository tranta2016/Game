using UnityEngine;

namespace RunMap
{
    /// <summary>
    /// Cửa hầm ngục cho nút "Enter the Dungeon" (node Ancient), vẽ bằng code, tạo 1 lần rồi giữ lại:
    /// khung đá vòm, lòng cửa tối, ánh sáng trong cửa và 2 cánh gỗ (pivot ở bản lề để mở bằng scale X).
    /// Toạ độ vẽ: x 0..1, y 0..1.25 (cửa cao 1.25 lần rộng).
    /// </summary>
    public static class DoorArt
    {
        const int W = 128, H = 160;
        public const float Aspect = 1.25f;
        public const float HingeL = 0.16f, HingeR = 0.84f;   // mép trong của khung = bản lề

        static Sprite frame, interior, glow, leafL, leafR;
        public static Sprite Frame => frame != null ? frame : frame = Draw(FrameColor, new Vector2(0.5f, 0.5f));
        public static Sprite Interior => interior != null ? interior : interior = Draw(InteriorColor, new Vector2(0.5f, 0.5f));
        public static Sprite Glow => glow != null ? glow : glow = Draw(GlowColor, new Vector2(0.5f, 0.5f));
        public static Sprite LeafL => leafL != null ? leafL : leafL = Draw((x, y) => LeafColor(x, y, false), new Vector2(HingeL, 0.5f));
        public static Sprite LeafR => leafR != null ? leafR : leafR = Draw((x, y) => LeafColor(x, y, true), new Vector2(HingeR, 0.5f));

        static bool Arch(float x, float y, float half)
        {
            if (Mathf.Abs(x - 0.5f) > half || y < 0f) return false;
            if (y <= 0.75f) return true;
            float dx = x - 0.5f, dy = y - 0.75f;
            return dx * dx + dy * dy <= half * half;
        }

        static bool Outer(float x, float y) => Arch(x, y, 0.5f);
        static bool Inner(float x, float y) => Arch(x, y, 0.34f);

        static float Noise(float x, float y)
        {
            float n = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
            return n - Mathf.Floor(n);
        }

        static Color FrameColor(float x, float y)
        {
            if (!Outer(x, y) || Inner(x, y)) return Color.clear;
            var c = new Color(0.4f, 0.37f, 0.34f) * (0.88f + 0.12f * Noise(Mathf.Floor(x * 9f), Mathf.Floor(y * 9f)));
            bool joint;
            if (y <= 0.75f) // trụ: hàng đá so le
            {
                float row = y / 0.15f;
                bool odd = Mathf.FloorToInt(row) % 2 == 1;
                float col = (x < 0.5f ? x : 1f - x) / 0.08f + (odd ? 0.5f : 0f);
                joint = row - Mathf.Floor(row) < 0.08f || col - Mathf.Floor(col) < 0.1f && Mathf.Abs(x - 0.5f) > 0.38f;
            }
            else // vòm: đá xếp toả tròn
            {
                float a = Mathf.Atan2(y - 0.75f, x - 0.5f) * Mathf.Rad2Deg / 22.5f;
                joint = a - Mathf.Floor(a) < 0.08f;
            }
            if (joint) c *= 0.55f;
            if (!Outer(x - 0.025f, y - 0.025f) || Inner(x + 0.02f, y + 0.02f)) c *= 0.7f; // mép tối
            c.a = 1f;
            return c;
        }

        static Color InteriorColor(float x, float y)
        {
            if (!Inner(x, y)) return Color.clear;
            return Color.Lerp(new Color(0.02f, 0.015f, 0.03f), new Color(0.1f, 0.06f, 0.05f), 1f - y / 1.1f);
        }

        static Color GlowColor(float x, float y)
        {
            if (!Inner(x, y)) return Color.clear;
            float dx = (x - 0.5f) / 0.34f, dy = y / 1.1f;
            float k = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx * 0.6f + dy * dy));
            return new Color(1f, 0.82f, 0.45f, 0.35f + 0.65f * k);
        }

        static Color LeafColor(float x, float y, bool right)
        {
            if (!Inner(x, y) || (right ? x < 0.5f : x >= 0.5f)) return Color.clear;
            float lx = right ? 1f - x : x;                          // toạ độ tính từ bản lề bên trái
            float plank = (lx - HingeL) / 0.085f;
            var c = new Color(0.38f, 0.22f, 0.12f) * (0.85f + 0.15f * Noise(Mathf.Floor(plank), 1f));
            c *= 0.92f + 0.08f * Mathf.Sin(y * 90f + Mathf.Floor(plank) * 3f);   // vân gỗ
            if (plank - Mathf.Floor(plank) < 0.1f) c *= 0.55f;                   // khe ván
            bool band = Mathf.Abs(y - 0.22f) < 0.03f || Mathf.Abs(y - 0.68f) < 0.03f;
            if (band) c = new Color(0.22f, 0.22f, 0.24f);                       // đai sắt
            float rx = lx - 0.43f, ry = y - 0.45f, rr = Mathf.Sqrt(rx * rx + ry * ry);
            if (Mathf.Abs(rr - 0.035f) < 0.01f) c = new Color(0.65f, 0.55f, 0.3f); // vòng nắm cửa
            if (Mathf.Abs(lx - 0.5f) < 0.008f) c *= 0.4f;                        // khe giữa 2 cánh
            c.a = 1f;
            return c;
        }

        static Sprite Draw(System.Func<float, float, Color> f, Vector2 pivot)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Door",
            };
            var px = new Color[W * H];
            const int ss = 2;
            for (int j = 0; j < H; j++)
            for (int i = 0; i < W; i++)
            {
                Color sum = Color.clear;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                    sum += f((i + (sx + 0.5f) / ss) / W, (j + (sy + 0.5f) / ss) / H * Aspect);
                px[j * W + i] = sum / (ss * ss);
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), pivot, W);   // rộng 1 unit
        }
    }
}
