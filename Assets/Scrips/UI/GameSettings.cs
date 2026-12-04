using UnityEngine;

namespace GameUI
{
    /// <summary>Cài đặt lưu bằng PlayerPrefs. Fullscreen do Unity tự nhớ.</summary>
    public static class GameSettings
    {
        /// <summary>Âm lượng tổng (AudioListener): nhân lên mọi âm thanh.</summary>
        public static float Volume
        {
            get => PlayerPrefs.GetFloat("volume", 1f);
            set { PlayerPrefs.SetFloat("volume", value); AudioListener.volume = value; }
        }

        /// <summary>Hiệu ứng trong trận / map (GameAudio.Sfx, trừ tiếng bấm nút).</summary>
        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat("volume_sfx", 1f);
            set => PlayerPrefs.SetFloat("volume_sfx", value);
        }

        /// <summary>Tiếng giao diện (bấm nút).</summary>
        public static float UiVolume
        {
            get => PlayerPrefs.GetFloat("volume_ui", 1f);
            set => PlayerPrefs.SetFloat("volume_ui", value);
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
