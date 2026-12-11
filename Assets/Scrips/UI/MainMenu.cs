using RunMap;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>Màn hình chính. Nằm trên prefab Resources/UI/MainMenu (đặt trong scene MainMenu).</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] string mapScene = "Map";

        [Header("Trang chính")]
        [SerializeField] GameObject mainPage;
        [SerializeField] Button continueButton;
        [SerializeField] Button newRunButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;

        [Header("Settings")]
        [SerializeField] GameObject settingsPage;
        [SerializeField] Slider volumeSlider;
        [SerializeField] Button fullscreenButton;
        [SerializeField] TMP_Text fullscreenLabel;
        [SerializeField] Button backButton;

        bool full;

        void Start()
        {
            Time.timeScale = 1f;
            GameAudio.Music.Play(GameAudio.Music.Menu);
            BuildVolumeSliders();   // trước Skin để slider mới được tô theo theme
            BuildExtraButtons();
            DungeonTheme.Skin(transform);
            AddBackground(GameArt.ArtLibrary.MenuBackground);
            AddLogoAndVersion();
            continueButton.interactable = RunState.HasSave;
            // TMP không ăn màu disabled của Button: tự làm mờ chữ
            continueButton.GetComponentInChildren<TMP_Text>().alpha = continueButton.interactable ? 1f : 0.4f;
            continueButton.onClick.AddListener(Continue);
            newRunButton.onClick.AddListener(() =>
            {
                if (RunState.HasSave) ConfirmDialog.Show("Start a new run?\n<size=75%>Your saved run will be lost.</size>", "New Run", NewRun);
                else NewRun();
            });
            settingsButton.onClick.AddListener(() => Show(settingsPage));
            quitButton.onClick.AddListener(() => ConfirmDialog.Show("Quit the game?", "Quit", GameSettings.Quit));

            // Screen.fullScreen chỉ đổi ở frame sau nên tự giữ trạng thái để hiện chữ
            full = Screen.fullScreen;
            RefreshFullscreen();
            fullscreenButton.onClick.AddListener(() =>
            {
                full = !full;
                Screen.fullScreen = full;
                RefreshFullscreen();
            });
            backButton.onClick.AddListener(() => Show(mainPage));

            Show(mainPage);
        }

        /// <summary>3 slider Tổng / Hiệu ứng / Giao diện nhân bản từ slider + nhãn "Volume" có sẵn; nút Fullscreen/Back dời xuống dưới.</summary>
        void BuildVolumeSliders()
        {
            var label = settingsPage.transform.Find("VolumeLabel").GetComponent<TMP_Text>();
            float bottom = VolumeSliders.Build(settingsPage.transform, label, volumeSlider, 190f);
            label.gameObject.SetActive(false);
            volumeSlider.gameObject.SetActive(false);
            var fs = (RectTransform)fullscreenButton.transform;
            var back = (RectTransform)backButton.transform;
            fs.anchoredPosition = new Vector2(fs.anchoredPosition.x, bottom - 40f);
            back.anchoredPosition = new Vector2(back.anchoredPosition.x, bottom - 140f);
        }

        // Ô trơn của phiến đá lớn bên trái menu_background.png, tỉ lệ 0..1 của ảnh (đo theo pixel 268..921 × 257..1226)
        static readonly Vector2 SlabMin = new(0.112f, 0.082f), SlabMax = new(0.385f, 0.808f);
        RectTransform slab;

        /// <summary>
        /// Nút How to Play và Credits (bản sao nút Settings) xen vào cột nút; cả cột nằm trong phiến đá, dưới logo.
        /// Thứ tự: Continue, New Run, How to Play, Settings, Credits, Quit.
        /// </summary>
        void BuildExtraButtons()
        {
            var how = Clone(settingsButton, "How to Play", InfoPages.ShowHowToPlay);
            var credits = Clone(settingsButton, "Credits", InfoPages.ShowCredits);
            slab = BuildSlab(GameArt.ArtLibrary.MenuBackground);
            var column = new Selectable[] { continueButton, newRunButton, how, settingsButton, credits, quitButton };
            for (int i = 0; i < column.Length; i++)
            {
                var rt = (RectTransform)column[i].transform;
                rt.SetParent(slab, false);
                rt.anchoredPosition = new Vector2(0f, 135f - i * 88f);
            }
        }

        /// <summary>Khung trùng khít ảnh nền (cùng EnvelopeParent như AddBackground) để phiến đá bám đúng ảnh ở mọi tỉ lệ màn.</summary>
        RectTransform BuildSlab(Sprite bg)
        {
            if (bg == null) return UiKit.Rect(mainPage.transform, "Slab", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(528, 784));
            var frame = UiKit.Fill(mainPage.transform, "BackgroundFrame");
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bg.rect.width / bg.rect.height;
            var rt = UiKit.Fill(frame, "Slab");
            rt.anchorMin = SlabMin;
            rt.anchorMax = SlabMax;
            return rt;
        }

        static Button Clone(Button source, string label, UnityEngine.Events.UnityAction onClick)
        {
            var b = Instantiate(source, source.transform.parent);
            b.name = label;
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(onClick);
            b.GetComponentInChildren<TMP_Text>().text = label;
            return b;
        }

        /// <summary>Có Resources/UI/logo_deepward thì thay chữ tiêu đề bằng logo ở đầu phiến đá, trên cột nút. Dòng phiên bản góc dưới phải.</summary>
        void AddLogoAndVersion()
        {
            var title = mainPage.transform.Find("Title");
            var logo = UiArt.Logo;
            if (title != null && logo != null)
            {
                var rt = UiKit.Rect(slab, "LogoArt", new Vector2(0.5f, 0.5f), new Vector2(0f, 275f), new Vector2(480, 140));
                UiArt.Picture(rt, logo);
                title.gameObject.SetActive(false);
            }
            var canvas = GetComponentInChildren<Canvas>().transform;
            var v = UiKit.Text(UiKit.Rect(canvas, "Version", new Vector2(1, 0), new Vector2(-30, 20), new Vector2(700, 40)),
                $"v{Application.version}  ·  Final-term project", 24, FontStyles.Normal, TextAlignmentOptions.Right);
            v.color = new Color(DungeonTheme.Parchment.r, DungeonTheme.Parchment.g, DungeonTheme.Parchment.b, 0.5f);
        }

        /// <summary>
        /// Ảnh nền (ArtLibrary.menuBackground) phủ kín màn, giữ tỉ lệ, nằm dưới mọi nút.
        /// Đặt ngay trên lớp "Background" màu đặc của prefab: đặt dưới cùng thì bị lớp đó che mất.
        /// </summary>
        void AddBackground(Sprite s)
        {
            if (s == null) return;
            var canvas = GetComponentInChildren<Canvas>().transform;
            var plate = canvas.Find("Background");
            var go = new GameObject("BackgroundArt", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            go.transform.SetParent(canvas, false);
            go.transform.SetSiblingIndex(plate != null ? plate.GetSiblingIndex() + 1 : 0);
            var img = go.GetComponent<Image>();
            img.sprite = s;
            img.raycastTarget = false;
            var fit = go.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = s.rect.width / s.rect.height;
        }

        void RefreshFullscreen() => fullscreenLabel.text = $"Fullscreen: {(full ? "On" : "Off")}";

        void Show(GameObject page)
        {
            mainPage.SetActive(page == mainPage);
            settingsPage.SetActive(page == settingsPage);
        }

        // Luôn đọc lại file (kể cả khi run còn trong bộ nhớ) để thoát ra giữa phòng không đánh lại được với random mới
        void Continue()
        {
            if (RunState.Load()) SceneManager.LoadScene(mapScene);
            else continueButton.interactable = false;
        }

        internal void NewRun()
        {
            RunState.Clear(); // Map tự sinh run mới khi chưa có run
            RunState.DeleteSave();
            SceneManager.LoadScene(mapScene);
        }
    }
}
