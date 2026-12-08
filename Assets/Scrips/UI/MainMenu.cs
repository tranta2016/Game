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
            DungeonTheme.Skin(transform);
            AddBackground(GameArt.ArtLibrary.MenuBackground);
            continueButton.interactable = RunState.HasSave;
            continueButton.onClick.AddListener(Continue);
            newRunButton.onClick.AddListener(NewRun);
            settingsButton.onClick.AddListener(() => Show(settingsPage));
            quitButton.onClick.AddListener(GameSettings.Quit);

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

        /// <summary>Ảnh nền (ArtLibrary.menuBackground) phủ kín màn, giữ tỉ lệ, nằm dưới mọi nút.</summary>
        void AddBackground(Sprite s)
        {
            if (s == null) return;
            var go = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            go.transform.SetParent(GetComponentInChildren<Canvas>().transform, false);
            go.transform.SetAsFirstSibling();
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
