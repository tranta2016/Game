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
            DungeonTheme.Skin(transform);
            resumeButton.onClick.AddListener(Close);
            mainMenuButton.onClick.AddListener(ToMenu);
            quitButton.onClick.AddListener(GameSettings.Quit);
            page.SetActive(false);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (SceneManager.GetActiveScene().name == MenuScene) return;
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

        // Run vẫn giữ trong RunState; Continue vào lại RunState.ResumeScene
        void ToMenu()
        {
            Close();
            SceneManager.LoadScene(MenuScene);
        }
    }
}
