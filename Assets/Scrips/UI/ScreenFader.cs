using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>Mỗi lần vào scene mới, màn đen mờ dần trong 0.35 s (thời gian thật, chạy cả khi Pause). Tạo một lần lúc khởi động.</summary>
    public class ScreenFader : MonoBehaviour
    {
        const float Duration = 0.35f;
        Image black;
        float t = Duration;

        public static void Spawn()
        {
            var canvas = UiKit.Canvas("ScreenFader", 2000);
            DontDestroyOnLoad(canvas.gameObject);
            var f = canvas.gameObject.AddComponent<ScreenFader>();
            f.black = UiKit.Image(UiKit.Fill(canvas.transform, "Black"), Color.black);
            f.black.raycastTarget = false;
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            SceneManager.sceneLoaded += f.OnLoaded;
            f.t = 0f;
        }

        void OnLoaded(Scene s, LoadSceneMode mode) => t = 0f;

        void OnDestroy() => SceneManager.sceneLoaded -= OnLoaded;

        void Update()
        {
            if (t >= Duration) { if (black.enabled) black.enabled = false; return; }
            t += Time.unscaledDeltaTime;
            black.enabled = true;
            black.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / Duration));
        }
    }
}
