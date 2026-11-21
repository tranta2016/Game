using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Viền tối quanh màn hình + ánh đuốc cam chập chờn. Một canvas sống qua mọi scene,
    /// sortingOrder âm nên nằm trên thế giới (combat/map) nhưng dưới các canvas UI khác.
    /// </summary>
    public class DungeonAtmosphere : MonoBehaviour
    {
        Image vignette, warmth;

        public static void Spawn()
        {
            var go = new GameObject("DungeonAtmosphere");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;
            var a = go.AddComponent<DungeonAtmosphere>();
            a.warmth = a.Layer("TorchLight", null, DungeonTheme.Torch);
            a.vignette = a.Layer("Vignette", MakeVignette(), Color.black);
        }

        Image Layer(string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        void Update()
        {
            // 2 tần số Perlin chồng nhau cho cảm giác lửa thật, không đều như sin
            float t = Time.unscaledTime;
            float n = Mathf.PerlinNoise(t * 2.3f, 0f) * 0.7f + Mathf.PerlinNoise(t * 7.1f, 5f) * 0.3f;
            warmth.color = new Color(warmth.color.r, warmth.color.g, warmth.color.b, Mathf.Lerp(0.02f, 0.07f, n));
            vignette.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.88f, 0.72f, n));
        }

        static Sprite MakeVignette()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(0.45f, 1f, d) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }
    }
}
