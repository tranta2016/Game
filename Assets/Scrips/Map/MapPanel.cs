using System;
using System.Collections;
using System.Collections.Generic;
using Combat;
using GameArt;
using GameUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RunMap
{
    /// <summary>
    /// Panel uGUI phủ lên map cho Shop và Rương (prefab Resources/UI/MapPanel).
    /// Trong lúc panel mở, MapManager khoá input của map.
    /// </summary>
    public class MapPanel : MonoBehaviour
    {
        [Header("Luật")]
        [SerializeField] int shopCardCount = 5;
        [SerializeField] int shopGearCount = 2;
        [SerializeField] int[] priceByCost = { 45, 60, 75 };   // cost 0 / 1 / 2+
        [SerializeField] int chestGoldMin = 40;
        [SerializeField] int chestGoldMax = 70;
        [SerializeField] int chestCardChoices = 3;
        [SerializeField, Range(0, 1)] float chestGearChance = 0.35f;

        [Header("Khung chung")]
        [SerializeField] GameObject page;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text goldText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] Transform cardRow;
        [SerializeField] Transform gearRow;
        [SerializeField] CardUiView cardTemplate;
        [SerializeField] GearSlotView gearTemplate;
        [SerializeField] Button leaveButton;
        [SerializeField] TMP_Text leaveLabel;

        [Header("Rương")]
        [SerializeField] Button chestButton;
        [SerializeField] RectTransform chestLid;
        [SerializeField] Image chestGlow;

        [Serializable]
        public class HeroColumn
        {
            public Button button;
            public Image portrait;
            public TMP_Text nameText;
            public TMP_Text roleText;
            public GearSlotView current;
            public TMP_Text hintText;
        }

        [Header("Chọn người mặc")]
        [SerializeField] GameObject chooser;
        [SerializeField] TMP_Text chooserTitle;
        [SerializeField] TMP_Text chooserStats;
        [Tooltip("Theo thứ tự Kael, Brann, Lyra")]
        [SerializeField] HeroColumn[] columns;
        [SerializeField] Button discardButton;

        static readonly Color GoldColor = new Color(1f, 0.82f, 0.3f);

        /// <summary>Một món bày ra. price = 0 là đồ miễn phí (rương).</summary>
        class Item
        {
            public GameObject go;
            public Button button;
            public TMP_Text priceText;
            public CardData card;
            public EquipmentData gear;
            public int price;
            public bool sold;
        }

        readonly List<Item> items = new List<Item>();
        Action onClose;
        Vector2 lidHome;

        public bool IsOpen => page.activeSelf;

        public static MapPanel Spawn() => Instantiate(Resources.Load<MapPanel>("UI/MapPanel"));

        void Awake()
        {
            DungeonTheme.Skin(transform);
            leaveButton.onClick.AddListener(Close);
            chestButton.onClick.AddListener(() => StartCoroutine(OpenChestRoutine()));
            lidHome = chestLid.anchoredPosition;
            cardTemplate.gameObject.SetActive(false);
            gearTemplate.gameObject.SetActive(false);
            page.SetActive(false);
        }

        // ───────────────────────── Mở / đóng ─────────────────────────

        void Begin(string title, Action close)
        {
            onClose = close;
            page.SetActive(true);
            chooser.SetActive(false);
            chestButton.gameObject.SetActive(false);
            leaveButton.gameObject.SetActive(false);
            titleText.text = title;
            ClearItems();
            RefreshGold();
        }

        void Close()
        {
            StopAllCoroutines();
            ClearItems();
            page.SetActive(false);
            var cb = onClose;
            onClose = null;
            cb?.Invoke();
        }

        void ClearItems()
        {
            foreach (var it in items) Destroy(it.go);
            items.Clear();
        }

        void ShowLeave(string label)
        {
            leaveLabel.text = label;
            leaveButton.gameObject.SetActive(true);
        }

        void RefreshGold()
        {
            goldText.text = $"Gold {RunState.Gold}";
            foreach (var it in items)
            {
                if (it.priceText == null || it.sold || it.price == 0) continue;
                it.priceText.color = RunState.Gold >= it.price ? GoldColor : new Color(1f, 0.35f, 0.3f);
            }
        }

        // ───────────────────────── Shop ─────────────────────────

        public void OpenShop(Action close)
        {
            Begin("Shop", close);
            hintText.text = "Click an item to buy it";

            foreach (var c in PickCards(shopCardCount))
                AddCard(c, priceByCost[Mathf.Clamp(c.cost, 0, priceByCost.Length - 1)], Buy);
            foreach (var g in EquipmentLibrary.Pick(shopGearCount))
                AddGear(g, g.price, Buy);

            ShowLeave("Leave");
            RefreshGold();
        }

        void Buy(Item it)
        {
            if (RunState.Gold < it.price)
            {
                hintText.text = "<color=#FF6060>Not enough gold</color>";
                return;
            }
            RunState.Gold -= it.price;
            MarkSold(it);
            RefreshGold();

            if (it.card != null)
            {
                RunState.Deck?.Add(it.card.Clone());
                hintText.text = $"{it.card.title} added to your deck";
            }
            else OpenChooser(it.gear, () => hintText.text = "Click an item to buy it");
        }

        void MarkSold(Item it)
        {
            it.sold = true;
            it.button.interactable = false;
            var cg = it.go.GetComponent<CanvasGroup>();
            if (cg) cg.alpha = 0.35f;
            if (it.priceText)
            {
                it.priceText.text = "SOLD";
                it.priceText.color = new Color(0.55f, 0.55f, 0.6f);
            }
        }

        // ───────────────────────── Rương ─────────────────────────

        public void OpenChest(string title, Action close)
        {
            Begin(title, close);
            hintText.text = "Click the chest to open it";
            chestButton.gameObject.SetActive(true);
            chestButton.interactable = true;
            chestLid.anchoredPosition = lidHome;
            chestLid.localRotation = Quaternion.identity;
            chestGlow.color = new Color(1f, 0.85f, 0.4f, 0f);
        }

        IEnumerator OpenChestRoutine()
        {
            chestButton.interactable = false;
            hintText.text = "";
            Vector2 to = lidHome + new Vector2(40f, 90f);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.4f)
            {
                float e = 1f - (1f - t) * (1f - t);
                chestLid.anchoredPosition = Vector2.Lerp(lidHome, to, e);
                chestLid.localRotation = Quaternion.Euler(0, 0, -25f * e);
                chestGlow.color = new Color(1f, 0.85f, 0.4f, 0.6f * e);
                yield return null;
            }

            int gold = UnityEngine.Random.Range(chestGoldMin, chestGoldMax + 1);
            RunState.Gold += gold;
            RefreshGold();
            hintText.text = $"<color=#FFD24D>+{gold} Gold</color>";
            yield return new WaitForSeconds(0.8f);

            chestButton.gameObject.SetActive(false);
            if (UnityEngine.Random.value < chestGearChance)
            {
                titleText.text = "Equipment found";
                hintText.text = $"+{gold} Gold  ·  Click the item to equip it";
                AddGear(EquipmentLibrary.Pick(1)[0], 0, it =>
                {
                    MarkSold(it);
                    OpenChooser(it.gear, Close);
                });
            }
            else
            {
                titleText.text = "Choose a card";
                hintText.text = $"+{gold} Gold  ·  Pick one card to add to your deck";
                foreach (var c in PickCards(chestCardChoices))
                    AddCard(c, 0, it =>
                    {
                        RunState.Deck?.Add(it.card.Clone());
                        Close();
                    });
            }
            ShowLeave("Skip");
        }

        // ───────────────────────── Chọn người mặc ─────────────────────────

        /// <summary>Hiện 3 nhân vật kèm món đang mặc ở slot đó; bấm 1 người để mặc, món cũ bị bỏ.</summary>
        void OpenChooser(EquipmentData item, Action after)
        {
            chooser.SetActive(true);
            chooserTitle.text = $"Equip <color=#{ColorUtility.ToHtmlStringRGB(item.TierColor)}>{item.name}</color> on";
            chooserStats.text = $"{EquipmentData.SlotName(item.slot)}  ·  {item.Stats().Replace("\n", "  ·  ")}";

            for (int i = 0; i < columns.Length; i++)
            {
                var hero = (Hero)i;
                var col = columns[i];
                var portrait = ArtLibrary.Portrait(hero);
                col.portrait.enabled = portrait != null;
                col.portrait.sprite = portrait;
                col.nameText.text = HeroInfo.Name(hero);
                col.nameText.color = HeroInfo.Color(hero);
                col.roleText.text = HeroInfo.Role(hero);
                var cur = RunState.GearOf(hero)[item.slot];
                col.current.Show(cur, item.slot);
                col.hintText.text = cur == null ? "Click to equip" : "Click to replace";
                col.button.onClick.RemoveAllListeners();
                col.button.onClick.AddListener(() =>
                {
                    RunState.Equip(hero, item);
                    chooser.SetActive(false);
                    after();
                });
            }
            discardButton.onClick.RemoveAllListeners();
            discardButton.onClick.AddListener(() =>
            {
                chooser.SetActive(false);
                after();
            });
        }

        // ───────────────────────── Tiện ích ─────────────────────────

        static List<CardData> PickCards(int count)
        {
            var pool = new List<Func<CardData>>(CardLibrary.RewardPool);
            var result = new List<CardData>();
            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                int k = UnityEngine.Random.Range(0, pool.Count);
                result.Add(pool[k]());
                pool.RemoveAt(k);
            }
            return result;
        }

        void AddCard(CardData c, int price, Action<Item> onClick)
        {
            var v = Instantiate(cardTemplate, cardRow);
            v.gameObject.SetActive(true);
            v.Show(c);
            Add(new Item { go = v.gameObject, button = v.button, priceText = v.priceText, card = c, price = price }, onClick);
        }

        void AddGear(EquipmentData g, int price, Action<Item> onClick)
        {
            var v = Instantiate(gearTemplate, gearRow);
            v.gameObject.SetActive(true);
            v.Show(g, g.slot);
            Add(new Item { go = v.gameObject, button = v.button, priceText = v.priceText, gear = g, price = price }, onClick);
        }

        void Add(Item it, Action<Item> onClick)
        {
            if (it.priceText)
            {
                it.priceText.gameObject.SetActive(it.price > 0);
                it.priceText.text = $"{it.price} Gold";
            }
            it.button.onClick.AddListener(() => { if (!it.sold) onClick(it); });
            items.Add(it);
        }
    }
}
