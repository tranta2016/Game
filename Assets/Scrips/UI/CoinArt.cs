using UnityEngine;

namespace GameUI
{
    /// <summary>
    /// Hình 2 mặt đồng xu: Heads = mặt trời, Tails = trăng lưỡi liềm.
    /// Có ảnh Resources/UI/Coin/coin_heads, coin_tails thì dùng ảnh; không thì vẽ bằng code (tạo 1 lần rồi giữ lại).
    /// </summary>
    public static class CoinArt
    {
        const int Size = 256;
        static Sprite heads, tails;

        public static Sprite Heads => heads != null ? heads : heads = Resources.Load<Sprite>("UI/Coin/coin_heads") ?? Draw(Sun);
        public static Sprite Tails => tails != null ? tails : tails = Resources.Load<Sprite>("UI/Coin/coin_tails") ?? Draw(Moon);

        static readonly Color GoldLight = new Color(1f, 0.88f, 0.45f);
        static readonly Color GoldDark = new Color(0.72f, 0.5f, 0.15f);
        static readonly Color RimDark = new Color(0.5f, 0.33f, 0.08f);
        static readonly Color Emboss = new Color(0.58f, 0.38f, 0.1f);

        // Ký hiệu trên toạ độ u, v trong [-1, 1]
        static bool Sun(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r < 0.24f) return true;
            if (r < 0.32f || r > 0.6f) return false;
            float a = Mathf.Atan2(v, u);
            float step = Mathf.PI / 4f;                                  // 8 tia
            float d = Mathf.Abs(Mathf.Repeat(a + step / 2f, step) - step / 2f);
            return d < (0.6f - r) * 0.55f;                               // tia nhọn dần ra ngoài
        }

        static bool Moon(float u, float v)
        {
            bool outer = u * u + v * v < 0.46f * 0.46f;
            float du = u - 0.2f, dv = v - 0.12f;
            return outer && du * du + dv * dv > 0.38f * 0.38f;
        }

        static Sprite Draw(System.Func<float, float, bool> symbol)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "Coin",
            };
            var px = new Color[Size * Size];
            const int ss = 2; // siêu lấy mẫu 2×2 cho viền mịn
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                Color sum = Color.clear;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float u = (x + (sx + 0.5f) / ss) / Size * 2f - 1f;
                    float v = (y + (sy + 0.5f) / ss) / Size * 2f - 1f;
                    sum += Shade(u, v, symbol);
                }
                px[y * Size + x] = sum / (ss * ss);
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Color Shade(float u, float v, System.Func<float, float, bool> symbol)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            if (r > 0.98f) return Color.clear;
            float light = Mathf.Clamp01(0.5f + 0.5f * (v - u) * 0.7f);  // sáng từ góc trên trái

            if (r > 0.84f) // viền khía răng cưa
            {
                float ridge = 0.85f + 0.15f * Mathf.Sin(Mathf.Atan2(v, u) * 70f);
                return Color.Lerp(RimDark, GoldLight, light) * ridge + new Color(0, 0, 0, 1f - ridge);
            }
            if (r > 0.78f) return Color.Lerp(RimDark, GoldDark, light);      // rãnh trong
            var c = Color.Lerp(GoldDark, GoldLight, light);
            c = Color.Lerp(c, Color.white, Mathf.Pow(Mathf.Clamp01(1f - r * 1.6f), 3f) * 0.25f); // ánh sáng giữa

            if (symbol(u, v))
            {
                const float d = 0.025f;
                if (!symbol(u - d, v + d)) return Color.Lerp(GoldLight, Color.white, 0.4f); // mép sáng (nổi lên)
                if (!symbol(u + d, v - d)) return RimDark;                                  // mép tối
                return Emboss;
            }
            return c;
        }
    }
}
