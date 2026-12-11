using System.Collections.Generic;
using Combat;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Màn đọc nhiều trang mở từ Main Menu: How to Play và Credits. Mỗi trang có tiêu đề, nội dung và ảnh minh hoạ tuỳ chọn
    /// (Resources/UI/Tutorial/&lt;image&gt;, không có thì chữ chiếm cả khung). Back / Next, Esc hoặc Close để đóng.
    /// </summary>
    public class InfoPages : MonoBehaviour
    {
        public struct Page
        {
            public string title, body, image;
            public Page(string title, string body, string image = null) { this.title = title; this.body = body; this.image = image; }
        }

        static InfoPages current;
        public static bool IsOpen => current != null;

        IList<Page> pages;
        int index;
        TextMeshProUGUI pageTitle, body, counter;
        Image picture;
        RectTransform bodyRect;
        Button back, next;

        public static void ShowHowToPlay() => Show("How to Play", HowToPlay(), "how_to_play");
        public static void ShowCredits() => Show("Credits", Credits, "credits");

        public static void Show(string heading, IList<Page> pages, string room = null)
        {
            if (current != null) Destroy(current.gameObject);
            var canvas = UiKit.Canvas("InfoPages", 850);
            current = canvas.gameObject.AddComponent<InfoPages>();
            current.Build(heading, pages, room);
        }

        void Build(string heading, IList<Page> list, string room)
        {
            pages = list;
            var page = UiKit.Image(UiKit.Fill(transform, "Page"), Color.black);
            UiKit.Text(UiKit.Rect(page.transform, "Title", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1600, 100)), heading, 70);

            pageTitle = UiKit.Text(UiKit.Rect(page.transform, "PageHeading", new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(1500, 70)),
                "", 46, FontStyles.Bold);
            pageTitle.color = DungeonTheme.Torch;
            var pic = UiKit.Rect(page.transform, "TutorialArt",   // tên có "Art": Skin giữ nguyên ảnh
                new Vector2(0.5f, 0.5f), new Vector2(-400, 10), new Vector2(720, 405));
            picture = UiArt.Picture(pic, null);
            bodyRect = UiKit.Rect(page.transform, "Body", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            body = UiKit.Text(bodyRect, "", 32, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 22;
            body.fontSizeMax = 32;

            back = UiKit.Button(page.transform, "Back", new Vector2(0.5f, 0), new Vector2(-330, 45), new Vector2(260, 70), () => Go(-1));
            next = UiKit.Button(page.transform, "Next", new Vector2(0.5f, 0), new Vector2(330, 45), new Vector2(260, 70), () => Go(1));
            counter = UiKit.Text(UiKit.Rect(page.transform, "Counter", new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(300, 60)), "", 32);
            UiKit.Button(page.transform, "Close", new Vector2(1, 0), new Vector2(-50, 45), new Vector2(260, 70), Close);

            DungeonTheme.Skin(transform);
            Backdrop.On(page).Show(room);
            Go(0);
        }

        void Go(int step)
        {
            index = Mathf.Clamp(index + step, 0, pages.Count - 1);
            var p = pages[index];
            pageTitle.text = p.title;
            body.text = p.body;
            var img = string.IsNullOrEmpty(p.image) ? null : UiArt.Tutorial(p.image);
            picture.sprite = img;
            picture.enabled = img != null;
            // có ảnh: chữ cột phải; không: chữ giữa khung
            bodyRect.anchoredPosition = img != null ? new Vector2(400, 10) : new Vector2(0, 10);
            bodyRect.sizeDelta = img != null ? new Vector2(760, 560) : new Vector2(1300, 600);
            counter.text = $"{index + 1} / {pages.Count}";
            back.gameObject.SetActive(index > 0);
            next.gameObject.SetActive(index < pages.Count - 1);
            counter.gameObject.SetActive(pages.Count > 1);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || ConfirmDialog.IsOpen) return;
            if (kb.escapeKey.wasPressedThisFrame) Close();
            else if (kb.rightArrowKey.wasPressedThisFrame) Go(1);
            else if (kb.leftArrowKey.wasPressedThisFrame) Go(-1);
        }

        void Close()
        {
            if (current == this) current = null;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        // ───────────────────────── Nội dung ─────────────────────────
        // Câu chữ lấy từ gợi ý trong trận, ConceptPopup và Glossary để luật chỉ ghi một nơi.

        static string K(string keyword) => $"<b>{keyword}</b>: {Glossary.Keyword[keyword]}";

        static string Concept(string id) => ConceptPopup.Text(id).body;

        public static List<Page> HowToPlay() => new List<Page>
        {
            new Page("Your goal",
                "Lead <b>Kael</b> (Swordsman), <b>Brann</b> (Guardian) and <b>Lyra</b> (Mage) down every floor of the Underdocks " +
                "and defeat the boss waiting at the bottom.\n\n" +
                "The three heroes share <b>one HP bar</b>. If it reaches 0 the run is over and you start again from the dungeon door.",
                "tut_goal"),
            new Page("The map",
                "Pick your path one room at a time; only rooms linked to where you stand can be chosen.\n\n" +
                "<b>Combat</b> and <b>Elite</b> rooms are fights (Elites hit harder and leave a chest). <b>Rest Sites</b> heal or calm the team, " +
                "<b>Shops</b> sell cards and gear, <b>Treasure</b> holds a chest and <b>?</b> rooms hide an event, a shop, a chest or a fight.",
                "tut_map"),
            new Page("Playing cards",
                "Drag a card upward to play it. Attacks must be dropped on an enemy.\n\n" +
                "The number in the corner is its <b>Energy</b> cost - you get 3 Energy each turn. Cards with a green glow can be played now.\n\n" +
                "Press <b>END</b> when you're done. Cards left in hand are discarded, and Block resets at the start of your next turn.",
                "tut_cards"),
            new Page("Reading enemies",
                "The icon above each enemy shows what it will do on its turn. Plan your Block around it. Hover an icon to read it.\n\n" +
                K("Block") + "\n" + K("Vulnerable") + "\n" + K("Weak") + "\n" + K("Bleed"),
                "tut_intent"),
            new Page("Sanity", Concept(ConceptPopup.Sanity), "tut_sanity"),
            new Page("INSANE and Scars", Concept(ConceptPopup.Insane) + "\n\n" + Concept(ConceptPopup.Scars), "tut_insane"),
            new Page("Ultimates and Combo",
                "The Ultimate bar fills every turn, with every card and every kill. Click a glowing hero portrait at the bottom-left " +
                "to unleash their Ultimate. An INSANE hero's Ultimate is locked.\n\n" + K("Combo") + "\n" + K("Strength"),
                "tut_ultimate"),
            new Page("Epiphany", Concept(ConceptPopup.Epiphany), "tut_epiphany"),
            new Page("Equipment",
                "Gear comes from chests, Elite loot and Shops. Each hero has a <b>Weapon</b>, <b>Chest Armor</b> and <b>Leg Armor</b> slot.\n\n" +
                "Weapons add damage to that hero's cards, armor adds Block, HP and Sanity resist. Some items belong to one hero only.\n\n" +
                "Items of the same <b>set</b> count across the whole party: wear 2 or 3 pieces to unlock bonuses. Check them in the Equipment screen.",
                "tut_equipment"),
        };

        // Sửa tên / nguồn ở đây trước khi nộp bài
        public static readonly Page[] Credits =
        {
            new Page("Deepward",
                "A dark-fantasy deckbuilding roguelike.\nFinal-term project - Game Design & Development.\n\n" +
                "<b>Design & Programming</b>\nYour Name\n\n" +
                "<b>Art</b>\nCharacters, monsters, backgrounds and UI generated with Google Gemini, cleaned up and assembled by the author\n\n" +
                "<b>Music & Sound</b>\nAdd the source of each track and sound effect here\n\n" +
                "<b>Made with</b>\nUnity 6 · TextMesh Pro · DOTween (Demigiant)\n\n" +
                "Thank you for playing!"),
        };
    }
}
