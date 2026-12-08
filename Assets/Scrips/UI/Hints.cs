using System.Collections.Generic;
using UnityEngine;

namespace GameUI
{
    /// <summary>
    /// Gợi ý hướng dẫn trong trận: lần lượt từng cái, mỗi cái chỉ hiện một lần trong đời máy (PlayerPrefs).
    /// CombatManager gọi Request ở đúng lúc (lượt đầu, lần đầu tăng Sanity...) và vẽ Current.
    /// </summary>
    public static class Hints
    {
        static readonly Queue<(string id, string text)> queue = new Queue<(string id, string text)>();

        /// <summary>Gợi ý đang hiện, null = không có.</summary>
        public static string Current { get; private set; }

        public static string Key(string id) => "hint_" + id;

        /// <summary>Bot demo chơi: không hiện gợi ý (chờ bấm) và giữ nguyên "chưa xem" cho người chơi thật.</summary>
        public static bool Suppressed;

        public static void Request(string id, string text)
        {
            if (Suppressed || PlayerPrefs.GetInt(Key(id), 0) == 1) return;
            foreach (var q in queue) if (q.id == id) return;
            if (Current == null) Show(id, text);
            else queue.Enqueue((id, text));
        }

        public static void Dismiss()
        {
            Current = null;
            if (queue.Count > 0)
            {
                var (id, text) = queue.Dequeue();
                Show(id, text);
            }
        }

        /// <summary>Gọi khi vào trận mới: bỏ gợi ý còn chờ (chưa hiện thì lần sau vẫn hiện).</summary>
        public static void ClearQueue()
        {
            queue.Clear();
            Current = null;
        }

        static void Show(string id, string text)
        {
            PlayerPrefs.SetInt(Key(id), 1);
            Current = text;
        }
    }
}
