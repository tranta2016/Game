using System.Collections.Generic;
using Combat;

namespace RunMap
{
    /// <summary>Tiến độ của run hiện tại, sống qua các lần đổi scene (static).</summary>
    // shortcut: chỉ giữ trong bộ nhớ, tắt game là mất run; thêm save file khi cần Continue
    public static class RunState
    {
        public static MapData Map;           // null = chưa có run
        public static MapNode Current;       // node vừa chọn, null = chưa đi bước nào
        public static int PartyHp = -1;      // -1 = đầy máu
        public static int PartyMaxHp = -1;
        public static int Gold;
        public static List<CardData> Deck;  // null = chưa có run, combat dùng bộ bài mặc định
        public static HeroGear[] Gear;      // theo thứ tự Hero; null = chưa có run
        public static string ResumeScene;   // scene để Continue từ main menu; null = về Map
        public static bool PendingChest;    // vừa hạ Elite → mở rương khi về map

        public const int StartGold = 999; // shortcut: tạm 999 để test, trả về 100 khi cân bằng game

        public static bool Active => Map != null;

        // ───── Phòng "?" (cơ chế Unknown room của Slay the Spire) ─────
        // Mỗi lần vào "?", tung theo tỉ lệ hiện tại; phần còn lại là Event.
        // Loại không ra thì tăng thêm đúng mức gốc, loại vừa ra thì quay về mức gốc.
        const float UnknownMonsterBase = 0.10f, UnknownShopBase = 0.03f, UnknownTreasureBase = 0.02f;
        static float unknownMonster, unknownShop, unknownTreasure;

        static void ResetUnknownOdds()
        {
            unknownMonster = UnknownMonsterBase;
            unknownShop = UnknownShopBase;
            unknownTreasure = UnknownTreasureBase;
        }

        /// <summary>Quyết định phòng "?" hoá ra là gì: Combat, Shop, Treasure hoặc Event.</summary>
        public static NodeType RollUnknown()
        {
            float r = UnityEngine.Random.value;
            NodeType result;
            if (r < unknownMonster) result = NodeType.Combat;
            else if (r < unknownMonster + unknownShop) result = NodeType.Shop;
            else if (r < unknownMonster + unknownShop + unknownTreasure) result = NodeType.Treasure;
            else result = NodeType.Event;

            unknownMonster = result == NodeType.Combat ? UnknownMonsterBase : unknownMonster + UnknownMonsterBase;
            unknownShop = result == NodeType.Shop ? UnknownShopBase : unknownShop + UnknownShopBase;
            unknownTreasure = result == NodeType.Treasure ? UnknownTreasureBase : unknownTreasure + UnknownTreasureBase;
            return result;
        }

        public static void NewRun(int seed)
        {
            Map = MapGenerator.Generate(seed);
            ResetUnknownOdds();
            Current = null;
            PendingChest = false;
            PartyHp = PartyMaxHp = -1;
            Gold = StartGold;
            Deck = CardLibrary.TeamDeck();
            Gear = new HeroGear[HeroInfo.Count];
            for (int i = 0; i < Gear.Length; i++) Gear[i] = new HeroGear();
        }

        public static HeroGear GearOf(Hero h) => Gear != null ? Gear[(int)h] : HeroGear.None;

        public static int TotalGearHp()
        {
            int s = 0;
            if (Gear != null) foreach (var g in Gear) s += g.Hp;
            return s;
        }

        /// <summary>Mặc đồ vào slot của nhân vật, món cũ bị bỏ. Máu hiện tại đổi theo máu tối đa.</summary>
        public static void Equip(Hero h, EquipmentData item)
        {
            var gear = Gear[(int)h];
            int delta = item.hp - (gear[item.slot]?.hp ?? 0);
            gear.slots[(int)item.slot] = item;
            if (PartyHp > 0) // -1 = đầy máu, combat tự tính lại máu tối đa
            {
                PartyMaxHp += delta;
                PartyHp = UnityEngine.Mathf.Clamp(PartyHp + delta, 1, PartyMaxHp);
            }
        }

        public static void Clear()
        {
            Map = null;
            Current = null;
            PartyHp = PartyMaxHp = -1;
            Gold = 0;
            PendingChest = false;
            ResumeScene = null;
            Deck = null;
            Gear = null;
        }
    }
}
