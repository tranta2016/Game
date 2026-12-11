using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>Dựng uGUI bằng code cho các màn không có prefab (DeckScreen, ConceptPopup). Tô theo theme bằng DungeonTheme.Skin.</summary>
    public static class UiKit
    {
        /// <summary>Có màn phủ nào đang mở: Map / Combat bỏ qua chuột trên thế giới.</summary>
        public static bool Blocking => PauseMenu.IsOpen || EquipmentScreen.IsOpen || DeckScreen.IsOpen || ConceptPopup.IsOpen
            || ConfirmDialog.IsOpen || RunSummary.IsOpen || InfoPages.IsOpen;

        /// <summary>Canvas phủ màn hình, cùng tỉ lệ 1920×1080 với các prefab UI.</summary>
        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>RectTransform con; anchor (0..1) vừa là điểm neo trên cha vừa là pivot.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Phủ kín cha, chừa lề (trái, dưới, phải, trên).</summary>
        public static RectTransform Fill(Transform parent, string name, Vector4 margin = default)
        {
            var rt = Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin.x, margin.y);
            rt.offsetMax = new Vector2(-margin.z, -margin.w);
            return rt;
        }

        public static Image Image(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static TextMeshProUGUI Text(RectTransform rt, string text, float size,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = Color.white;
            Combat.ShapeFactory.UseWhiteFace(t);   // material mặc định Face Color đen: không có dòng này chữ ra đen
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick)
        {
            var rt = Rect(parent, label + "Button", anchor, pos, size);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = Image(rt, Color.gray);   // Skin đổi thành nút đá
            b.onClick.AddListener(onClick);
            Text(Fill(rt, "Label"), label, 36, FontStyles.Bold);
            return b;
        }
    }
}
