using System.Collections.Generic;
using UnityEngine;

namespace Combat
{
    /// <summary>
    /// Sprite UI của màn Combat, đặt trong Assets/Resources/UI/Combat/.
    /// Thiếu file nào thì Get trả về null và chỗ gọi dùng lại hình khối cũ (ShapeFactory).
    /// </summary>
    public static class CombatArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (!cache.TryGetValue(name, out var s) || s == null)
            {
                s = Resources.Load<Sprite>("UI/Combat/" + name);
                cache[name] = s;
            }
            return s;
        }

        public static Sprite Or(string name, Sprite fallback)
        {
            var s = Get(name);
            return s != null ? s : fallback;
        }

        /// <summary>Kích thước lớn nhất vừa trong box mà vẫn giữ đúng tỉ lệ sprite.</summary>
        public static Vector2 Fit(Sprite s, Vector2 box)
        {
            if (s == null) return box;
            Vector2 n = s.bounds.size;
            float k = Mathf.Min(box.x / n.x, box.y / n.y);
            return n * k;
        }

        /// <summary>Tạo SpriteRenderer giữ tỉ lệ ảnh, vừa trong box. Không có sprite thì dùng fallback (kéo giãn theo box).</summary>
        public static SpriteRenderer Make(Transform parent, string objName, string spriteName, Sprite fallback,
            Color fallbackColor, Vector2 box, Vector3 pos, int order)
        {
            var s = Get(spriteName);
            return s != null
                ? ShapeFactory.MakeSprite(parent, objName, s, Color.white, Fit(s, box), pos, order)
                : ShapeFactory.MakeSprite(parent, objName, fallback, fallbackColor, box, pos, order);
        }

        /// <summary>Thay tấm Plate (Sliced, đã có size) bằng ảnh 9-slice cùng tên, giữ nguyên size. Thiếu ảnh thì giữ Plate.</summary>
        public static void Reskin(SpriteRenderer sr, string name)
        {
            var s = Get(name);
            if (s == null) return;
            sr.sprite = s;
            sr.color = Color.white;
        }

        /// <summary>Khung 9-slice có lòng trống đúng bằng inner (viền ảnh = mép lòng khung). Thiếu ảnh thì không vẽ.</summary>
        public static void Frame(Transform parent, string name, Vector2 inner, Vector3 pos, int order)
        {
            var s = Get(name);
            if (s == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            sr.drawMode = SpriteDrawMode.Sliced;
            Vector4 b = s.border / s.pixelsPerUnit;   // x trái, y dưới, z phải, w trên
            sr.size = inner + new Vector2(b.x + b.z, b.y + b.w);
        }

        /// <summary>Đổi sprite của renderer có sẵn mà vẫn giữ nó vừa trong box.</summary>
        public static void Swap(SpriteRenderer sr, Sprite s, Vector2 box)
        {
            if (sr == null || s == null) return;
            sr.sprite = s;
            Vector2 n = s.bounds.size;
            Vector2 size = Fit(s, box);
            sr.transform.localScale = new Vector3(size.x / n.x, size.y / n.y, 1f);
        }
    }
}
