using System.Collections.Generic;
using System.Linq;
using Combat;
using RunMap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Xem bộ bài kiểu Slay the Spire (chỉ xem): nút "Deck" cạnh nút Equipment; trong trận bấm chồng rút / bỏ để xem chồng đó.
    /// Lá gom theo nhân vật, trong nhóm xếp theo Energy rồi tên (nên chồng rút không lộ thứ tự). Map và Combat tạo bằng Spawn().
    /// </summary>
    public class DeckScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        static DeckScreen instance;

        static readonly Vector2 CardSize = new Vector2(200, 280);   // = lá CardUiView trong prefab MapPanel
        static readonly Vector2 Spacing = new Vector2(28, 24);
        const int SidePad = 40;

        GameObject page;
        TextMeshProUGUI title, empty;
        RectTransform viewport, content;
        ScrollRect scroll;
        CardUiView template;
        static readonly string[] TabNames = { "All", "Kael", "Brann", "Lyra", "Other" };
        TextMeshProUGUI[] tabLabels;
        List<CardData> shown = new List<CardData>();
        string heading;
        int tab;   // 0 = tất cả, 1..3 = Kael / Brann / Lyra, 4 = Neutral + lá xấu

        // trên Equipment (500), dưới ConceptPopup (900) và Pause (1000)
        public static void Spawn() => UiKit.Canvas("DeckScreen", 600).gameObject.AddComponent<DeckScreen>();

        /// <summary>Mở màn xem các lá cho sẵn (trong trận: chồng rút / bỏ).</summary>
        public static void Show(string heading, IEnumerable<CardData> cards)
        {
            if (instance != null) instance.Open(heading, cards);
        }

        void Awake()
        {
            instance = this;
            IsOpen = false;
            UiKit.Button(transform, "Deck", new Vector2(1, 1), new Vector2(-280, -20), new Vector2(240, 60),
                () => Show("Deck", RunState.Deck ?? new List<CardData>()));

            // Lớp phủ chặn click xuống dưới; ScrollRect đặt ở đây để lăn chuột ở khe giữa các lá vẫn cuộn
            page = UiKit.Image(UiKit.Fill(transform, "Page"), new Color(0, 0, 0, 0.85f)).gameObject;
            title = UiKit.Text(UiKit.Rect(page.transform, "Title", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1200, 80)),
                "", 56, FontStyles.Bold);
            empty = UiKit.Text(UiKit.Fill(page.transform, "Empty"), "No cards", 40);

            // Tab lọc theo hero ngay dưới tiêu đề
            tabLabels = new TextMeshProUGUI[TabNames.Length];
            for (int i = 0; i < TabNames.Length; i++)
            {
                int k = i;
                var b = UiKit.Button(page.transform, TabNames[i], new Vector2(0.5f, 1), new Vector2((i - 2) * 175, -128), new Vector2(160, 50),
                    () => { tab = k; Refill(); });
                tabLabels[i] = b.GetComponentInChildren<TextMeshProUGUI>();
                tabLabels[i].fontSize = 26;
            }

            viewport = UiKit.Fill(page.transform, "Viewport", new Vector4(120, 190, 120, 140));
            viewport.gameObject.AddComponent<RectMask2D>();
            content = UiKit.Rect(viewport, "Content", new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0, 1);   // ngang theo viewport, cao theo nội dung
            content.anchorMax = new Vector2(1, 1);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16;
            layout.padding = new RectOffset(SidePad, SidePad, 10, 30);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = page.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60;
            scroll.verticalScrollbar = BuildScrollbar();
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            UiKit.Button(page.transform, "Return", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(260, 70), Close);

            template = Instantiate(Resources.Load<GameObject>("UI/MapPanel").GetComponentInChildren<CardUiView>(true), page.transform);
            template.gameObject.SetActive(false);
            DestroyImmediate(template.button);   // chỉ xem: không nảy, không tiếng click
            if (template.priceText != null) template.priceText.gameObject.SetActive(false);

            DungeonTheme.Skin(transform);
            page.SetActive(false);
        }

        /// <summary>Thanh cuộn dọc sát mép phải khung lá (rãnh đá tối, tay nắm đồng), tự ẩn khi lá vừa một màn.</summary>
        Scrollbar BuildScrollbar()
        {
            var track = UiKit.Fill(page.transform, "Scrollbar", new Vector4(1800, 190, 90, 140));
            var bg = UiKit.Image(track, DungeonTheme.StoneDark);
            bg.sprite = ShapeFactory.Plate;
            bg.type = Image.Type.Sliced;
            var area = UiKit.Fill(track, "Sliding Area", new Vector4(4, 4, 4, 4));
            var handle = UiKit.Fill(area, "Handle");
            var hi = UiKit.Image(handle, DungeonTheme.Bronze);
            hi.sprite = ShapeFactory.Plate;
            hi.type = Image.Type.Sliced;
            var sb = track.gameObject.AddComponent<Scrollbar>();
            sb.handleRect = handle;
            sb.targetGraphic = hi;
            sb.direction = Scrollbar.Direction.BottomToTop;
            return sb;
        }

        void OnDestroy()
        {
            IsOpen = false;
            if (instance == this) instance = null;
        }

        void Open(string heading, IEnumerable<CardData> cards)
        {
            if (PauseMenu.IsOpen || ConceptPopup.IsOpen) return;
            this.heading = heading;
            shown = new List<CardData>(cards);
            tab = 0;
            // bật trước khi tạo lá: chữ TMP dưới cha đang tắt chưa khởi tạo, CardUiView.Show đặt outline sẽ NullReference
            page.SetActive(true);
            Refill();
        }

        /// <summary>Dựng lại lưới theo tab đang chọn.</summary>
        void Refill()
        {
            for (int i = 0; i < tabLabels.Length; i++) tabLabels[i].color = i == tab ? DungeonTheme.Torch : DungeonTheme.Parchment;
            var cards = shown.Where(c => tab == 0 || (tab < TabNames.Length - 1 ? GroupOf(c) == tab - 1 : GroupOf(c) >= HeroInfo.Count));
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                var old = content.GetChild(i).gameObject;
                old.SetActive(false);   // Destroy chờ tới cuối frame: tắt trước để layout bên dưới bỏ qua
                Destroy(old);
            }

            var groups = Groups(cards);
            int total = groups.Sum(g => g.cards.Count);
            title.text = $"{heading} ({total})";
            empty.gameObject.SetActive(total == 0);
            int columns = Mathf.Max(1, (int)((viewport.rect.width - 2 * SidePad + Spacing.x) / (CardSize.x + Spacing.x)));
            foreach (var (label, color, list) in groups)
            {
                var header = UiKit.Text(UiKit.Rect(content, "Header", Vector2.up, Vector2.zero, Vector2.zero),
                    $"{label}  <size=70%>({list.Count})</size>", 34, FontStyles.Bold, TextAlignmentOptions.Left);
                header.color = color;
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 48;

                var grid = UiKit.Rect(content, "Grid", Vector2.up, Vector2.zero, Vector2.zero).gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = CardSize;
                grid.spacing = Spacing;
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = columns;
                foreach (var c in list)
                {
                    var v = Instantiate(template, grid.transform);
                    v.gameObject.SetActive(true);
                    v.Show(c);
                }
            }

            IsOpen = true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            scroll.verticalNormalizedPosition = 1f;
        }

        void Close()
        {
            page.SetActive(false);
            IsOpen = false;
        }

        /// <summary>0..2 = hero chủ lá, 3 = Neutral, 4 = lá xấu (Brine, Curse).</summary>
        static int GroupOf(CardData c) => c.isDebuff || c.type == CardType.Curse ? HeroInfo.Count + 1
            : c.neutral ? HeroInfo.Count : (int)c.owner;

        /// <summary>Nhóm theo thứ tự Kael, Brann, Lyra, Neutral rồi lá xấu (Brine, Curse); trong nhóm xếp theo Energy rồi tên.</summary>
        internal static List<(string label, Color color, List<CardData> cards)> Groups(IEnumerable<CardData> cards)
        {
            return cards.OrderBy(c => c.cost).ThenBy(c => c.title)
                .GroupBy(GroupOf).OrderBy(g => g.Key)
                .Select(g => g.Key < HeroInfo.Count
                    ? ($"{HeroInfo.Name((Hero)g.Key)} · {HeroInfo.Role((Hero)g.Key)}", HeroInfo.Color((Hero)g.Key), g.ToList())
                    : g.Key == HeroInfo.Count
                        ? ("Neutral", DungeonTheme.Parchment, g.ToList())
                        : ("Status & Curses", new Color(0.75f, 0.45f, 1f), g.ToList()))
                .ToList();
        }
    }
}
