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
        }

        void Awake()
        {
            BuildVolumeSliders();   // trước Skin để slider mới được tô theo theme
            DungeonTheme.Skin(transform);
            resumeButton.onClick.AddListener(Close);
            mainMenuButton.onClick.AddListener(ToMenu);
            quitButton.onClick.AddListener(GameSettings.Quit);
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
            if (title != null) SetY(title, 300f);
            SetY(resumeButton, 170f);
            SetY(mainMenuButton, 80f);
            SetY(quitButton, -10f);
            VolumeSliders.Build(page.transform, label, slider, -100f);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (SceneManager.GetActiveScene().name == MenuScene) return;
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
