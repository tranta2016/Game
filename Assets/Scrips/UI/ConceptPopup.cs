using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GameUI
{
    /// <summary>
    /// Bảng giải thích khái niệm lần đầu gặp (Sanity, INSANE, Scars, Epiphany): giữa màn hình, dừng game (timeScale = 0)
    /// tới khi bấm "Got it". Mỗi khái niệm chỉ hiện 1 lần trong đời máy (PlayerPrefs); nhiều cái cùng lúc thì lần lượt.
    /// </summary>
    public static class ConceptPopup
    {
        public const string Sanity = "sanity", Insane = "insane", Scars = "scars", Epiphany = "epiphany";

        static readonly Dictionary<string, (string title, string body)> Texts = new Dictionary<string, (string, string)>
        {
            [Sanity] = ("Sanity",
                "Each hero has a <b>Sanity</b> meter from 0 to 100. Damage that gets through Block raises the hit hero's Sanity, " +
                "and some enemies Scream to raise the whole party's.\n\n" +
                "At <b>100</b> the hero goes <b>INSANE</b>.\n\n" +
                "Calming cards lower it, every room you pass lowers it by 5%, and so does Therapy at a Rest Site."),
            [Insane] = ("INSANE",
                "The hero has broken down. Their cards turn into <b>Dread</b> and their Ultimate is locked. " +
                "INSANE carries over into later fights.\n\n" +
                "Play Dread to calm them. When their Sanity falls back to <b>0</b> they recover, " +
                "gain a <b>free Ultimate</b> and one of their cards has an <b>Epiphany</b>."),
            [Scars] = ("Scars",
                "Every breakdown leaves a <b>Scar</b> on that hero (up to 3).\n\n" +
                "Each Scar keeps their Sanity from recovering below 10% while you travel " +
                "(2 Scars: 20%, 3 Scars: 30%).\n\n" +
                "<b>Therapy</b> at a Rest Site removes 1 Scar from every hero."),
            [Epiphany] = ("Epiphany",
                "A card is awakening! Choose one of its new forms: it replaces that card for the rest of the run. " +
                "Each card can awaken only once.\n\n" +
                "Rare <b>Divine</b> forms are the strongest.\n\n" +
                "Epiphanies can happen when you play a card, when a hero recovers from INSANE, " +
                "at Rest Sites and at the Memory Smith."),
        };

        /// <summary>Tiêu đề và nội dung một khái niệm (How to Play dùng lại).</summary>
        public static (string title, string body) Text(string id) => Texts[id];

        /// <summary>Test và bot tự chơi bật lên để bảng không dừng game.</summary>
        public static bool Suppressed;
        /// <summary>Khái niệm đang hiện, null = không có.</summary>
        public static string Current { get; private set; }
        public static bool IsOpen => Current != null;

        static readonly Queue<string> queue = new Queue<string>();
        static GameObject root;
        static TMP_Text titleText, bodyText;
        static UnityEngine.UI.Image badge;

        public static string Key(string id) => "concept_" + id;

        public static void Request(string id)
        {
            if (Suppressed || PlayerPrefs.GetInt(Key(id), 0) == 1 || id == Current || queue.Contains(id)) return;
            if (Current == null) Show(id);
            else queue.Enqueue(id);
        }

        public static void Dismiss()
        {
            if (queue.Count > 0)
            {
                Show(queue.Dequeue());
                return;
            }
            Current = null;
            if (root != null) root.SetActive(false);
            if (Application.isPlaying) Time.timeScale = 1f;
        }

        /// <summary>Cho test: bỏ bảng đang hiện và hàng đợi.</summary>
        public static void ClearQueue()
        {
            queue.Clear();
            Current = null;
        }

        static void Show(string id)
        {
            Current = id;
            PlayerPrefs.SetInt(Key(id), 1);
            if (!Application.isPlaying) return;   // test EditMode chỉ kiểm tra hàng đợi
            if (root == null) Build();
            titleText.text = Texts[id].title;
            bodyText.text = Texts[id].body;
            var art = UiArt.Icon("concept_" + id);   // huy hiệu trên mép khung, không có ảnh thì ẩn
            badge.sprite = art;
            badge.enabled = art != null;
            root.SetActive(true);
            Time.timeScale = 0f;
        }

        static void Build()
        {
            var canvas = UiKit.Canvas("ConceptPopup", 900);   // trên mọi màn (Deck 600), dưới Pause (1000)
            Object.DontDestroyOnLoad(canvas.gameObject);
            root = canvas.gameObject;
            UiKit.Image(UiKit.Fill(canvas.transform, "Dim"), new Color(0, 0, 0, 0.8f));   // chặn click xuống trận / map
            var panel = UiKit.Rect(canvas.transform, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920, 560));
            UiKit.Image(panel, Color.gray);
            titleText = UiKit.Text(UiKit.Rect(panel, "Title", new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(840, 80)),
                "", 54, FontStyles.Bold);
            bodyText = UiKit.Text(UiKit.Fill(panel, "Body", new Vector4(60, 120, 60, 120)), "", 32, FontStyles.Normal,
                TextAlignmentOptions.TopLeft);
            bodyText.enableAutoSizing = true;
            bodyText.fontSizeMin = 20;
            bodyText.fontSizeMax = 32;
            UiKit.Button(panel, "Got it", new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(260, 70), Dismiss);
            DungeonTheme.Skin(canvas.transform);
            badge = UiArt.Picture(UiKit.Rect(panel, "ConceptIcon", new Vector2(0.5f, 1), new Vector2(0, 70), new Vector2(120, 120)), null);
        }
    }
}
