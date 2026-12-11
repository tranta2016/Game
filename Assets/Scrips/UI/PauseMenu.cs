using RunMap;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Tự tạo từ prefab Resources/UI/PauseMenu khi game chạy, sống qua mọi scene.
    /// Prefab chứa EventSystem duy nhất cho uGUI. Esc ở Map/Combat mở menu (timeScale = 0).
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public const string MenuScene = "MainMenu";
        public static bool IsOpen { get; private set; }
        static PauseMenu instance;

        /// <summary>Nút Pause trên HUD: mở / đóng như phím Esc.</summary>
        public static void Toggle()
        {
            if (instance == null || ConfirmDialog.IsOpen) return;
            if (IsOpen) instance.Close(); else instance.Open();
        }

        [SerializeField] GameObject page;
        [SerializeField] Button resumeButton;
        [SerializeField] Button mainMenuButton;
        [SerializeField] Button quitButton;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            IsOpen = false;
            GameSettings.Apply();
            var prefab = Resources.Load<PauseMenu>("UI/PauseMenu");
            if (prefab == null)
            {
                Debug.LogError("Thiếu prefab Resources/UI/PauseMenu");
                return;
            }
            DontDestroyOnLoad(Instantiate(prefab).gameObject);
            DungeonAtmosphere.Spawn();
            ScreenFader.Spawn();
        }

        void Awake()
        {
            instance = this;
            BuildFullscreen();
            BuildVolumeSliders();   // trước Skin để slider mới được tô theo theme
            DungeonTheme.Skin(transform);
            resumeButton.onClick.AddListener(Close);
            mainMenuButton.onClick.AddListener(() => ConfirmDialog.Show(
                "Return to the main menu?\n<size=75%>Your run is saved: Continue brings you back to this room.</size>", "Main Menu", ToMenu));
            quitButton.onClick.AddListener(() => ConfirmDialog.Show(
                "Quit the game?\n<size=75%>Your run is saved.</size>", "Quit", GameSettings.Quit));
            page.SetActive(false);
        }

        /// <summary>Nút dồn lên trên, 3 slider âm lượng bên dưới. Slider + nhãn mẫu lấy từ Settings của prefab MainMenu cho đồng bộ kiểu.</summary>
        void BuildVolumeSliders()
        {
            var settings = Resources.Load<GameObject>("UI/MainMenu")?.transform.Find("Canvas/SettingsPage");
            var label = settings?.Find("VolumeLabel")?.GetComponent<TMPro.TMP_Text>();
            var slider = settings?.Find("VolumeSlider")?.GetComponent<Slider>();
            if (label == null || slider == null)
            {
                Debug.LogWarning("PauseMenu: không tìm thấy slider mẫu trong prefab MainMenu, bỏ qua slider âm lượng");
                return;
            }
            void SetY(Component c, float y)
            {
                var rt = (RectTransform)c.transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            }
            var title = page.transform.Find("Title");
            if (title != null) SetY(title, 320f);
            SetY(resumeButton, 200f);
            if (fullscreenButton != null) SetY(fullscreenButton, 110f);
            SetY(mainMenuButton, 20f);
            SetY(quitButton, -70f);
            VolumeSliders.Build(page.transform, label, slider, -170f);
        }

        Button fullscreenButton;
        bool full;

        /// <summary>Nút Fullscreen (bản sao nút Resume) giữa Resume và Main Menu, như trong Settings của menu chính.</summary>
        void BuildFullscreen()
        {
            fullscreenButton = Instantiate(resumeButton, resumeButton.transform.parent);
            fullscreenButton.name = "Fullscreen";
            fullscreenButton.onClick.RemoveAllListeners();
            var label = fullscreenButton.GetComponentInChildren<TMP_Text>();
            full = Screen.fullScreen;   // Screen.fullScreen chỉ đổi ở frame sau: tự giữ trạng thái để hiện chữ
            label.text = $"Fullscreen: {(full ? "On" : "Off")}";
            fullscreenButton.onClick.AddListener(() =>
            {
                full = !full;
                Screen.fullScreen = full;
                label.text = $"Fullscreen: {(full ? "On" : "Off")}";
            });
        }

        void Update()
        {
            bool inMenu = SceneManager.GetActiveScene().name == MenuScene;
            if (RunState.Active && !IsOpen && !inMenu) RunState.Stats.seconds += Time.unscaledDeltaTime;   // thời gian chơi cho màn tổng kết

            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (ConfirmDialog.IsOpen) { ConfirmDialog.Cancel(); return; }
            if (inMenu || InfoPages.IsOpen || RunSummary.IsOpen) return;
            if (ConceptPopup.IsOpen) return;   // bảng giải thích đang dừng game, Close() sẽ chạy tiếp mất
            if (IsOpen) Close(); else Open();
        }

        void Open()
        {
            IsOpen = true;
            page.SetActive(true);
            Time.timeScale = 0f;
        }

        void Close()
        {
            IsOpen = false;
            page.SetActive(false);
            Time.timeScale = 1f;
        }

        // Continue ở main menu đọc lại file lưu (vào lại phòng đang dở với cùng seed)
        void ToMenu()
        {
            Close();
            SceneManager.LoadScene(MenuScene);
        }
    }
}
