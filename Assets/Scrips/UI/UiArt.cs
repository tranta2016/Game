using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Ảnh UI nạp theo tên trong Resources/UI/&lt;thư mục&gt;/&lt;tên&gt; (đặt tên file đúng là tự hiện, như CombatArt).
    /// Thiếu ảnh thì trả null và chỗ gọi giữ giao diện cũ. Danh sách tên: D:\Unity\GeminiRef\ui_prompts.md.
    /// </summary>
    public static class UiArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string path)
        {
            if (!cache.TryGetValue(path, out var s)) cache[path] = s = Resources.Load<Sprite>("UI/" + path);
            return s;
        }

        /// <summary>Icon nhỏ: Resources/UI/Icons (gold, hp, deck, floor, sanity, energy, damage, block, pause, opt_*, concept_*).</summary>
        public static Sprite Icon(string name) => Get("Icons/" + name);
        /// <summary>Nền 16:9 của popup / màn: Resources/UI/Rooms (shop, rest, treasure, reward, loot, chooser, event_*, menu_panel...).</summary>
        public static Sprite Room(string name) => Get("Rooms/" + name);
        /// <summary>Băng rôn chữ: Resources/UI/Banners (victory, defeat, run_complete).</summary>
        public static Sprite Banner(string name) => Get("Banners/" + name);
        /// <summary>Ảnh minh hoạ trang How to Play: Resources/UI/Tutorial.</summary>
        public static Sprite Tutorial(string name) => Get("Tutorial/" + name);
        public static Sprite Logo => Get("logo_deepward");

        /// <summary>Gắn icon bên trái chữ; không có ảnh thì không làm gì (chữ giữ nguyên).</summary>
        public static IconLabel AddIcon(TMP_Text label, string icon, float size = 0f) => IconLabel.Attach(label, Icon(icon), size);

        /// <summary>Ảnh giữ tỉ lệ trong một ô, không chặn chuột.</summary>
        public static Image Picture(RectTransform rt, Sprite s)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.name = rt.name;
            return img;
        }
    }

    /// <summary>
    /// Icon đứng sát trước chữ của một TMP_Text, tự dời theo khi chữ đổi.
    /// Chữ căn trái / giữa được chừa lề trái bằng bề rộng icon nên cả cụm vẫn cân.
    /// </summary>
    public class IconLabel : MonoBehaviour
    {
        const float Gap = 8f;
        TMP_Text label;
        RectTransform icon;
        string shownText;
        float shownWidth;

        public Image Image { get; private set; }

        public static IconLabel Attach(TMP_Text label, Sprite sprite, float size = 0f)
        {
            if (label == null || sprite == null) return null;
            var il = label.GetComponent<IconLabel>();
            if (il == null) il = label.gameObject.AddComponent<IconLabel>();
            il.Setup(label, sprite, size > 0f ? size : label.fontSize * 1.15f);
            return il;
        }

        void Setup(TMP_Text t, Sprite sprite, float size)
        {
            label = t;
            if (icon == null)
            {
                icon = new GameObject("Icon", typeof(RectTransform)).GetComponent<RectTransform>();
                icon.SetParent(t.transform, false);
                icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
                icon.pivot = new Vector2(1f, 0.5f);
                Image = UiArt.Picture(icon, sprite);
            }
            Image.sprite = sprite;
            icon.sizeDelta = new Vector2(size, size);
            var h = t.horizontalAlignment;
            if (h == HorizontalAlignmentOptions.Left || h == HorizontalAlignmentOptions.Center)
                t.margin = new Vector4(size + Gap, t.margin.y, t.margin.z, t.margin.w);
            shownText = null;
        }

        /// <summary>Gỡ icon, trả lại lề chữ (vd giá đã thành SOLD).</summary>
        public void Remove()
        {
            if (icon != null) Destroy(icon.gameObject);
            label.margin = new Vector4(0f, label.margin.y, label.margin.z, label.margin.w);
            Destroy(this);
        }

        void LateUpdate()
        {
            if (label == null) return;
            float w = ((RectTransform)label.transform).rect.width;
            if (label.text == shownText && Mathf.Approximately(w, shownWidth)) return;
            shownText = label.text;
            shownWidth = w;
            Place();
        }

        /// <summary>Đặt icon ngay trước ký tự đầu (toạ độ local của chữ).</summary>
        public void Place()
        {
            bool any = !string.IsNullOrEmpty(label.text);
            icon.gameObject.SetActive(any);
            if (!any) return;
            label.ForceMeshUpdate();
            var b = label.textBounds;
            icon.localPosition = new Vector3(b.min.x - Gap, b.center.y, 0f);
        }
    }
}
