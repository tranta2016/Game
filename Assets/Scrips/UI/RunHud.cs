using System.Collections.Generic;
using Combat;
using GameArt;
using RunMap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// HUD màn hình (trên lớp vignette nên luôn sáng rõ). Map: thanh trên cùng (tầng, HP, Gold, Deck + Sanity 3 hero),
    /// bảng chú thích loại phòng, tên phòng khi rê chuột, nút Pause. Trận: chỉ nút Pause.
    /// </summary>
    public class RunHud : MonoBehaviour
    {
        public const int Order = 300;   // dưới MapPanel (400), Equipment (500), Deck (600)
        static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

        TextMeshProUGUI floorText, hpText, goldText, deckText, tooltipText;
        HeroChips chips;

        public string Tooltip { set { if (tooltipText != null) tooltipText.text = value; } }

        public static RunHud SpawnMap(IList<(string name, Sprite icon, Color color)> legend)
        {
            var hud = UiKit.Canvas("RunHud", Order).gameObject.AddComponent<RunHud>();
            hud.BuildBar();
            hud.BuildLegend(legend);
            var tip = UiKit.Rect(hud.transform, "Tooltip", new Vector2(0.5f, 0f), new Vector2(0, 28), new Vector2(900, 60));
            hud.tooltipText = UiKit.Text(tip, "", 34, FontStyles.Bold);
            hud.tooltipText.color = new Color(1f, 0.9f, 0.6f);
            hud.tooltipText.outlineWidth = 0.2f;
            hud.tooltipText.outlineColor = Color.black;
            PauseButton(hud.transform);
            DungeonTheme.Skin(hud.transform);
            hud.Refresh();
            return hud;
        }

        /// <summary>Trận đã có HP / Sanity riêng: chỉ thêm nút Pause cạnh nút Deck.</summary>
        public static RunHud SpawnCombat()
        {
            var hud = UiKit.Canvas("RunHud", Order).gameObject.AddComponent<RunHud>();
            PauseButton(hud.transform);
            DungeonTheme.Skin(hud.transform);
            return hud;
        }

        /// <summary>Nút vuông 60×60 ngay trái nút Deck (Deck: phải -280, rộng 240).</summary>
        static void PauseButton(Transform parent)
        {
            var b = UiKit.Button(parent, "II", new Vector2(1, 1), new Vector2(-540, -20), new Vector2(60, 60), PauseMenu.Toggle);
            b.name = "PauseButton";
            var icon = UiArt.Icon("pause");
            if (icon == null) return;
            b.GetComponentInChildren<TMP_Text>().text = "";
            UiArt.Picture(UiKit.Fill(b.transform, "Icon", new Vector4(12, 12, 12, 12)), icon);
        }

        void BuildBar()
        {
            var bar = UiKit.Rect(transform, "TopBar", new Vector2(0, 1), new Vector2(20, -14), new Vector2(1290, 96));
            var bg = UiKit.Image(bar, Color.white);
            var skin = Resources.Load<Sprite>("UI/Skin/ui_panel_inner");
            if (skin != null) { bg.sprite = skin; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 6f; }   // viền ~17 px: ruột khung đủ cao cho chân dung 56 px
            else { bg.sprite = ShapeFactory.Plate; bg.type = Image.Type.Sliced; bg.color = DungeonTheme.StoneDark; }

            float x = 30;
            floorText = Stat(bar, "floor", 190, ref x);
            hpText = Stat(bar, "hp", 210, ref x);
            goldText = Stat(bar, "gold", 150, ref x);
            goldText.color = Gold;
            deckText = Stat(bar, "deck", 120, ref x);
            chips = HeroChips.Build(bar, new Vector2(x + 6, 0), new Vector2(0, 0.5f));   // 3 chip × 155 = 465: hết ở ~1210, trong viền phải (~1273)
        }

        static TextMeshProUGUI Stat(RectTransform bar, string icon, float width, ref float x)
        {
            var rt = UiKit.Rect(bar, icon, new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(width, 60));
            var t = UiKit.Text(rt, "", 34, FontStyles.Bold, TextAlignmentOptions.Left);
            UiArt.AddIcon(t, icon, 46);
            x += width + 10;
            return t;
        }

        void BuildLegend(IList<(string name, Sprite icon, Color color)> legend)
        {
            float h = legend.Count * 60 + 30;
            var box = UiKit.Rect(transform, "Legend", new Vector2(1, 1), new Vector2(-20, -100), new Vector2(332, h));
            var bg = UiKit.Image(box, DungeonTheme.Stone);
            bg.sprite = ShapeFactory.Plate;
            bg.type = Image.Type.Sliced;
            for (int i = 0; i < legend.Count; i++)
            {
                var (name, icon, color) = legend[i];
                var dot = UiKit.Rect(box, "Icon", new Vector2(0, 1), new Vector2(70, -24 - i * 60), new Vector2(42, 42));
                if (icon != null) UiArt.Picture(dot, icon);
                else UiKit.Image(dot, color).sprite = ShapeFactory.Circle;
                var t = UiKit.Text(UiKit.Rect(box, name, new Vector2(0, 1), new Vector2(124, -24 - i * 60), new Vector2(200, 42)),
                    name, 26, FontStyles.Normal, TextAlignmentOptions.Left);
                t.color = DungeonTheme.Parchment;
            }
        }

        /// <summary>Có icon thì bỏ chữ mô tả cho gọn ("Gold 120" → icon + "120").</summary>
        static string Label(TMP_Text t, string word, string value) =>
            t.GetComponent<IconLabel>() != null ? value : $"{word} {value}";

        public void Refresh()
        {
            if (floorText == null || !RunState.Active) return;
            int floor = (RunState.Current?.floor ?? -1) + 1;
            floorText.text = Label(floorText, "Floor", $"{floor}/{RunState.Map.floors.Count}");
            hpText.text = Label(hpText, "HP", RunState.PartyHp > 0 ? $"{RunState.PartyHp}/{RunState.PartyMaxHp}" : "Full");
            goldText.text = Label(goldText, "Gold", RunState.Gold.ToString());
            deckText.text = Label(deckText, "Deck", (RunState.Deck?.Count ?? 0).ToString());
            chips.Refresh();
        }
    }

    /// <summary>3 chân dung hero + thanh Sanity (tím, INSANE hồng) + chấm sẹo đỏ. Dùng ở thanh trên Map và Rest / Chapel.</summary>
    public class HeroChips : MonoBehaviour
    {
        static readonly Color SanityColor = new Color(0.62f, 0.3f, 0.9f);
        static readonly Color InsaneColor = new Color(1f, 0.5f, 1f);
        readonly List<(RectTransform fill, TextMeshProUGUI state)> rows = new List<(RectTransform, TextMeshProUGUI)>();
        const float BarW = 84f, ChipStep = 155f;

        public static HeroChips Build(RectTransform parent, Vector2 pos, Vector2 anchor)
        {
            var root = UiKit.Rect(parent, "HeroChips", anchor, pos, new Vector2(HeroInfo.Count * ChipStep, 64));
            var chips = root.gameObject.AddComponent<HeroChips>();
            for (int i = 0; i < HeroInfo.Count; i++)
            {
                var h = (Hero)i;
                var chip = UiKit.Rect(root, HeroInfo.Name(h), new Vector2(0, 0.5f), new Vector2(i * ChipStep, 0), new Vector2(150, 64));
                var face = UiKit.Rect(chip, "Portrait", new Vector2(0, 0.5f), Vector2.zero, new Vector2(56, 56));
                var ring = UiKit.Image(face, HeroInfo.Color(h));
                ring.sprite = ShapeFactory.Plate;
                ring.type = Image.Type.Sliced;
                ring.name = "PortraitBorder";
                var p = ArtLibrary.Portrait(h);
                if (p != null) UiArt.Picture(UiKit.Fill(face, "Portrait", new Vector4(3, 3, 3, 3)), p);

                var name = UiKit.Text(UiKit.Rect(chip, "Name", new Vector2(0, 0.5f), new Vector2(64, 12), new Vector2(BarW, 26)),
                    HeroInfo.Name(h), 20, FontStyles.Bold, TextAlignmentOptions.Left);
                name.color = Color.Lerp(HeroInfo.Color(h), Color.white, 0.25f);
                var back = UiKit.Rect(chip, "SanityBack", new Vector2(0, 0.5f), new Vector2(64, -14), new Vector2(BarW, 18));
                UiKit.Image(back, new Color(0.2f, 0.2f, 0.24f)).sprite = ShapeFactory.Square;   // có sprite: Skin không biến thành panel
                var fill = UiKit.Rect(back, "Fill", new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 18));
                UiKit.Image(fill, SanityColor).name = "Fill";   // tên "Fill": Skin không tô lại
                var state = UiKit.Text(UiKit.Fill(back, "State"), "", 14, FontStyles.Bold);
                chips.rows.Add((fill, state));
            }
            return chips;
        }

        public void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                float s = RunState.Sanity != null ? RunState.Sanity[i] : 0f;
                bool insane = RunState.Insane != null && RunState.Insane[i];
                var (fill, state) = rows[i];
                fill.sizeDelta = new Vector2(BarW * Mathf.Clamp01(s), fill.sizeDelta.y);
                fill.GetComponent<Image>().color = insane ? InsaneColor : SanityColor;
                int scars = RunState.ScarCount(i);
                // INSANE: thanh đầy màu hồng nên chữ tím đậm
                state.text = insane ? "<color=#3A0A40>INSANE</color>"
                    : scars > 0 ? $"<color=#FF8A8A>{new string('●', scars)}</color>" : $"{s * 100f:0}%";
            }
        }
    }
}
