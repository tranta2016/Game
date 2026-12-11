using System.Collections.Generic;
using Combat;
using GameArt;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>Lá bài dạng uGUI cho Shop và Rương (trong trận vẫn dùng CardObject). Rê chuột: tooltip keyword.</summary>
    public class CardUiView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image frame;
        public Image art;
        public TMP_Text titleText;
        public TMP_Text typeText;
        public TMP_Text descText;
        public TMP_Text costText;
        public TMP_Text priceText;   // để trống nếu không cần
        public Button button;

        CardData card;

        bool framed;

        /// <summary>Dùng ảnh khung card_frame + orb như lá trong trận (CardObject.Framed*, x100 px). False nếu thiếu ảnh.</summary>
        bool UseFrameArt()
        {
            var s = CombatArt.Get("card_frame");
            if (s == null) return false;
            frame.sprite = s;
            frame.type = Image.Type.Simple;
            frame.transform.SetSiblingIndex(art.transform.GetSiblingIndex());   // khung có ô trống: vẽ đè lên tranh, dưới chữ
            Place(art, CardObject.FramedArt);
            Place(titleText, CardObject.FramedTitle);
            Place(typeText, CardObject.FramedType);
            Place(descText, CardObject.FramedDesc);
            titleText.enableAutoSizing = true;
            titleText.fontSizeMax = titleText.fontSize;
            titleText.fontSizeMin = 13f;
            titleText.characterWidthAdjustment = 30f;   // tên dài: ép bề ngang chữ trước, rồi mới thu cỡ chữ
            titleText.outlineWidth = 0.2f;
            titleText.outlineColor = Color.black;
            var orb = transform.Find("CostOrb");
            var orbArt = CombatArt.Get("card_cost_orb");
            if (orb != null && orbArt != null && orb.TryGetComponent(out Image orbImg))
            {
                orbImg.sprite = orbArt;
                orbImg.color = Color.white;
                orbImg.preserveAspect = true;
            }
            return true;
        }

        static void Place(Graphic g, (Vector2 pos, Vector2 size) box)
        {
            g.rectTransform.anchoredPosition = box.pos * 100f;
            g.rectTransform.sizeDelta = box.size * 100f;
        }

        public void Show(CardData c)
        {
            card = c;
            if (!framed) framed = UseFrameArt();
            frame.color = c.FrameColor;
            // Lá đã Epiphany: viền vàng sáng
            var rim = frame.GetComponent<Outline>();
            if (rim == null) rim = frame.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(1f, 0.84f, 0.3f);
            rim.effectDistance = new Vector2(5f, -5f);
            rim.enabled = c.upgraded;
            var sprite = ArtLibrary.Card(c);
            art.sprite = sprite;
            art.color = sprite != null ? Color.white : c.ArtColor;
            titleText.text = c.title;
            titleText.characterSpacing = c.title.Length > 9 ? 1f : 6f;   // tên dài giãn ít để còn đọc được
            ShowRarity(c);
            typeText.text = $"{c.type} · {c.OwnerName}";
            typeText.color = Color.Lerp(c.OwnerColor, Color.white, 0.5f);
            descText.text = c.Describe(0, 0);
            costText.text = c.cost.ToString();
        }

        Image gem;

        /// <summary>Viên đá độ hiếm giữa mép dưới lá (cùng ảnh với lá trong trận); lá khởi đầu không có.</summary>
        void ShowRarity(CardData c)
        {
            var s = CardObject.RarityArt(c.rarity);
            if (s == null) { if (gem != null) gem.enabled = false; return; }
            if (gem == null)
                gem = UiArt.Picture(UiKit.Rect(transform, "RarityIcon", new Vector2(0.5f, 0.5f), new Vector2(0, -131), new Vector2(32, 32)), s);
            gem.sprite = s;
            gem.enabled = true;
        }

        public void OnPointerEnter(PointerEventData e) => UiTooltip.Show(card != null ? Glossary.For(card) : null, (RectTransform)transform);
        public void OnPointerExit(PointerEventData e) => UiTooltip.Hide();
        void OnDisable() => UiTooltip.Hide();
    }

    /// <summary>Khung giải thích keyword cạnh lá uGUI. Tạo một lần dưới Canvas gốc (Screen Space Overlay).</summary>
    static class UiTooltip
    {
        static RectTransform box;
        static TextMeshProUGUI text;

        public static void Show(List<string> lines, RectTransform near)
        {
            if (lines == null || lines.Count == 0) { Hide(); return; }
            var canvas = near.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null) return;
            if (box == null || box.parent != canvas.transform) Build(canvas.transform);

            text.text = string.Join("\n", lines);
            box.gameObject.SetActive(true);
            box.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate(box);

            // Bên phải lá; tràn mép phải thì sang trái. Overlay: toạ độ world = pixel màn hình
            var c = new Vector3[4];
            near.GetWorldCorners(c);   // 1 = trên-trái, 2 = trên-phải
            const float gap = 12f;
            bool right = c[2].x + gap + box.rect.width * canvas.scaleFactor < Screen.width;
            box.pivot = right ? new Vector2(0, 1) : new Vector2(1, 1);
            box.position = right ? c[2] + new Vector3(gap, 0) : c[1] - new Vector3(gap, 0);
        }

        public static void Hide()
        {
            if (box != null) box.gameObject.SetActive(false);
        }

        static void Build(Transform canvas)
        {
            if (box != null) Object.Destroy(box.gameObject);
            var go = new GameObject("CardTooltip", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            box = (RectTransform)go.transform;
            box.SetParent(canvas, false);
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.07f, 0.07f, 0.95f);
            var skin = CombatArt.Get("tooltip_box");
            if (skin != null) { bg.sprite = skin; bg.type = Image.Type.Sliced; bg.color = Color.white; }
            bg.raycastTarget = false;   // không che lá → không nháy hover
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 20, 20);   // chữ không đè viền đồng của khung
            layout.childControlWidth = layout.childControlHeight = true;
            var fit = go.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var t = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            t.transform.SetParent(box, false);
            text = t.GetComponent<TextMeshProUGUI>();
            text.fontSize = 22;
            text.color = Color.white;
            ShapeFactory.UseWhiteFace(text);   // material mặc định Face Color đen: chữ chìm vào nền tối của khung
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            t.GetComponent<LayoutElement>().preferredWidth = 340;
        }
    }
}
