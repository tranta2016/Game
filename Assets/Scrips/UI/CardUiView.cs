using Combat;
using GameArt;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>Lá bài dạng uGUI cho Shop và Rương (trong trận vẫn dùng CardObject).</summary>
    public class CardUiView : MonoBehaviour
    {
        public Image frame;
        public Image art;
        public TMP_Text titleText;
        public TMP_Text typeText;
        public TMP_Text descText;
        public TMP_Text costText;
        public TMP_Text priceText;   // để trống nếu không cần
        public Button button;

        public void Show(CardData c)
        {
            frame.color = c.FrameColor;
            var sprite = ArtLibrary.Card(c);
            art.sprite = sprite;
            art.color = sprite != null ? Color.white : c.ArtColor;
            titleText.text = c.title;
            typeText.text = $"{c.type} · {HeroInfo.Name(c.owner)}";
            typeText.color = Color.Lerp(HeroInfo.Color(c.owner), Color.white, 0.5f);
            descText.text = c.Describe(0, 0);
            costText.text = c.cost.ToString();
        }
    }
}
