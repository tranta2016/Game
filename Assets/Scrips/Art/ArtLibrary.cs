using System;
using System.Collections.Generic;
using Combat;
using RunMap;
using UnityEngine;

namespace GameArt
{
    /// <summary>
    /// Một asset duy nhất chứa mọi hình gắn cho thứ định nghĩa trong code (node, bài, trang bị, chân dung, nền).
    /// File: Assets/Resources/ArtLibrary.asset. Ô nào để trống thì game dùng hình tạm như cũ.
    /// Danh sách tự cập nhật khi thêm lá bài / trang bị mới trong code (mở asset là thấy ô mới).
    /// </summary>
    [CreateAssetMenu(fileName = "ArtLibrary", menuName = "Game/Art Library")]
    public class ArtLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string key;     // Unity dùng chuỗi đầu tiên làm nhãn của phần tử trong Inspector
            public Sprite sprite;
        }

        [Header("Nền")]
        public Sprite mapBackground;
        public Sprite combatBackground;
        public Sprite menuBackground;

        [Header("Chân dung nhân vật (Equipment, chọn người mặc)")]
        public List<Entry> portraits = new List<Entry>();

        [Header("Icon node trên map")]
        public List<Entry> nodes = new List<Entry>();

        [Header("Hình minh hoạ lá bài (theo tên lá)")]
        public List<Entry> cards = new List<Entry>();

        [Header("Icon trang bị theo slot (Weapon/Chest/Legs): dùng khi món chưa có ảnh riêng")]
        public List<Entry> equipmentSlots = new List<Entry>();

        [Header("Icon trang bị (theo tên món, để trống = dùng icon slot)")]
        public List<Entry> equipment = new List<Entry>();

        static ArtLibrary instance;
        static ArtLibrary I => instance != null ? instance : instance = Resources.Load<ArtLibrary>("ArtLibrary");

        public static Sprite MapBackground => I != null ? I.mapBackground : null;
        public static Sprite CombatBackground => I != null ? I.combatBackground : null;
        public static Sprite MenuBackground => I != null ? I.menuBackground : null;
        public static Sprite Portrait(Hero h) => Find(I?.portraits, h.ToString());
        public static Sprite Node(NodeType t) => Find(I?.nodes, t.ToString());
        public static Sprite Card(CardData c) => Find(I?.cards, c.ArtKey);
        public static Sprite Equipment(EquipmentData e)
        {
            var own = Find(I?.equipment, e.name);
            return own != null ? own : EquipmentSlot(e.slot); // không dùng ?? : Unity object "null giả" lọt qua
        }
        public static Sprite EquipmentSlot(EquipSlot s) => Find(I?.equipmentSlots, s.ToString());

        static Sprite Find(List<Entry> list, string key)
        {
            if (list == null) return null;
            foreach (var e in list) if (e.key == key) return e.sprite;
            return null;
        }

        void OnValidate()
        {
            Sync(portraits, Enum.GetNames(typeof(Hero)));
            Sync(nodes, Enum.GetNames(typeof(NodeType)));
            var cardKeys = new List<string>();
            foreach (var c in CardLibrary.TeamDeck()) if (!cardKeys.Contains(c.title)) cardKeys.Add(c.title); // lá khởi đầu (+ biến thể dùng chung ảnh)
            foreach (var make in CardLibrary.RewardPool) cardKeys.Add(make().title);
            cardKeys.Add("Dread");
            cardKeys.Add("Brine");
            Sync(cards, cardKeys);
            var gearKeys = new List<string>();
            foreach (var e in EquipmentLibrary.All) gearKeys.Add(e.name);
            Sync(equipment, gearKeys);
            Sync(equipmentSlots, Enum.GetNames(typeof(EquipSlot)));
        }

        /// <summary>Danh sách = đúng các key hiện có trong code, giữ lại sprite đã gắn.</summary>
        static void Sync(List<Entry> list, IList<string> keys)
        {
            var old = new Dictionary<string, Sprite>();
            foreach (var e in list) if (e.key != null) old[e.key] = e.sprite;
            list.Clear();
            foreach (var k in keys) list.Add(new Entry { key = k, sprite = old.TryGetValue(k, out var s) ? s : null });
        }
    }
}
