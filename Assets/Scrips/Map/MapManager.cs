using System.Collections.Generic;
using Combat;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RunMap
{
    /// <summary>
    /// Vẽ map node của run và cho người chơi chọn node tiếp theo.
    /// Cuộn bằng con lăn chuột hoặc kéo chuột. Gắn vào một GameObject trống trong scene Map.
    /// </summary>
    public class MapManager : MonoBehaviour
    {
        [SerializeField] string combatScene = "SampleScene";
        [SerializeField] float rowGap = 1.5f;
        [SerializeField] float colGap = 1.75f;   // 7 cột × 1.75 vừa khung, không đè bảng chú thích
        [SerializeField] float nodeRadius = 0.42f;
        [SerializeField] float scrollSpeed = 0.012f;
        [Tooltip("Chỉ trong Editor: click được mọi node để test")]
        [SerializeField] bool debugMode;

        class NodeView
        {
            public MapNode node;
            public Transform root;
            public SpriteRenderer ring, fill, mark;
            public TextMeshPro label;
        }

        class EdgeView
        {
            public MapNode from, to;
            public readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
        }

        readonly List<NodeView> nodes = new List<NodeView>();
        readonly List<EdgeView> edges = new List<EdgeView>();
        readonly HashSet<MapNode> available = new HashSet<MapNode>();
        Camera cam;
        MapPanel panel;
        TextMeshPro headerText, tooltipText;
        GameObject hud;
        NodeView hovered;
        float camMinY, camMaxY;
        bool pressing, dragged;
        Vector2 pressScreenPos;
        float pressCamY;

        static readonly Color BgColor = new Color(0.07f, 0.06f, 0.06f);
        static readonly Color EdgeColor = new Color(0.66f, 0.47f, 0.24f, 0.45f);
        static readonly Color EdgeVisitedColor = new Color(1f, 0.62f, 0.25f, 1f);

        void Start()
        {
            if (!RunState.Active) RunState.NewRun(System.Environment.TickCount);
            RunState.ResumeScene = SceneManager.GetActiveScene().name;
            GameUI.EquipmentScreen.Spawn();
#if UNITY_EDITOR
            string err = MapGenerator.Validate(RunState.Map);
            if (err != null) Debug.LogError($"Map seed {RunState.Map.seed} lỗi: {err}");
#endif
            cam = Camera.main;
            cam.backgroundColor = BgColor;
            ShapeFactory.MakeBackground(cam, GameArt.ArtLibrary.MapBackground);
            panel = MapPanel.Spawn();

            BuildMap();
            BuildHud();
            RefreshStates();

            float ortho = cam.orthographicSize;
            camMinY = -rowGap + ortho - 0.6f;
            camMaxY = Mathf.Max(camMinY, NodePos(RunState.Map.Boss).y + 1.6f - ortho);
            float focusY = RunState.Current != null ? NodePos(RunState.Current).y + 2.5f : 0f;
            SetCamY(focusY);

            if (RunState.PendingChest)
            {
                RunState.PendingChest = false;
                hud.SetActive(false);
                panel.OpenChest("Elite Reward", OnPanelClosed);
            }
        }

        // ───────────────────────── Dựng map ─────────────────────────

        float Radius(MapNode n) => n.type switch
        {
            NodeType.Boss => 1.05f,
            NodeType.Ancient => 0.75f,
            _ => nodeRadius,
        };

        Vector3 NodePos(MapNode n)
        {
            var map = RunState.Map;
            if (n.type == NodeType.Boss) return new Vector3(0, n.floor * rowGap + 0.8f, 0);
            if (n.type == NodeType.Ancient) return new Vector3(0, n.floor * rowGap - 0.3f, 0);
            float x = (n.col - (map.columns - 1) / 2f) * colGap + n.jitterX;
            return new Vector3(x, n.floor * rowGap + n.jitterY, 0);
        }

        void BuildMap()
        {
            var root = new GameObject("Map").transform;
            foreach (var floor in RunState.Map.floors)
            foreach (var n in floor)
            foreach (var to in n.next)
                edges.Add(BuildEdge(root, n, to));

            foreach (var floor in RunState.Map.floors)
            foreach (var n in floor)
                nodes.Add(BuildNode(root, n));
        }

        EdgeView BuildEdge(Transform parent, MapNode from, MapNode to)
        {
            var e = new EdgeView { from = from, to = to };
            Vector3 a = NodePos(from), b = NodePos(to);
            float len = Vector3.Distance(a, b);
            float startGap = Radius(from) + 0.12f;
            float endGap = Radius(to) + 0.12f;
            for (float d = startGap; d < len - endGap; d += 0.24f)
                e.dots.Add(ShapeFactory.MakeSprite(parent, "Dot", ShapeFactory.Circle, EdgeColor,
                    new Vector2(0.09f, 0.09f), Vector3.Lerp(a, b, d / len), 1));
            return e;
        }

        NodeView BuildNode(Transform parent, MapNode n)
        {
            var v = new NodeView { node = n };
            var go = new GameObject($"{n.type} ({n.floor},{n.col})");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = NodePos(n);
            v.root = go.transform;

            float r = Radius(n);
            v.mark = ShapeFactory.MakeSprite(v.root, "Visited", ShapeFactory.Circle, EdgeVisitedColor,
                Vector2.one * (r * 2f + 0.28f), Vector3.zero, 2);
            v.ring = ShapeFactory.MakeSprite(v.root, "Ring", ShapeFactory.Circle, new Color(0.05f, 0.05f, 0.07f),
                Vector2.one * (r * 2f + 0.12f), Vector3.zero, 3);
            var icon = GameArt.ArtLibrary.Node(n.type);
            v.fill = ShapeFactory.MakeSprite(v.root, "Fill", icon != null ? icon : ShapeFactory.Circle,
                icon != null ? Color.white : TypeColor(n.type), Vector2.one * (r * 2f), Vector3.zero, 4);
            v.label = ShapeFactory.MakeText(v.root, "Label", icon != null ? "" : TypeSymbol(n.type),
                n.type == NodeType.Boss ? 4.5f : 4f, Color.white, Vector3.zero, 5, Vector2.one * r * 2f, FontStyles.Bold);
            return v;
        }

        void BuildHud()
        {
            var hud = new GameObject("Hud").transform;
            this.hud = hud.gameObject;
            hud.SetParent(cam.transform, false);
            hud.localPosition = new Vector3(0, 0, 10);
            float h = cam.orthographicSize, w = h * cam.aspect;

            headerText = ShapeFactory.MakeText(hud, "Header", "", 3.4f, GameUI.DungeonTheme.Torch,
                new Vector3(-w + 2.4f, h - 0.5f, 0), 20, new Vector2(4.5f, 0.6f), FontStyles.Bold);
            headerText.textWrappingMode = TextWrappingModes.NoWrap;
            headerText.alignment = TextAlignmentOptions.Left;

            tooltipText = ShapeFactory.MakeText(hud, "Tooltip", "", 3.2f, new Color(1f, 0.9f, 0.6f),
                new Vector3(0, -h + 0.45f, 0), 20, new Vector2(8f, 0.6f), FontStyles.Bold);

            // Chú thích ký hiệu góc phải
            var types = new[] { NodeType.Ancient, NodeType.Combat, NodeType.Elite, NodeType.Event, NodeType.Rest, NodeType.Shop, NodeType.Treasure, NodeType.Boss };
            float legendH = types.Length * 0.6f + 0.3f;
            // Đẩy xuống dưới nút Equipment (prefab: cao 60 + lề 20 + khe 10px, CanvasScaler 1920x1080 match 0.5)
            float top = h - 90f * Mathf.Sqrt(Screen.width / 1920f * Screen.height / 1080f) * 2f * h / Screen.height;
            ShapeFactory.MakeSprite(hud, "LegendBg", ShapeFactory.Plate, GameUI.DungeonTheme.Stone,
                new Vector2(3.4f, legendH), new Vector3(w - 1.85f, top - 0.3f - legendH / 2f, 0), 19);
            for (int i = 0; i < types.Length; i++)
            {
                var pos = new Vector3(w - 2.6f, top - 0.6f - i * 0.6f, 0);
                var icon = GameArt.ArtLibrary.Node(types[i]);
                ShapeFactory.MakeSprite(hud, "LegendDot", icon != null ? icon : ShapeFactory.Circle,
                    icon != null ? Color.white : TypeColor(types[i]), new Vector2(0.42f, 0.42f), pos, 20);
                if (icon == null)
                    ShapeFactory.MakeText(hud, "LegendSym", TypeSymbol(types[i]) == "BOSS" ? "B" : TypeSymbol(types[i]),
                        2.4f, Color.white, pos, 21, new Vector2(0.42f, 0.42f), FontStyles.Bold);
                var t = ShapeFactory.MakeText(hud, "LegendName", TypeName(types[i]), 2.6f, GameUI.DungeonTheme.Parchment,
                    pos + new Vector3(1.3f, 0, 0), 21, new Vector2(2f, 0.42f));
                t.alignment = TextAlignmentOptions.Left;
            }
        }

        // ───────────────────────── Trạng thái ─────────────────────────

        void RefreshStates()
        {
            available.Clear();
            if (RunState.Current == null) available.UnionWith(RunState.Map.floors[0]);
            else available.UnionWith(RunState.Current.next);
#if UNITY_EDITOR
            if (debugMode) foreach (var v in nodes) available.Add(v.node);
#endif

            int curFloor = RunState.Current?.floor ?? -1;
            foreach (var v in nodes)
            {
                bool avail = available.Contains(v.node);
                bool past = v.node.floor <= curFloor && !v.node.visited;
                float alpha = v.node.visited || avail ? 1f : past ? 0.25f : 0.6f;
                v.mark.enabled = v.node.visited;
                SetAlpha(v.fill, alpha);
                SetAlpha(v.ring, alpha);
                v.label.alpha = alpha;
            }
            foreach (var e in edges)
            {
                bool walked = e.from.visited && e.to.visited;
                bool next = e.from == RunState.Current && available.Contains(e.to);
                var c = walked ? EdgeVisitedColor : next ? GameUI.DungeonTheme.Parchment : EdgeColor;
                foreach (var d in e.dots) d.color = c;
            }

            string hp = RunState.PartyHp > 0 ? $"   HP {RunState.PartyHp}/{RunState.PartyMaxHp}" : "";
            headerText.text = $"Floor {curFloor + 1}/{RunState.Map.floors.Count}{hp}   Gold {RunState.Gold}   Deck {RunState.Deck?.Count ?? 0}";
        }

        static void SetAlpha(SpriteRenderer sr, float a)
        {
            var c = sr.color;
            c.a = a;
            sr.color = c;
        }

        // ───────────────────────── Input ─────────────────────────

        void Update()
        {
            if (GameUI.PauseMenu.IsOpen || GameUI.EquipmentScreen.IsOpen)
            {
                pressing = false; // lần thả chuột để đóng menu không được tính là chọn node
                return;
            }
            var mouse = Mouse.current;
            if (mouse == null || cam == null) return;
            if (panel.IsOpen)
            {
                pressing = false;
                return;
            }

            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0) SetCamY(cam.transform.position.y + wheel * scrollSpeed);

            Vector2 screen = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressing = true;
                dragged = false;
                pressScreenPos = screen;
                pressCamY = cam.transform.position.y;
            }
            if (pressing && mouse.leftButton.isPressed)
            {
                float dy = screen.y - pressScreenPos.y;
                if (Mathf.Abs(dy) > 8f) dragged = true;
                if (dragged) SetCamY(pressCamY - dy * 2f * cam.orthographicSize / Screen.height);
            }

            Vector3 mp = cam.ScreenToWorldPoint(screen);
            mp.z = 0;
            UpdateHover(mp);

            if (pressing && mouse.leftButton.wasReleasedThisFrame)
            {
                pressing = false;
                if (!dragged && hovered != null) Choose(hovered.node);
            }
        }

        void UpdateHover(Vector3 mp)
        {
            hovered = null;
            foreach (var v in nodes)
            {
                if (!available.Contains(v.node)) continue;
                float r = Radius(v.node) + (v.node.type == NodeType.Boss ? 0.05f : 0.1f);
                if (Vector2.Distance(mp, v.root.position) <= r) { hovered = v; break; }
            }

            foreach (var v in nodes)
            {
                float s = 1f;
                if (v == hovered) s = 1.25f;
                else if (available.Contains(v.node)) s = 1f + 0.08f * Mathf.Sin(Time.time * 5f + v.node.col);
                v.root.localScale = Vector3.one * s;
            }
            tooltipText.text = hovered != null ? TypeName(hovered.node.type) : "";
        }

        void SetCamY(float y)
        {
            var p = cam.transform.position;
            p.y = Mathf.Clamp(y, camMinY, camMaxY);
            cam.transform.position = p;
        }

        void Choose(MapNode n)
        {
            n.visited = true;
            RunState.Current = n;
            if (n.type == NodeType.Combat || n.type == NodeType.Elite || n.type == NodeType.Boss)
            {
                SceneManager.LoadScene(combatScene);
                return;
            }
            RefreshStates();
            hovered = null;
            tooltipText.text = "";
            // Phòng "?" tung ra loại thật: Combat / Shop / Treasure / Event (xem RunState.RollUnknown)
            var room = n.type == NodeType.Event ? RunState.RollUnknown() : n.type;
            if (room == NodeType.Combat)
            {
                SceneManager.LoadScene(combatScene); // RunState.Current vẫn là Event → combat thường
                return;
            }
            if (room == NodeType.Shop) { hud.SetActive(false); panel.OpenShop(OnPanelClosed); }
            else if (room == NodeType.Treasure) { hud.SetActive(false); panel.OpenChest("Treasure", OnPanelClosed); }
            // shortcut: Event chưa có sự kiện thật nên tạm mở rương; thay khi làm hệ thống Event
            else if (room == NodeType.Event) { hud.SetActive(false); panel.OpenChest("Mysterious Chest", OnPanelClosed); }
            // shortcut: Ancient chưa có danh sách phúc lành (kiểu Neow) nên tạm mở rương; thay khi làm hệ thống Ancient
            else if (room == NodeType.Ancient) { hud.SetActive(false); panel.OpenChest("Ancient's Blessing", OnPanelClosed); }
            // shortcut: Rest chưa có gameplay, chỉ đánh dấu đã đi qua
        }

        void OnPanelClosed()
        {
            hud.SetActive(true);
            RefreshStates();
        }

        // ───────────────────────── Kiểu node ─────────────────────────

        static Color TypeColor(NodeType t) => t switch
        {
            NodeType.Combat => new Color(0.72f, 0.3f, 0.27f),
            NodeType.Elite => new Color(0.55f, 0.28f, 0.7f),
            NodeType.Rest => new Color(0.28f, 0.62f, 0.38f),
            NodeType.Shop => new Color(0.85f, 0.68f, 0.22f),
            NodeType.Event => new Color(0.27f, 0.5f, 0.8f),
            NodeType.Treasure => new Color(0.82f, 0.45f, 0.18f),
            NodeType.Ancient => new Color(0.2f, 0.62f, 0.66f),
            _ => new Color(0.5f, 0.1f, 0.12f),
        };

        static string TypeSymbol(NodeType t) => t switch
        {
            NodeType.Combat => "!",
            NodeType.Elite => "E",
            NodeType.Rest => "+",
            NodeType.Shop => "$",
            NodeType.Event => "?",
            NodeType.Treasure => "T",
            NodeType.Ancient => "A",
            _ => "BOSS",
        };

        static string TypeName(NodeType t) => t switch
        {
            NodeType.Combat => "Combat",
            NodeType.Elite => "Elite",
            NodeType.Rest => "Rest Site",
            NodeType.Shop => "Shop",
            NodeType.Event => "Event",
            NodeType.Treasure => "Treasure",
            NodeType.Ancient => "Ancient",
            _ => "Boss",
        };
    }
}
