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
            DungeonTheme.Skin(transform);
            continueButton.interactable = RunState.Active;
            continueButton.onClick.AddListener(() => SceneManager.LoadScene(RunState.ResumeScene ?? mapScene));
            newRunButton.onClick.AddListener(NewRun);
            settingsButton.onClick.AddListener(() => Show(settingsPage));
            quitButton.onClick.AddListener(GameSettings.Quit);

            volumeSlider.value = GameSettings.Volume;
            volumeSlider.onValueChanged.AddListener(v => GameSettings.Volume = v);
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

        void RefreshFullscreen() => fullscreenLabel.text = $"Fullscreen: {(full ? "On" : "Off")}";

        void Show(GameObject page)
        {
            mainPage.SetActive(page == mainPage);
            settingsPage.SetActive(page == settingsPage);
        }

        void NewRun()
        {
            RunState.Clear(); // Map tự sinh run mới khi chưa có run
            SceneManager.LoadScene(mapScene);
        }
    }
}
