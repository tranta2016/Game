using UnityEngine;

namespace GameUI
{
    /// <summary>Cài đặt lưu bằng PlayerPrefs. Fullscreen do Unity tự nhớ.</summary>
    public static class GameSettings
    {
        public static float Volume
        {
            get => PlayerPrefs.GetFloat("volume", 1f);
            set { PlayerPrefs.SetFloat("volume", value); AudioListener.volume = value; }
        }

        public static void Apply() => AudioListener.volume = Volume;

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
