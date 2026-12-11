using System;
using System.Collections;
using System.Collections.Generic;
using Combat;
using GameArt;
using GameUI;
using GameAudio;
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
        [SerializeField] int shopRemovePrice = 75;   // dịch vụ bỏ lá ở Shop (bot: Gold dư ~270 cuối run)
        [SerializeField] int[] priceByRarity = { 50, 75, 110 };   // Common / Uncommon / Rare
        [SerializeField] int chestGoldMin = 40;
        [SerializeField] int chestGoldMax = 70;
        [SerializeField] int chestCardChoices = 3;
        [SerializeField, Range(0, 1)] float chestGearChance = 0.35f;

        [Header("Sự kiện ?")]
        [SerializeField] int[] coinBets = { 25, 50, 100 };
        [SerializeField] int coinMaxDoubles = 3;
        [SerializeField, Range(0, 1)] float coinLoseSanity = 0.10f;
        [SerializeField] int prayPrice = 40;
        [SerializeField, Range(0, 1)] float prayRelief = 0.25f;
        [SerializeField] int curePrice = 90;
        [SerializeField] int stealGold = 60;
        [SerializeField, Range(0, 1)] float stealSanity = 0.20f;
        [SerializeField] int smithEpiphanyPrice = 80;
        [SerializeField] int smithMeditatePrice = 60;
        [SerializeField] int smithRemovePrice = 50;
        [SerializeField] int smithCopyPrice = 100;
        [SerializeField] int minDeckSize = 5;

        [Header("Khung chung")]
        [SerializeField] GameObject page;
        [SerializeField] internal TMP_Text titleText;
        [SerializeField] TMP_Text goldText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] Transform cardRow;
        [SerializeField] Transform gearRow;
        [SerializeField] CardUiView cardTemplate;
        [SerializeField] GearSlotView gearTemplate;
        [SerializeField] internal Button leaveButton;
        [SerializeField] TMP_Text leaveLabel;

        [Header("Rương")]
        [SerializeField] internal Button chestButton;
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
        [SerializeField] internal GameObject chooser;
        [SerializeField] TMP_Text chooserTitle;
        [SerializeField] TMP_Text chooserStats;
        [Tooltip("Theo thứ tự Kael, Brann, Lyra")]
        [SerializeField] internal HeroColumn[] columns;
        [SerializeField] internal Button discardButton;

        static readonly Color GoldColor = new Color(1f, 0.82f, 0.3f);

        /// <summary>Một món bày ra. price = 0 là đồ miễn phí (rương).</summary>
        internal class Item
        {
            public GameObject go;
            public Button button;
            public TMP_Text priceText;
            public CardData card;
            public EquipmentData gear;
            public int price;
            public bool sold;
        }

        internal readonly List<Item> items = new List<Item>();
        Action onClose;
        Vector2 lidHome;
        Backdrop pageBackdrop, chooserBackdrop;
        HeroChips partyChips;   // thanh Sanity 3 hero ở Rest / Chapel

        public bool IsOpen => page.activeSelf;

        public static MapPanel Spawn() => Instantiate(Resources.Load<MapPanel>("UI/MapPanel"));

        void Awake()
        {
            DungeonTheme.Skin(transform);
            pageBackdrop = Backdrop.On(FullImage(page));
            chooserBackdrop = Backdrop.On(FullImage(chooser));
            UiArt.AddIcon(goldText, "gold", 46);
            partyChips = HeroChips.Build((RectTransform)page.transform, new Vector2(0, 290), new Vector2(0.5f, 0.5f));
            partyChips.gameObject.SetActive(false);
            leaveButton.onClick.AddListener(Close);
            chestButton.onClick.AddListener(() => StartCoroutine(OpenChestRoutine()));
            lidHome = chestLid.anchoredPosition;
            cardTemplate.gameObject.SetActive(false);
            gearTemplate.gameObject.SetActive(false);
            page.SetActive(false);
        }

        static Image FullImage(GameObject go)
        {
            var img = go.GetComponent<Image>();
            return img != null ? img : go.AddComponent<Image>();
        }

        // ───────────────────────── Mở / đóng ─────────────────────────

        /// <summary>room: tên ảnh nền Resources/UI/Rooms/&lt;room&gt; (thiếu ảnh thì Map mờ phía sau + khung panel).</summary>
        void Begin(string title, Action close, string room)
        {
            onClose = close;
            pageBackdrop.Show(room);
            rolledForms.Clear();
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
            foreach (var it in items)
            {
                it.go.SetActive(false);   // Destroy chờ tới cuối frame: tắt trước để lưới / hàng xếp lại ngay
                Destroy(it.go);
            }
            items.Clear();
            foreach (var row in new[] { cardRow, gearRow }) PlaceRow(row, 0f, 0f, 1f);
            if (pickView != null) pickView.gameObject.SetActive(false);
            if (partyChips != null) partyChips.gameObject.SetActive(false);
        }

        /// <summary>Hàng quá dài thì thu nhỏ cho vừa khung. Hai hàng thu cùng tỉ lệ để lá ở hàng trên / dưới to bằng nhau.</summary>
        void FitCardRow()
        {
            float wTop = RowWidth(cardRow), wBottom = RowWidth(gearRow);
            float roomTop = ((RectTransform)cardRow).rect.width, roomBottom = ((RectTransform)gearRow).rect.width;
            float k = Mathf.Min(wTop > roomTop && roomTop > 0 ? roomTop / wTop : 1f,
                                wBottom > roomBottom && roomBottom > 0 ? roomBottom / wBottom : 1f);
            PlaceRow(cardRow, wTop, roomTop, k);
            PlaceRow(gearRow, wBottom, roomBottom, k);
        }

        float RowWidth(Transform row)
        {
            float w = 0;
            int n = 0;
            foreach (var it in items)
            {
                if (it.go.transform.parent != row) continue;
                w += ((RectTransform)it.go.transform).sizeDelta.x;
                n++;
            }
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            if (layout != null && n > 1) w += layout.spacing * (n - 1);
            return w;
        }

        /// <summary>
        /// Thu hàng theo k. HorizontalLayoutGroup bị tràn thì xếp từ mép trái chứ không căn giữa,
        /// nên sau khi thu quanh tâm hàng lệch phải k·(w − room)/2: dời ngược lại cho cân.
        /// </summary>
        static void PlaceRow(Transform row, float w, float room, float k)
        {
            var rt = (RectTransform)row;
            rt.localScale = Vector3.one * k;
            rt.anchoredPosition = new Vector2(w > room ? k * (room - w) / 2f : 0f, rt.anchoredPosition.y);
        }

        /// <summary>
        /// Bày danh sách lá để chọn (Epiphany, Meditation, bỏ lá): lưới 5 lá một hàng, lá thu 80% để vừa 3 hàng,
        /// nhiều hơn thì lăn chuột để cuộn. Nút Back ở dưới cùng, cạnh nút Leave.
        /// </summary>
        void AddCardList(List<CardData> cards, Action<Item> onClick, Action back)
        {
            var grid = PickGrid();
            foreach (var c in cards) AddCard(c, 0, onClick, grid);
            AddBackButton(back);
        }

        const float PickScale = 0.8f;
        RectTransform pickView, pickContent;   // khung cuộn + lưới 5 cột, tạo lần đầu cần

        RectTransform PickGrid()
        {
            if (pickView == null)
            {
                // giữa dòng gợi ý (đáy y 340) và nút Leave (đỉnh y -410): vừa 3 hàng lá ở 80%
                pickView = UiKit.Rect(page.transform, "PickView", new Vector2(0.5f, 0.5f), new Vector2(0, -38), new Vector2(1000, 736));
                UiKit.Image(pickView, new Color(0, 0, 0, 0));   // bắt lăn chuột ở khe giữa các lá
                pickView.gameObject.AddComponent<RectMask2D>();
                pickContent = UiKit.Rect(pickView, "Content", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
                pickContent.localScale = Vector3.one * PickScale;
                var grid = pickContent.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(200, 280);   // = CardTemplate
                grid.spacing = new Vector2(36, 30);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 5;
                grid.childAlignment = TextAnchor.UpperCenter;
                grid.padding = new RectOffset(0, 0, 20, 0);   // viên Energy nhô lên khỏi lá: không bị khung cuộn cắt mất
                var fit = pickContent.gameObject.AddComponent<ContentSizeFitter>();
                fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var scroll = pickView.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = pickView;
                scroll.content = pickContent;
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 40;
            }
            pickView.gameObject.SetActive(true);
            pickContent.anchoredPosition = Vector2.zero;   // về đầu danh sách
            return pickContent;
        }

        /// <summary>Nút Back ở dưới cùng, bên trái chỗ nút Leave (cùng cỡ).</summary>
        void AddBackButton(Action back)
        {
            var it = AddOption("Back", "", back, row: page.transform);
            var rt = (RectTransform)it.go.transform;
            var leave = (RectTransform)leaveButton.transform;
            rt.anchorMin = leave.anchorMin;
            rt.anchorMax = leave.anchorMax;
            rt.pivot = leave.pivot;
            rt.sizeDelta = leave.sizeDelta;
            rt.anchoredPosition = leave.anchoredPosition - new Vector2(leave.sizeDelta.x + 40f, 0);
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

        /// <summary>Hàng của Shop đang mở; giữ lại để dựng lại Shop sau khi đi chọn lá cần bỏ.</summary>
        class Stock
        {
            public CardData card;
            public EquipmentData gear;
            public int price;
            public bool sold;
        }

        readonly List<Stock> stock = new List<Stock>();
        bool removalUsed;   // dịch vụ bỏ lá: 1 lần mỗi lần ghé Shop

        public void OpenShop(Action close)
        {
            Begin("Shop", close, "shop");
            stock.Clear();
            removalUsed = false;
            foreach (var c in PickCards(shopCardCount))
                stock.Add(new Stock { card = c, price = priceByRarity[Mathf.Clamp((int)c.rarity - 1, 0, priceByRarity.Length - 1)] });
            foreach (var g in EquipmentLibrary.Pick(shopGearCount))
                stock.Add(new Stock { gear = g, price = g.price });
            ShowShop();
        }

        void ShowShop()
        {
            ClearItems();
            titleText.text = "Shop";
            hintText.text = "Click an item to buy it";
            foreach (var s in stock)
            {
                Action<Item> buy = it => { if (Buy(it)) s.sold = true; };
                if (s.card != null) AddCard(s.card, s.price, buy);
                else AddGear(s.gear, s.price, buy);
                if (s.sold) MarkSold(items[items.Count - 1]);
            }
            var remove = AddOption("Remove a card", removalUsed ? "Sold out" : $"{shopRemovePrice} Gold",
                () => PickDeckCard("Choose a card to remove", c =>
                {
                    if (!Pay(shopRemovePrice)) return;
                    RunState.Deck.Remove(c);
                    removalUsed = true;
                    ShowShop();
                }, ShowShop), shopRemovePrice, icon: UiArt.Icon("opt_remove"));
            if (removalUsed || RunState.Deck == null || RunState.Deck.Count <= minDeckSize) remove.button.interactable = false;
            ShowLeave("Leave");
            RefreshGold();
        }

        /// <summary>Mua món đang bày; false nếu không đủ Gold.</summary>
        bool Buy(Item it)
        {
            if (RunState.Gold < it.price)
            {
                hintText.text = "<color=#FF6060>Not enough gold</color>";
                return false;
            }
            RunState.Gold -= it.price;
            Sfx.Play(Sfx.Coins);
            MarkSold(it);
            RefreshGold();

            if (it.card != null)
            {
                RunState.AddCard(it.card.Clone());
                Sfx.Play(Sfx.CardPlay);
                hintText.text = $"{it.card.title} added to your deck";
            }
            else OpenChooser(it.gear, () => hintText.text = "Click an item to buy it");
            return true;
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
                var coin = it.priceText.GetComponent<IconLabel>();
                if (coin != null) coin.Remove();
                it.priceText.color = new Color(0.55f, 0.55f, 0.6f);
            }
        }

        // ───────────────────────── Rương ─────────────────────────

        public void OpenChest(string title, Action close)
        {
            Begin(title, close, "treasure");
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
            Sfx.Play(Sfx.ChestOpen);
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

            int gold = GameRng.Range(chestGoldMin, chestGoldMax + 1);
            RunState.EarnGold(gold);
            Sfx.Play(Sfx.Coins);
            RefreshGold();
            hintText.text = $"<color=#FFD24D>+{gold} Gold</color>";
            yield return new WaitForSeconds(0.8f);

            chestButton.gameObject.SetActive(false);
            if (GameRng.Value < chestGearChance)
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
                        RunState.AddCard(it.card.Clone());
                        Sfx.Play(Sfx.CardPlay);
                        Close();
                    });
            }
            ShowLeave("Skip");
        }

        // ───────────────────────── Thưởng sau trận ─────────────────────────

        /// <summary>Thắng trận: chọn 1 trong 3 lá để thêm vào bộ bài, hoặc Skip.</summary>
        public void OpenCardReward(Action close)
        {
            Begin("Card Reward", close, "reward");
            hintText.text = "Pick one card to add to your deck";
            foreach (var c in PickCards(chestCardChoices))
                AddCard(c, 0, it =>
                {
                    RunState.AddCard(it.card.Clone());
                    Sfx.Play(Sfx.CardPlay);
                    Close();
                });
            ShowLeave("Skip");
        }

        /// <summary>Đồ rơi trên màn thắng trận: bấm món đồ để chọn người mặc, Skip để bỏ.</summary>
        public void OpenLoot(EquipmentData item, Action close)
        {
            Begin("Loot", close, "loot");
            hintText.text = "Click the item to equip it";
            AddGear(item, 0, it =>
            {
                MarkSold(it);
                OpenChooser(it.gear, Close);
            });
            ShowLeave("Skip");
        }

        // ───────────────────────── Rest: Epiphany ─────────────────────────

        /// <summary>Rest Site: chọn 1 trong 3 — Epiphany (nâng cấp bài), Rest (hồi máu), Therapy (giảm Sanity).</summary>
        public void OpenRest(Action close)
        {
            Begin("Rest Site", close, "rest");
            RestMenu();
            ShowLeave("Leave");
        }

        void RestMenu()
        {
            ClearItems();
            titleText.text = "Rest Site";
            hintText.text = RestStatus();
            ShowParty();
            AddOption("Epiphany", "Awaken one card", () => OpenEpiphany(0, RestMenu), icon: UiArt.Icon("opt_epiphany"));
            AddOption("Rest", $"Heal {RunState.RestHealRatio:P0} max HP", () =>
            {
                RunState.RestHeal();
                Close();
            }, icon: UiArt.Icon("opt_rest"));
            AddOption("Therapy", $"All heroes -{RunState.TherapyRelief:P0} Sanity, -1 Scar", () =>
            {
                RunState.RelieveSanity(RunState.TherapyRelief);
                RunState.HealScars(1);
                Close();
            }, icon: UiArt.Icon("opt_therapy"));
        }

        /// <summary>Thanh Sanity 3 hero ngay dưới dòng trạng thái (Rest, Chapel).</summary>
        void ShowParty()
        {
            if (RunState.Sanity == null) return;
            partyChips.gameObject.SetActive(true);
            partyChips.Refresh();
        }

        /// <summary>Máu và Sanity hiện tại để người chơi cân nhắc.</summary>
        static string RestStatus()
        {
            string hp = RunState.PartyHp > 0 ? $"HP {RunState.PartyHp}/{RunState.PartyMaxHp}" : "HP full";
            if (RunState.Sanity == null) return hp;
            var parts = new List<string> { hp };
            for (int i = 0; i < RunState.Sanity.Length; i++) parts.Add(SanityLabel(i));
            return string.Join("  ·  ", parts);
        }

        static string SanityLabel(int i) =>
            $"{HeroInfo.Name((Hero)i)} {RunState.Sanity[i]:P0}{(RunState.Insane[i] ? " <color=#E080FF>INSANE</color>" : "")}" +
            (RunState.ScarCount(i) > 0 ? $" <color=#FF8A8A>{RunState.ScarCount(i)} Scar{(RunState.ScarCount(i) > 1 ? "s" : "")}</color>" : "");

        /// <summary>Nút lựa chọn = bản sao nút Leave, xếp trong hàng bài. Không đủ Gold thì nút mờ.</summary>
        /// <summary>icon: hình trên đầu nút (Resources/UI/Icons/opt_*, chân dung, đồng xu), null = chỉ có chữ.</summary>
        Item AddOption(string title, string desc, Action onClick, int price = 0, Transform row = null, Sprite icon = null)
        {
            var b = Instantiate(leaveButton, row != null ? row : cardRow);
            b.gameObject.SetActive(true); // nút Leave gốc thường đang bị Begin() ẩn, bản sao ẩn theo
            b.onClick.RemoveAllListeners();
            ((RectTransform)b.transform).sizeDelta = new Vector2(380f, 200f);
            var label = b.GetComponentInChildren<TMP_Text>();
            label.text = string.IsNullOrEmpty(desc) ? $"<b>{title}</b>" : $"<b>{title}</b>\n<size=65%>{desc}</size>";
            // chữ dài (Steal the offerings, Meditate...) tự co lại thay vì tràn ra khung
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = 16f;
            label.margin = new Vector4(16f, 6f, 16f, 6f);
            if (icon != null)
            {
                UiArt.Picture(UiKit.Rect(b.transform, "OptionIcon", new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(76, 76)), icon);
                var lt = label.rectTransform;
                lt.offsetMax = new Vector2(lt.offsetMax.x, -88f);
            }
            var it = new Item { go = b.gameObject, button = b };
            Add(it, _ => onClick());
            b.interactable = RunState.Gold >= price;
            return it;
        }

        bool Pay(int price)
        {
            if (RunState.Gold < price)
            {
                hintText.text = "<color=#FF6060>Not enough gold</color>";
                return false;
            }
            RunState.Gold -= price;
            Sfx.Play(Sfx.Coins);
            RefreshGold();
            return true;
        }

        /// <summary>Chọn 1 lá (mỗi tên hiện 1 lần), rồi chọn 1 trong tối đa 3 biến thể. Trả tiền khi chọn biến thể.
        /// meditate = false: lá chưa bừng tỉnh (Epiphany); true: lá đã bừng tỉnh, đổi sang biến thể khác (Meditation).</summary>
        void OpenEpiphany(int price, Action back, bool meditate = false)
        {
            var seen = new HashSet<string>();
            Func<CardData, bool> eligible = meditate ? CardLibrary.CanMeditate : CardLibrary.CanAwaken;
            var cards = RunState.Deck?.FindAll(c => eligible(c) && seen.Add(c.title));
            if (cards == null || cards.Count == 0)
            {
                // ở lại menu hiện tại để chọn cái khác
                hintText.text = meditate ? "<color=#FF6060>No awakened card to meditate on</color>"
                                         : "<color=#FF6060>No card can awaken right now</color>";
                return;
            }
            ClearItems();
            titleText.text = meditate ? "Meditation" : "Epiphany";
            hintText.text = meditate ? "Choose an awakened card to reshape" : "Choose a card to awaken";
            AddCardList(cards, it => ShowEpiphanyChoices(it.card, price, meditate, back), back);
        }

        // Biến thể đã tung cho từng lá trong lần ghé phòng này: Back rồi chọn lại cùng lá thì ra y như cũ (không tung lại để câu Divine)
        readonly Dictionary<string, List<CardData>> rolledForms = new Dictionary<string, List<CardData>>();

        void ShowEpiphanyChoices(CardData card, int price, bool meditate, Action backToMenu)
        {
            ClearItems();
            titleText.text = $"{(meditate ? "Meditation" : "Epiphany")}: {card.title}";
            hintText.text = "Choose one form";
            ConceptPopup.Request(ConceptPopup.Epiphany);
            string key = (meditate ? "M:" : "E:") + card.title;
            if (!rolledForms.TryGetValue(key, out var options))
                rolledForms[key] = options = meditate ? CardLibrary.Meditations(card, CardLibrary.DivineChance)
                                                      : CardLibrary.Epiphanies(card, CardLibrary.DivineChance);
            foreach (var v in options)
                AddCard(v, 0, it =>
                {
                    if (!Pay(price)) return;
                    RunState.Deck[RunState.Deck.IndexOf(card)] = it.card;
                    Close();
                });
            AddBackButton(() => OpenEpiphany(price, backToMenu, meditate));   // đổi ý: chọn lá khác
        }

        // ───────────────────────── Phòng "?": sự kiện tiêu tiền ─────────────────────────

        /// <summary>Phòng "?" ra Event: chọn ngẫu nhiên 1 trong 3 sự kiện.</summary>
        public void OpenEvent(Action close)
        {
            switch (GameRng.Range(0, 3))
            {
                case 0: OpenCoinFlip(close); break;
                case 1: OpenChapel(close); break;
                default: OpenSmith(close); break;
            }
        }

        // ── Kẻ Tung Xu ──

        void OpenCoinFlip(Action close)
        {
            Begin("The Coin Tosser", close, "event_coin");
            hintText.text = "A masked stranger spins a coin. \"Care to wager?\"";
            foreach (int bet in coinBets)
                AddOption($"Bet {bet} Gold", "Win: double it", () => { if (Pay(bet)) CallSide(bet, 0); }, bet, icon: UiArt.Icon("opt_bet"));
            ShowLeave("Leave");
        }

        /// <summary>Tiền đã đặt lên bàn: phải tung, không rời đi được.</summary>
        void CallSide(int pot, int doubles)
        {
            ClearItems();
            leaveButton.gameObject.SetActive(false);
            hintText.text = $"On the table: <color=#FFD24D>{pot} Gold</color>. Call it!";
            AddOption("Heads", "Sun", () => StartCoroutine(Flip(pot, doubles, true)), icon: CoinArt.Heads);
            AddOption("Tails", "Moon", () => StartCoroutine(Flip(pot, doubles, false)), icon: CoinArt.Tails);
        }

        IEnumerator Flip(int pot, int doubles, bool callHeads)
        {
            ClearItems();
            hintText.text = "";
            var coin = new GameObject("Coin", typeof(RectTransform), typeof(Image));
            coin.transform.SetParent(cardRow, false);
            ((RectTransform)coin.transform).sizeDelta = new Vector2(260f, 260f);
            var img = coin.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            items.Add(new Item { go = coin });   // ClearItems sẽ huỷ
            FitCardRow();

            var t = coin.transform;
            bool heads = GameRng.Value < 0.5f;
            int halfTurns = heads ? 12 : 13;   // số nửa vòng chẵn = dừng ở mặt Ngửa (mặt bắt đầu)
            const float duration = 1.4f;
            for (float k = 0; k < duration; k += Time.deltaTime)
            {
                float e = 1f - (1f - k / duration) * (1f - k / duration);   // quay chậm dần
                float angle = e * halfTurns * Mathf.PI;
                float toss = 1f + 0.35f * Mathf.Sin(k / duration * Mathf.PI); // tung lên gần màn hình rồi rơi xuống
                t.localScale = new Vector3(Mathf.Max(0.04f, Mathf.Abs(Mathf.Cos(angle))) * toss, toss, 1f);
                bool headsUp = Mathf.FloorToInt(angle / Mathf.PI + 0.5f) % 2 == 0;
                img.sprite = headsUp ? CoinArt.Heads : CoinArt.Tails;
                yield return null;
            }
            t.localScale = Vector3.one;
            img.sprite = heads ? CoinArt.Heads : CoinArt.Tails;
            hintText.text = heads ? "<b>HEADS</b> (Sun)" : "<b>TAILS</b> (Moon)";
            yield return new WaitForSeconds(0.7f);

            ClearItems();
            string side = heads ? "Heads" : "Tails";
            if (heads == callHeads)
            {
                pot *= 2;
                hintText.text = $"<color=#7CFC7C>{side}! The pot is now {pot} Gold.</color>";
                AddOption("Cash out", $"Take {pot} Gold", () =>
                {
                    RunState.EarnGold(pot);
                    RefreshGold();
                    Close();
                }, icon: UiArt.Icon("opt_cashout"));
                if (doubles < coinMaxDoubles)
                    AddOption("Double or nothing", $"Risk {pot} to win {pot * 2}", () => CallSide(pot, doubles + 1), icon: UiArt.Icon("opt_double"));
            }
            else
            {
                int h = GameRng.Range(0, HeroInfo.Count);
                RunState.RaiseSanity(h, coinLoseSanity);
                hintText.text = $"<color=#FF6060>{side}... You lose {pot} Gold. {HeroInfo.Name((Hero)h)} +{coinLoseSanity:P0} Sanity.</color>";
                ShowLeave("Leave");
            }
        }

        // ── Nhà Nguyện Đổ Nát ──

        void OpenChapel(Action close)
        {
            Begin("Ruined Chapel", close, "event_chapel");
            ChapelMenu();
            ShowLeave("Leave");
        }

        void ChapelMenu()
        {
            ClearItems();
            titleText.text = "Ruined Chapel";
            hintText.text = RestStatus();
            ShowParty();
            AddOption("Pray", $"{prayPrice} Gold: one hero -{prayRelief:P0} Sanity, remove all Scars",
                () => PickHero(h => RunState.Sanity[h] > 0f || RunState.ScarCount(h) > 0, h =>
                {
                    if (!Pay(prayPrice)) return;
                    RunState.RelieveSanity(prayRelief, h);
                    RunState.HealScars(RunState.MaxScars, h);
                    Close();
                }), prayPrice, icon: UiArt.Icon("opt_pray"));
            AddOption("Exorcism", $"{curePrice} Gold: cure one INSANE hero",
                () => PickHero(h => RunState.Insane[h], h =>
                {
                    if (!Pay(curePrice)) return;
                    RunState.CureInsane(h);
                    Close();
                }), curePrice, icon: UiArt.Icon("opt_exorcism"));
            AddOption("Steal the offerings", $"+{stealGold} Gold, all heroes +{stealSanity:P0} Sanity", () =>
            {
                RunState.EarnGold(stealGold);
                for (int h = 0; h < HeroInfo.Count; h++) RunState.RaiseSanity(h, stealSanity);
                Close();
            }, icon: UiArt.Icon("opt_steal"));
        }

        void PickHero(Func<int, bool> eligible, Action<int> onPick)
        {
            var heroes = new List<int>();
            if (RunState.Sanity != null)
                for (int h = 0; h < HeroInfo.Count; h++) if (eligible(h)) heroes.Add(h);
            if (heroes.Count == 0)
            {
                hintText.text = "<color=#FF6060>No hero needs this</color>";
                return;
            }
            ClearItems();
            hintText.text = "Choose a hero";
            ShowParty();
            foreach (int h in heroes) AddOption(HeroInfo.Name((Hero)h), SanityLabel(h), () => onPick(h), icon: ArtLibrary.Portrait((Hero)h));
            AddOption("Back", "", ChapelMenu);
        }

        // ── Thợ Rèn Ký Ức ──

        void OpenSmith(Action close)
        {
            Begin("Memory Smith", close, "event_smith");
            SmithMenu();
            ShowLeave("Leave");
        }

        void SmithMenu()
        {
            ClearItems();
            titleText.text = "Memory Smith";
            hintText.text = "\"Every card remembers what it could become.\"";
            AddOption("Awaken", $"{smithEpiphanyPrice} Gold: Epiphany one card",
                () => OpenEpiphany(smithEpiphanyPrice, SmithMenu), smithEpiphanyPrice, icon: UiArt.Icon("opt_awaken"));
            AddOption("Meditate", $"{smithMeditatePrice} Gold: re-awaken one awakened card",
                () => OpenEpiphany(smithMeditatePrice, SmithMenu, true), smithMeditatePrice, icon: UiArt.Icon("opt_meditate"));
            var forget = AddOption("Forget", $"{smithRemovePrice} Gold: remove one card", () => PickDeckCard("Choose a card to remove", c =>
            {
                if (!Pay(smithRemovePrice)) return;
                RunState.Deck.Remove(c);
                Close();
            }, SmithMenu), smithRemovePrice, icon: UiArt.Icon("opt_forget"));
            if (RunState.Deck == null || RunState.Deck.Count <= minDeckSize) forget.button.interactable = false;
            AddOption("Echo", $"{smithCopyPrice} Gold: duplicate one card", () => PickDeckCard("Choose a card to duplicate", c =>
            {
                if (!Pay(smithCopyPrice)) return;
                RunState.AddCard(c.Clone());
                Close();
            }, SmithMenu), smithCopyPrice, icon: UiArt.Icon("opt_echo"));
        }

        /// <summary>Hiện các lá trong deck (mỗi tên 1 lần), bấm để chọn; Back quay về back.</summary>
        void PickDeckCard(string hint, Action<CardData> onPick, Action back)
        {
            if (RunState.Deck == null) return;
            ClearItems();
            hintText.text = hint;
            var seen = new HashSet<string>();
            AddCardList(RunState.Deck.FindAll(c => !c.isDebuff && seen.Add(c.title)), it => onPick(it.card), back);
        }

        // ───────────────────────── Chọn người mặc ─────────────────────────

        /// <summary>Hiện 3 nhân vật kèm món đang mặc ở slot đó; bấm 1 người để mặc, món cũ bị bỏ.</summary>
        void OpenChooser(EquipmentData item, Action after)
        {
            chooser.SetActive(true);
            chooserBackdrop.Show("chooser");
            chooserTitle.text = $"Equip <color=#{ColorUtility.ToHtmlStringRGB(item.TierColor)}>{item.name}</color> on";
            chooserStats.text = $"{EquipmentData.SlotName(item.slot)}  ·  {item.Stats().Replace("\n", "  ·  ")}";
            GearSlotView.FitText(chooserStats);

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
                bool ok = item.CanEquip(hero);
                // Ô gợi ý của prefab rộng 440 > ruột khung cột (460 trừ viền ~20 mỗi bên): thu về 400, cao 2 dòng,
                // dòng 2 là chỉ số thay đổi; dài quá thì chữ tự co
                string delta = StatDelta(item, cur);
                var hint = col.hintText.rectTransform;
                hint.sizeDelta = new Vector2(400f, 70f);
                hint.anchoredPosition = new Vector2(hint.anchoredPosition.x, -200f);
                col.hintText.textWrappingMode = TextWrappingModes.Normal;
                col.hintText.enableAutoSizing = true;
                col.hintText.fontSizeMax = 28f;
                col.hintText.fontSizeMin = 14f;
                col.hintText.text = !ok ? $"<color=#FF9090>{HeroInfo.Name(item.only.Value)} only</color>"
                                  : (cur == null ? "Click to equip" : "Click to replace") + (delta.Length > 0 ? $"\n<size=85%>{delta}</size>" : "");
                col.button.interactable = ok;
                col.button.onClick.RemoveAllListeners();
                col.button.onClick.AddListener(() =>
                {
                    RunState.Equip(hero, item);
                    Sfx.Play(Sfx.Equip);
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

        /// <summary>Chỉ số thay đổi khi thay cur bằng next: "+1 Damage" xanh, "-2 Block" đỏ; rỗng nếu như nhau.</summary>
        internal static string StatDelta(EquipmentData next, EquipmentData cur)
        {
            var parts = new List<string>();
            void Add(float d, string text)
            {
                if (Mathf.Abs(d) < 0.0001f) return;
                parts.Add($"<color={(d > 0 ? "#7CFC7C" : "#FF7070")}>{(d > 0 ? "+" : "")}{text}</color>");
            }
            Add(next.damage - (cur?.damage ?? 0), $"{next.damage - (cur?.damage ?? 0)} Damage");
            Add(next.block - (cur?.block ?? 0), $"{next.block - (cur?.block ?? 0)} Block");
            Add(next.hp - (cur?.hp ?? 0), $"{next.hp - (cur?.hp ?? 0)} Max HP");
            float sr = next.sanityResist - (cur?.sanityResist ?? 0f);
            Add(sr, $"{sr * 100f:0}% Sanity Resist");
            return string.Join("  ", parts);
        }

        // ───────────────────────── Tiện ích ─────────────────────────

        static List<CardData> PickCards(int count) => CardLibrary.PickRewards(count);

        void AddCard(CardData c, int price, Action<Item> onClick, Transform row = null)
        {
            var v = Instantiate(cardTemplate, row != null ? row : cardRow);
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
                UiArt.AddIcon(it.priceText, "gold", 34);
            }
            it.button.onClick.AddListener(() => { if (!it.sold) onClick(it); });
            items.Add(it);
            FitCardRow();
        }
    }
}
