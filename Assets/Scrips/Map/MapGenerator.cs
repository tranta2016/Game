using System.Collections.Generic;

namespace RunMap
{
    public enum NodeType { Combat, Elite, Rest, Shop, Event, Treasure, Boss, Ancient }

    public class MapNode
    {
        public int floor, col;
        public NodeType type;
        public float jitterX, jitterY;               // lệch nhẹ vị trí để map trông tự nhiên
        public readonly List<MapNode> next = new List<MapNode>();
        public bool visited;
    }

    public class MapData
    {
        public int seed;
        public int columns;
        public ActConfig config;
        public readonly List<List<MapNode>> floors = new List<List<MapNode>>(); // tầng cuối = Boss
        public MapNode Boss => floors[floors.Count - 1][0];
        /// <summary>Tầng của hàng phòng đầu tiên (1 nếu có Ancient ở tầng 0).</summary>
        public int FirstRoomFloor => config.ancient ? 1 : 0;
    }

    /// <summary>
    /// Thông số một Act, chép theo Act 1 của Slay the Spire 2 (dữ liệu Spire Codex):
    /// 15 phòng chọn được + Ancient + Boss = 17 tầng, lưới 7 cột,
    /// 5 Elite, 3 Shop, 10–14 phòng "?" (Gauss, TB 12), 6–7 Rest; phần còn lại là Combat.
    /// </summary>
    public class ActConfig
    {
        public int rooms = 15;
        public int columns = 7;
        public int paths = 6;
        public bool ancient = true;

        public int elites = 5;               // StS2 Ascension 1+: 8
        public int shops = 3;
        public int unknownMin = 10, unknownMax = 14;
        public float unknownMean = 12f, unknownStdDev = 1f;
        public int restMin = 6, restMax = 7;

        public int noEliteRestRows = 5;      // 5 hàng phòng đầu không có Elite / Rest
        public int treasureRowFromEnd = 7;   // hàng Treasure cố định, đếm từ cuối (15 phòng → hàng thứ 9)

        public int TreasureRow => rooms - treasureRowFromEnd;

        public static ActConfig Act1 => new ActConfig();
    }

    /// <summary>
    /// Sinh map dạng lưới hàng × cột: vẽ vài đường đi từ dưới lên, mỗi bước lệch tối đa 1 cột,
    /// không cho hai đường cắt chéo nhau. Ancient ở dưới cùng nối vào mọi điểm xuất phát,
    /// mọi node hàng cuối nối vào Boss. Loại node chia theo hạn mức cố định (không tung xác suất từng node).
    /// </summary>
    public static class MapGenerator
    {
        public static MapData Generate(int seed) => Generate(seed, ActConfig.Act1);

        public static MapData Generate(int seed, ActConfig cfg)
        {
            var rng = new System.Random(seed);
            int rooms = cfg.rooms, columns = cfg.columns;
            int off = cfg.ancient ? 1 : 0;
            var grid = new MapNode[rooms, columns];

            MapNode Get(int r, int c) => grid[r, c] ??= new MapNode
            {
                floor = r + off, col = c,
                jitterX = (float)(rng.NextDouble() - 0.5) * 0.6f,
                jitterY = (float)(rng.NextDouble() - 0.5) * 0.5f,
            };

            int firstStart = -1;
            for (int p = 0; p < cfg.paths; p++)
            {
                int c = rng.Next(columns);
                if (p == 0) firstStart = c;
                else if (p == 1) while (c == firstStart) c = rng.Next(columns); // ít nhất 2 điểm xuất phát

                for (int r = 0; r < rooms - 1; r++)
                {
                    int nc = System.Math.Clamp(c + rng.Next(-1, 2), 0, columns - 1);
                    // Đi chéo c→nc sẽ cắt cạnh có sẵn nc→c ở cùng hàng → đi thẳng thay vào đó
                    if (nc != c && grid[r, nc] != null && grid[r + 1, c] != null && grid[r, nc].next.Contains(grid[r + 1, c]))
                        nc = c;
                    var from = Get(r, c);
                    var to = Get(r + 1, nc);
                    if (!from.next.Contains(to)) from.next.Add(to);
                    c = nc;
                }
            }

            var map = new MapData { seed = seed, columns = columns, config = cfg };

            if (cfg.ancient)
            {
                var ancient = new MapNode { floor = 0, col = columns / 2, type = NodeType.Ancient };
                map.floors.Add(new List<MapNode> { ancient });
            }

            for (int r = 0; r < rooms; r++)
            {
                var row = new List<MapNode>();
                for (int c = 0; c < columns; c++) if (grid[r, c] != null) row.Add(grid[r, c]);
                map.floors.Add(row);
            }

            if (cfg.ancient) map.floors[0][0].next.AddRange(map.floors[1]);

            var boss = new MapNode { floor = rooms + off, col = columns / 2, type = NodeType.Boss };
            foreach (var n in map.floors[rooms + off - 1]) n.next.Add(boss);
            map.floors.Add(new List<MapNode> { boss });

            AssignTypes(map, cfg, rng);
            return map;
        }

        // ───────────────────────── Chia loại node ─────────────────────────

        // Không được nối tiếp cùng loại (cha → con)
        static bool NoRepeat(NodeType t) =>
            t == NodeType.Elite || t == NodeType.Rest || t == NodeType.Shop || t == NodeType.Treasure;

        // Các node cùng một cha không được trùng loại (để mỗi ngã rẽ là một lựa chọn khác nhau)
        static bool SiblingUnique(NodeType t) =>
            t == NodeType.Elite || t == NodeType.Rest || t == NodeType.Shop;

        static void AssignTypes(MapData map, ActConfig cfg, System.Random rng)
        {
            int off = map.FirstRoomFloor;
            var parents = new Dictionary<MapNode, List<MapNode>>();
            foreach (var floor in map.floors)
            foreach (var n in floor)
            foreach (var m in n.next)
            {
                if (!parents.TryGetValue(m, out var list)) parents[m] = list = new List<MapNode>();
                list.Add(n);
            }

            // Hàng cố định: đầu = Combat, giữa = Treasure, cuối = Rest
            var free = new List<MapNode>();
            for (int r = 0; r < cfg.rooms; r++)
            foreach (var n in map.floors[r + off])
            {
                if (r == 0) n.type = NodeType.Combat;
                else if (r == cfg.rooms - 1) n.type = NodeType.Rest;
                else if (r == cfg.TreasureRow) n.type = NodeType.Treasure;
                else free.Add(n);
            }

            // Hạn mức của Act
            var bag0 = new List<NodeType>();
            for (int i = 0; i < cfg.elites; i++) bag0.Add(NodeType.Elite);
            for (int i = 0; i < cfg.shops; i++) bag0.Add(NodeType.Shop);
            int unknown = GaussInt(rng, cfg.unknownMean, cfg.unknownStdDev, cfg.unknownMin, cfg.unknownMax);
            for (int i = 0; i < unknown; i++) bag0.Add(NodeType.Event);
            int rest = rng.Next(cfg.restMin, cfg.restMax + 1);
            for (int i = 0; i < rest; i++) bag0.Add(NodeType.Rest);
            if (bag0.Count > free.Count) bag0.RemoveRange(free.Count, bag0.Count - free.Count);

            // Đặt tham lam theo thứ tự ngẫu nhiên; nếu còn sót thì làm lại với thứ tự khác,
            // giữ lần đặt được nhiều nhất (bước "sửa số phòng" của StS2)
            int bestLeft = int.MaxValue;
            NodeType[] best = null;
            for (int attempt = 0; attempt < 30 && bestLeft > 0; attempt++)
            {
                foreach (var n in free) n.type = NodeType.Combat;
                var order = new List<MapNode>(free);
                Shuffle(order, rng);
                var bag = new List<NodeType>(bag0);
                Shuffle(bag, rng);

                foreach (var n in order)
                {
                    for (int i = 0; i < bag.Count; i++)
                    {
                        if (!Legal(n, bag[i], cfg, off, parents)) continue;
                        n.type = bag[i];
                        bag.RemoveAt(i);
                        break;
                    }
                }

                if (bag.Count < bestLeft)
                {
                    bestLeft = bag.Count;
                    best = new NodeType[free.Count];
                    for (int i = 0; i < free.Count; i++) best[i] = free[i].type;
                }
            }
            for (int i = 0; i < free.Count; i++) free[i].type = best[i];
        }

        static bool Legal(MapNode n, NodeType t, ActConfig cfg, int off, Dictionary<MapNode, List<MapNode>> parents)
        {
            int r = n.floor - off;
            if ((t == NodeType.Elite || t == NodeType.Rest) && r < cfg.noEliteRestRows) return false;
            if (t == NodeType.Rest && r == cfg.rooms - 2) return false; // hàng cuối đã là Rest

            parents.TryGetValue(n, out var ps);
            if (NoRepeat(t))
            {
                if (ps != null) foreach (var p in ps) if (p.type == t) return false;
                foreach (var m in n.next) if (m.type == t) return false;
            }
            if (SiblingUnique(t) && ps != null)
            {
                foreach (var p in ps)
                foreach (var s in p.next)
                    if (s != n && s.type == t) return false;
            }
            return true;
        }

        static int GaussInt(System.Random rng, float mean, float sd, int min, int max)
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
            double z = System.Math.Sqrt(-2.0 * System.Math.Log(u1)) * System.Math.Cos(2.0 * System.Math.PI * u2);
            return System.Math.Clamp((int)System.Math.Round(mean + z * sd), min, max);
        }

        static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // ───────────────────────── Kiểm tra ─────────────────────────

        /// <summary>Kiểm tra map hợp lệ. Trả về null nếu ổn, ngược lại là mô tả lỗi.</summary>
        public static string Validate(MapData map)
        {
            var cfg = map.config ?? ActConfig.Act1;
            int off = map.FirstRoomFloor;
            if (map.floors[off].Count < 2) return "ít hơn 2 điểm xuất phát";
            if (cfg.ancient && map.floors[0][0].type != NodeType.Ancient) return "tầng 0 không phải Ancient";

            for (int f = 0; f < map.floors.Count - 1; f++)
            {
                foreach (var n in map.floors[f])
                {
                    if (n.next.Count == 0) return $"node ({f},{n.col}) cụt đường";
                    if (f > 0 && !map.floors[f - 1].Exists(p => p.next.Contains(n))) return $"node ({f},{n.col}) không có đường vào";
                }
                if (f == map.floors.Count - 2) continue; // cạnh vào Boss hội tụ một điểm, không tính cắt
                foreach (var a in map.floors[f])
                foreach (var an in a.next)
                foreach (var b in map.floors[f])
                foreach (var bn in b.next)
                    if (a.col < b.col && an.col > bn.col) return $"cạnh cắt nhau ở tầng {f}";
            }

            for (int r = 0; r < cfg.rooms; r++)
            foreach (var n in map.floors[r + off])
            {
                if (r == 0 && n.type != NodeType.Combat) return "hàng đầu phải là Combat";
                if (r == cfg.rooms - 1 && n.type != NodeType.Rest) return "hàng cuối phải là Rest";
                if (r == cfg.TreasureRow && n.type != NodeType.Treasure) return $"hàng {r} phải là Treasure";
                if (r < cfg.noEliteRestRows && (n.type == NodeType.Elite || n.type == NodeType.Rest))
                    return $"Elite/Rest ở hàng {r} (quá sớm)";
                if (NoRepeat(n.type) && r < cfg.rooms - 1)
                    foreach (var m in n.next)
                        if (m.type == n.type) return $"hai {n.type} nối tiếp ở hàng {r}";
            }
            return null;
        }

        /// <summary>Đếm số node mỗi loại trong các hàng tự do (không tính hàng cố định).</summary>
        public static Dictionary<NodeType, int> CountFree(MapData map)
        {
            var cfg = map.config ?? ActConfig.Act1;
            int off = map.FirstRoomFloor;
            var d = new Dictionary<NodeType, int>();
            for (int r = 1; r < cfg.rooms - 1; r++)
            {
                if (r == cfg.TreasureRow) continue;
                foreach (var n in map.floors[r + off])
                    d[n.type] = (d.TryGetValue(n.type, out var k) ? k : 0) + 1;
            }
            return d;
        }
    }
}
