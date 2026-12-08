using UnityEngine;

namespace GameUI
{
    /// <summary>Cài đặt lưu bằng PlayerPrefs. Fullscreen do Unity tự nhớ.</summary>
    public static class GameSettings
    {
        /// <summary>
        /// Vị trí slider (0..1, cái lưu và hiện %) → hệ số âm lượng. Tai nghe theo thang log nên tỉ lệ thẳng
        /// kéo xuống 20% vẫn còn to; bậc ba: 50% ≈ -18 dB, 20% ≈ -42 dB, 0 = tắt.
        /// </summary>
        public static float Loudness(float slider) => slider * slider * slider;

        /// <summary>Âm lượng tổng (AudioListener): nhân lên mọi âm thanh.</summary>
        public static float Volume
        {
            get => PlayerPrefs.GetFloat("volume", 1f);
            set { PlayerPrefs.SetFloat("volume", value); AudioListener.volume = Loudness(value); }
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

        /// <summary>Nhạc nền (GameAudio.Music).</summary>
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("volume_music", 1f);
            set { PlayerPrefs.SetFloat("volume_music", value); GameAudio.Music.Refresh(); }
        }

        public static void Apply() => AudioListener.volume = Loudness(Volume);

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
