using Combat;
using GameArt;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>Hiển thị một món trang bị (hoặc ô trống). Dùng chung cho Equipment, Shop, Rương, chọn người mặc.</summary>
    public class GearSlotView : MonoBehaviour
    {
        public Image border;
        public Image icon;
        public TMP_Text nameText;
        public TMP_Text slotText;
        public TMP_Text statsText;
        public TMP_Text priceText;   // để trống nếu không cần
        public Button button;        // để trống nếu không bấm được
        public bool fixedLayout;     // true: giữ vị trí như trong prefab (màn Equipment có ô icon riêng), chỉ tự co chữ

        // Viền khung: Inner nhỏ hơn ô 5px mỗi bên, thanh đồng của skin ~17px (DungeonTheme.GearFrameScale) + lề
        public const float PadX = 32f, PadY = 26f;
        bool laidOut;   // không serialize: bản Instantiate từ template cũng tự xếp lại

        public void Show(EquipmentData e, EquipSlot slot)
        {
            Layout();
            if (slotText) slotText.text = e != null ? $"{e.tier} {EquipmentData.SlotName(e.slot)}" : EquipmentData.SlotName(slot);
            if (e == null)
            {
                if (border) border.color = new Color(0.3f, 0.3f, 0.35f);
                if (icon)
                {
                    // ô trống: hình mờ của loại ô, để các hàng vẫn thẳng cột icon
                    icon.sprite = ArtLibrary.EquipmentSlot(slot);
                    icon.enabled = icon.sprite != null;
                    icon.color = new Color(1f, 1f, 1f, 0.3f);
                }
                nameText.text = "<color=#666666>Empty</color>";
                statsText.text = "";
                return;
            }
            if (border) border.color = e.TierColor;
            var sprite = ArtLibrary.Equipment(e);
            if (icon)
            {
                icon.enabled = sprite != null;
                icon.sprite = sprite;
                icon.color = Color.white;
            }
            nameText.text = e.name;
            nameText.color = e.TierColor;
            statsText.text = e.Stats();
        }

        /// <summary>
        /// Xếp icon + 3 dòng chữ vào trong viền khung theo kích thước ô, để ô ở Equipment, Shop và chọn người mặc
        /// thẳng hàng như nhau: icon vuông bên trái, cột chữ Slot / Name / Stats canh trái bên phải, chữ tự co cho vừa.
        /// </summary>
        void Layout()
        {
            if (laidOut) return;
            laidOut = true;
            if (fixedLayout)
            {
                foreach (var t in new[] { slotText, nameText, statsText }) if (t) FitText(t);
                return;
            }
            Vector2 size = ((RectTransform)transform).sizeDelta;
            float h = size.y - 2 * PadY, left = -size.x / 2 + PadX, right = size.x / 2 - PadX;
            if (icon) Place(icon, new Vector2(left + h / 2, 0), Vector2.one * (h - 12f));
            float x0 = left + h + 14f, w = right - x0, cx = x0 + w / 2, top = h / 2;
            float slotH = h * 0.26f, nameH = h * 0.34f, statsH = h - slotH - nameH;
            if (slotText) Place(slotText, new Vector2(cx, top - slotH / 2), new Vector2(w, slotH), TextAlignmentOptions.Left);
            Place(nameText, new Vector2(cx, top - slotH - nameH / 2), new Vector2(w, nameH), TextAlignmentOptions.Left);
            Place(statsText, new Vector2(cx, top - slotH - nameH - statsH / 2), new Vector2(w, statsH), TextAlignmentOptions.TopLeft);
        }

        static void Place(Graphic g, Vector2 pos, Vector2 size, TextAlignmentOptions? align = null)
        {
            var rt = g.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            if (g is TMP_Text t)
            {
                t.alignment = align ?? t.alignment;
                FitText(t);
            }
        }

        /// <summary>Bật tự co chữ, giữ cỡ gốc của prefab làm cỡ tối đa.</summary>
        public static void FitText(TMP_Text t)
        {
            if (t.enableAutoSizing) return;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Min(10f, t.fontSize);
            t.enableAutoSizing = true;
        }
    }
}
