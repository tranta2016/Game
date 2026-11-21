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

        public void Show(EquipmentData e, EquipSlot slot)
        {
            if (slotText) slotText.text = e != null ? $"{e.tier} {EquipmentData.SlotName(e.slot)}" : EquipmentData.SlotName(slot);
            if (e == null)
            {
                if (border) border.color = new Color(0.3f, 0.3f, 0.35f);
                if (icon) icon.enabled = false;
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
            }
            nameText.text = e.name;
            nameText.color = e.TierColor;
            statsText.text = e.Stats();
        }
    }
}
