using Combat;
using GameArt;
using RunMap;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Nút "Equipment" + màn xem trang bị (chỉ xem): cột nhân vật bên trái, trang bị người đang chọn bên phải.
    /// Prefab Resources/UI/EquipmentScreen, Map và Combat tự tạo bằng Spawn().
    /// </summary>
    public class EquipmentScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        [SerializeField] Button openButton;
        [SerializeField] GameObject page;
        [SerializeField] Button closeButton;

        [Header("Cột trái, theo thứ tự Kael, Brann, Lyra")]
        [SerializeField] Button[] heroButtons;
        [SerializeField] Image[] heroPortraits;

        [Header("Bên phải")]
        [SerializeField] TMP_Text heroName;
        [SerializeField] TMP_Text heroRole;
        [Tooltip("Theo thứ tự Weapon, Chest, Legs")]
        [SerializeField] GearSlotView[] slots;
        [SerializeField] TMP_Text totalText;

        Hero selected = Hero.Kael;
        TMP_Text[] statTexts;   // hàng chỉ số có icon ngay trên khối bộ set

        public static void Spawn()
        {
            var prefab = Resources.Load<EquipmentScreen>("UI/EquipmentScreen");
            if (prefab != null) Instantiate(prefab);
            else Debug.LogError("Thiếu prefab Resources/UI/EquipmentScreen");
        }

        void Start()
        {
            IsOpen = false;
            BuildStatRow();
            DungeonTheme.Skin(transform);
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            for (int i = 0; i < heroButtons.Length; i++)
            {
                var h = (Hero)i;
                heroButtons[i].onClick.AddListener(() => Select(h));
                var p = ArtLibrary.Portrait(h);
                heroPortraits[i].enabled = p != null;
                heroPortraits[i].sprite = p;
            }
            page.SetActive(false);
        }

        /// <summary>4 ô chỉ số (Damage, Block, Max HP, Sanity Resist) có icon, đặt ngay trên chữ Total; Total dời xuống chỉ còn bộ set.</summary>
        void BuildStatRow()
        {
            var total = (RectTransform)totalText.transform;
            var row = UiKit.Rect(total.parent, "StatRow", total.anchorMin, total.anchoredPosition + new Vector2(0, 50), new Vector2(total.sizeDelta.x, 44));
            row.pivot = total.pivot;
            string[] icons = { "damage", "block", "hp", "sanity" };
            statTexts = new TMP_Text[icons.Length];
            float w = total.sizeDelta.x / icons.Length;
            for (int i = 0; i < icons.Length; i++)
            {
                var cell = UiKit.Rect(row, icons[i], new Vector2(0, 0.5f), new Vector2(i * w, 0), new Vector2(w - 10, 44));
                statTexts[i] = UiKit.Text(cell, "", 28, FontStyles.Bold, TextAlignmentOptions.Left);
                statTexts[i].color = totalText.color;
                UiArt.AddIcon(statTexts[i], icons[i], 36);
            }
            total.anchoredPosition -= new Vector2(0, 30);
            total.sizeDelta -= new Vector2(0, 40);
        }

        void Open()
        {
            if (PauseMenu.IsOpen) return;
            Select(selected);
            page.SetActive(true);
            IsOpen = true;
        }

        void Close()
        {
            page.SetActive(false);
            IsOpen = false;
        }

        void OnDestroy() => IsOpen = false;

        void Select(Hero h)
        {
            selected = h;
            for (int i = 0; i < heroButtons.Length; i++)
            {
                var c = HeroInfo.Color((Hero)i);
                // người đang chọn: màu đậm; người khác: mờ
                heroButtons[i].image.color = i == (int)h ? c : Color.Lerp(c, new Color(0.15f, 0.16f, 0.2f), 0.7f);
            }

            var gear = RunState.GearOf(h);
            heroName.text = HeroInfo.Name(h);
            heroName.color = HeroInfo.Color(h);
            heroRole.text = HeroInfo.Role(h);
            for (int s = 0; s < slots.Length; s++) slots[s].Show(gear[(EquipSlot)s], (EquipSlot)s);
            statTexts[0].text = $"+{gear.Damage} Damage";
            statTexts[1].text = $"+{gear.Block} Block";
            statTexts[2].text = $"+{gear.Hp} Max HP";
            statTexts[3].text = $"{gear.SanityResist * 100f:0}% Sanity Resist";
            var sb = new System.Text.StringBuilder();
            // Set đếm trên cả đội: hiện mọi set đang có ít nhất 1 món, thưởng đã kích hoạt thì sáng màu
            foreach (var set in EquipmentSets.All)
            {
                int n = RunState.SetCount(set);
                if (n == 0) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append($"<color=#7FD0FF>{set} {n}/3 (party)</color>");
                for (int p = 2; p <= 3; p++)
                    sb.Append(n >= p ? $"  <color=#FFD24A>{p}: {EquipmentSets.Bonus(set, p)}</color>"
                                     : $"  <color=#777777>{p}: {EquipmentSets.Bonus(set, p)}</color>");
            }
            totalText.text = sb.ToString();
            GearSlotView.FitText(totalText);
        }
    }
}
