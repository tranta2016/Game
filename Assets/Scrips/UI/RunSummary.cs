using System;
using System.Collections.Generic;
using RunMap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Màn tổng kết khi run kết thúc (thua, hoặc hạ Boss): băng rôn, số liệu cả run, nút New Run / Main Menu.
    /// Băng rôn: Resources/UI/Banners/defeat | run_complete; nền: Resources/UI/Rooms/summary_defeat | summary_victory.
    /// </summary>
    public class RunSummary : MonoBehaviour
    {
        static RunSummary current;
        public static bool IsOpen => current != null;

        /// <summary>Số liệu chụp lại trước khi RunState.Clear() xoá run.</summary>
        public struct Result
        {
            public bool won;
            public int floorReached, floors, deckSize;
            public RunState.RunStats stats;

            public static Result Capture(bool won) => new Result
            {
                won = won,
                floorReached = (RunState.Current?.floor ?? -1) + 1,
                floors = RunState.Map?.floors.Count ?? 0,
                deckSize = RunState.Deck?.Count ?? 0,
                stats = RunState.Stats ?? new RunState.RunStats(),
            };
        }

        public static void Show(Result r, Action newRun, Action mainMenu)
        {
            if (current != null) Destroy(current.gameObject);
            var canvas = UiKit.Canvas("RunSummary", 800);
            current = canvas.gameObject.AddComponent<RunSummary>();
            current.Build(r, newRun, mainMenu);
        }

        /// <summary>Các dòng số liệu (icon, nhãn, giá trị) theo thứ tự hiện.</summary>
        public static List<(string icon, string label, string value)> Lines(Result r)
        {
            var s = r.stats;
            return new List<(string, string, string)>
            {
                ("floor", "Floor reached", r.floors > 0 ? $"{r.floorReached} / {r.floors}" : r.floorReached.ToString()),
                ("battle", "Battles won", s.battlesWon.ToString()),
                ("elite", "Elites defeated", s.elitesWon.ToString()),
                ("skull", "Enemies slain", s.enemiesSlain.ToString()),
                ("gold", "Gold earned", s.goldEarned.ToString()),
                ("deck", "Cards added", s.cardsAdded.ToString()),
                ("card", "Final deck", r.deckSize.ToString()),
                ("time", "Time played", Clock(s.seconds)),
            };
        }

        public static string Clock(float seconds)
        {
            var t = TimeSpan.FromSeconds(Mathf.Max(0f, seconds));
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
        }

        void Build(Result r, Action newRun, Action mainMenu)
        {
            var page = UiKit.Image(UiKit.Fill(transform, "Page"), Color.black);

            // Băng rôn giữ đúng tỉ lệ ảnh (rộng tối đa 900, cao tối đa 340); chữ nằm trong ô giữa khung và tự co cho vừa
            var banner = UiArt.Banner(r.won ? "run_complete" : "defeat");
            var size = new Vector2(1000, 250);
            if (banner != null)
            {
                float aspect = banner.rect.width / banner.rect.height;
                size = new Vector2(900, 900 / aspect);
                if (size.y > 340) size = new Vector2(340 * aspect, 340);
            }
            var head = UiKit.Rect(page.transform, "Banner", new Vector2(0.5f, 1), new Vector2(0, -30), size);
            if (banner != null) UiArt.Picture(head, banner).name = "BannerArt";
            var titleBox = banner != null ? new Vector2(size.x * 0.58f, size.y * 0.26f) : size;
            var title = UiKit.Text(UiKit.Rect(head, "Heading", new Vector2(0.5f, 0.5f), Vector2.zero, titleBox),
                r.won ? "RUN COMPLETE" : "DEFEAT", 96, FontStyles.Bold);
            title.enableAutoSizing = true;
            title.fontSizeMin = 36;
            title.fontSizeMax = 96;
            title.color = r.won ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.4f, 0.35f);
            title.outlineWidth = 0.15f;
            title.outlineColor = Color.black;

            float top = 30 + size.y + 10;   // đỉnh dòng phụ đề, tính từ mép trên màn
            var sub = UiKit.Text(UiKit.Rect(page.transform, "Subtitle", new Vector2(0.5f, 1), new Vector2(0, -top), new Vector2(1400, 60)),
                r.won ? "The Underdocks fall silent. Your party made it out." : "The dark took your party this time.", 34);
            sub.fontStyle = FontStyles.Italic;

            var lines = Lines(r);
            float firstRow = top + 60 + 60;   // tâm hàng số liệu đầu, tính từ mép trên
            for (int i = 0; i < lines.Count; i++)
            {
                var (icon, label, value) = lines[i];
                int col = i % 2, row = i / 2;
                var cell = UiKit.Rect(page.transform, label, new Vector2(0.5f, 0.5f),
                    new Vector2(col == 0 ? -330 : 330, 540 - firstRow - row * 95), new Vector2(600, 80));
                var l = UiKit.Text(UiKit.Rect(cell, "Label", new Vector2(0, 0.5f), Vector2.zero, new Vector2(400, 70)), label, 34,
                    FontStyles.Normal, TextAlignmentOptions.Left);
                UiArt.AddIcon(l, icon, 50);
                var v = UiKit.Text(UiKit.Rect(cell, "Value", new Vector2(1, 0.5f), Vector2.zero, new Vector2(200, 70)), value, 40,
                    FontStyles.Bold, TextAlignmentOptions.Right);
                v.color = DungeonTheme.Torch;
            }

            UiKit.Button(page.transform, "New Run", new Vector2(0.5f, 0), new Vector2(-240, 70), new Vector2(420, 80), () => Leave(newRun));
            UiKit.Button(page.transform, "Main Menu", new Vector2(0.5f, 0), new Vector2(240, 70), new Vector2(420, 80), () => Leave(mainMenu));
            DungeonTheme.Skin(transform);
            Backdrop.On(page).Show(r.won ? "summary_victory" : "summary_defeat");
        }

        void Leave(Action next)
        {
            if (current == this) current = null;
            Destroy(gameObject);
            next?.Invoke();
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }
    }
}
