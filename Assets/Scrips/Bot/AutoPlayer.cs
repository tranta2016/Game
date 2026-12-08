using System;
using System.Collections;
using System.IO;
using Combat;
using GameUI;
using RunMap;
using TMPro;
using UnityEngine;

namespace GameBot
{
    /// <summary>
    /// Bot chơi demo trong bản build: chạy Game.exe -autoplay.
    /// Đi đúng luồng người chơi (Menu → New Run → bản đồ → trận / phòng), nghỉ giữa các nước để người xem theo kịp,
    /// hết run thì chơi run mới. Quyết định lấy từ BotBrain (cùng bộ não với AutoPlayBot đo cân bằng).
    /// Không đụng save, gợi ý hướng dẫn và bảng giải thích "chưa xem" của người chơi thật.
    /// </summary>
    public class AutoPlayer : MonoBehaviour
    {
        /// <summary>Giây nghỉ giữa hai nước, tính theo thời gian game (test đặt nhỏ cho nhanh).</summary>
        internal static float Pause = 0.8f;
        /// <summary>Tốc độ cả game khi bot chơi: hoạt cảnh, lượt quái và khoảng nghỉ đều nhanh theo.</summary>
        internal static float Speed = 2f;
        const float StuckSeconds = 60f;   // giây thật chờ một bước trước khi bỏ qua

        public static bool Active { get; private set; }
        static AutoPlayer instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Active = false;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autoplay") >= 0) Begin();
        }

        internal static AutoPlayer Begin()
        {
            Active = true;
            RunState.SavePath = Path.Combine(Application.temporaryCachePath, "autoplay_run.json");   // không ghi đè run thật
            ConceptPopup.Suppressed = true;   // bảng giải thích dừng game chờ bấm
            Hints.Suppressed = true;          // gợi ý hướng dẫn chờ bấm
            CombatManager.AutoEpiphany = BotBrain.PickEpiphany;   // chọn biến thể bừng tỉnh thay chuột
            var go = new GameObject("AutoPlayer");
            DontDestroyOnLoad(go);
            return instance = go.AddComponent<AutoPlayer>();
        }

        internal static void Stop()
        {
            Active = false;
            ConceptPopup.Suppressed = false;
            Hints.Suppressed = false;
            CombatManager.AutoEpiphany = null;
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        // Game tự đặt timeScale = 1 ở Menu / sau Pause: giữ lại tốc độ bot. 0 = đang Pause / bảng giải thích, để nguyên.
        void Update()
        {
            if (Time.timeScale > 0f) Time.timeScale = Speed;
        }

        void Start()
        {
            var canvas = UiKit.Canvas("AutoPlayLabel", 950);   // trên Deck (600), dưới Pause (1000)
            canvas.transform.SetParent(transform, false);
            var label = UiKit.Text(UiKit.Rect(canvas.transform, "Label", new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(600, 40)),
                "AUTOPLAY · the bot is playing", 24, FontStyles.Bold);
            label.color = new Color(1f, 0.85f, 0.4f, 0.8f);
            StartCoroutine(Loop());
        }

        IEnumerator Loop()
        {
            while (true)
            {
                yield return new WaitForSeconds(Pause);   // Pause Menu (timeScale = 0) thì bot cũng dừng
                var cm = FindAnyObjectByType<CombatManager>();
                if (cm != null) { yield return Fight(cm); continue; }
                var map = FindAnyObjectByType<MapManager>();
                if (map != null) { yield return MapStep(map); continue; }
                var menu = FindAnyObjectByType<MainMenu>();
                if (menu != null)
                {
                    yield return new WaitForSeconds(Pause * 2f);
                    if (menu != null) menu.NewRun();
                }
            }
        }

        // ───────────────────────── Bản đồ ─────────────────────────

        IEnumerator MapStep(MapManager map)
        {
            var p = map.Panel;
            if (p == null) yield break;
            if (p.IsOpen) { yield return Room(p, NodeType.Treasure); yield break; }   // rương Elite mở sẵn khi về bản đồ
            if (map.Opening || !RunState.Active || RunState.Map == null) yield break;
            var options = RunState.Current == null ? RunState.Map.floors[0] : RunState.Current.next;
            if (options.Count == 0) yield break;

            var room = map.Choose(BotBrain.ChooseNode(options));
            if (room == NodeType.Combat || room == NodeType.Elite || room == NodeType.Boss) yield break;   // scene trận đang load
            for (float t = 0f; p != null && !p.IsOpen && t < StuckSeconds; t += Time.unscaledDeltaTime) yield return null;   // Ancient: chờ mở cửa
            if (p != null && p.IsOpen) yield return Room(p, room);
        }

        static IEnumerator Room(MapPanel p, NodeType room)
        {
            switch (room)
            {
                case NodeType.Shop: yield return BotBrain.Shop(p, Pause, null); break;
                case NodeType.Rest: yield return BotBrain.Rest(p, Pause, null); break;
                case NodeType.Event: yield return BotBrain.Event(p, Pause, null); break;
                default: yield return BotBrain.Chest(p, Pause, null); break;   // Treasure, Ancient, Elite Reward
            }
            if (p == null) yield break;
            BotBrain.Leave(p);
            for (float t = 0f; p != null && p.IsOpen && t < StuckSeconds; t += Time.unscaledDeltaTime) yield return null;
        }

        // ───────────────────────── Trận ─────────────────────────

        static IEnumerator Fight(CombatManager cm)
        {
            while (cm != null && cm.state != CombatManager.State.Over)
            {
                yield return Idle(cm);
                if (cm == null || cm.state != CombatManager.State.PlayerTurn) continue;
                for (int guard = 0; guard < 40 && cm.state == CombatManager.State.PlayerTurn; guard++)
                {
                    yield return new WaitForSeconds(Pause);
                    BotBrain.NextMove(cm, out int ult, out var card, out var target);
                    if (ult >= 0) cm.StartCoroutine(cm.UseUltimate(ult));
                    else if (card != null) cm.StartCoroutine(cm.PlayCard(card, target));
                    else break;
                    yield return null;
                    yield return Idle(cm);
                }
                if (cm != null && cm.state == CombatManager.State.PlayerTurn)
                {
                    yield return new WaitForSeconds(Pause);
                    cm.EndPlayerTurn();
                    yield return null;
                }
            }
            if (cm == null) yield break;

            // Thắng: bảng chọn lá (rồi đồ rơi) hiện sau ~0.5 s
            for (float t = 0f; cm != null && !cm.lootOpen && t < 1.5f; t += Time.deltaTime) yield return null;
            for (int step = 0; cm != null && cm.lootOpen && step < 10; step++)
            {
                yield return new WaitForSeconds(Pause);
                var p = FindAnyObjectByType<MapPanel>();
                if (p == null) continue;
                var gear = p.items.Find(x => x.gear != null && !x.sold);
                if (gear != null) yield return BotBrain.OfferGear(p, gear, Pause, null);
                else yield return BotBrain.PickCard(p, Pause, null);
            }
            yield return new WaitForSeconds(Pause * 2f);   // để người xem đọc VICTORY / DEFEAT
            if (cm != null && !cm.lootOpen) cm.LeaveCombat();
            yield return null;
        }

        /// <summary>Chờ tới lượt người chơi hoặc hết trận (quái đánh, hoạt cảnh lá, Ultimate...).</summary>
        static IEnumerator Idle(CombatManager cm)
        {
            for (float t = 0f; cm != null && cm.state != CombatManager.State.PlayerTurn && cm.state != CombatManager.State.Over;
                 t += Time.unscaledDeltaTime)
            {
                if (t > StuckSeconds) { Debug.LogWarning($"[AutoPlayer] chờ quá lâu ở {cm.state}"); yield break; }
                yield return null;
            }
        }
    }
}
