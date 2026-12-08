using DG.Tweening;
using UnityEngine;

namespace GameAudio
{
    /// <summary>
    /// Nhạc nền lặp: Resources/Music/&lt;tên&gt;. Menu + Map dùng chung bản (không phát lại khi chuyển cảnh), Combat một bản.
    /// Đổi bản thì fade out/in. Âm lượng: Tổng (AudioListener) × Nhạc (GameSettings) × Base.
    /// </summary>
    public static class Music
    {
        public const string Menu = "menu", Combat = "combat";

        const float FadeTime = 0.8f;
        const float Base = 0.5f;   // nhạc nhỏ hơn SFX để không lấn tiếng đánh

        static AudioSource source;
        static string current;

        static float Volume => GameUI.GameSettings.Loudness(GameUI.GameSettings.MusicVolume) * Base;

        public static void Play(string key)
        {
            if (!Application.isPlaying || (source != null && key == current)) return;   // source chết (thoát Play Mode) thì phát lại dù current cũ
            var clip = Resources.Load<AudioClip>("Music/" + key);
            if (clip == null) return;
            current = key;
            if (source == null)
            {
                var go = new GameObject("Music");
                Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
            }
            source.DOKill();
            if (source.isPlaying) source.DOFade(0f, FadeTime).SetUpdate(true).OnComplete(() => Begin(clip));
            else Begin(clip);
        }

        static void Begin(AudioClip clip)
        {
            source.clip = clip;
            source.volume = 0f;
            source.Play();
            source.DOFade(Volume, FadeTime).SetUpdate(true);
        }

        /// <summary>Kéo slider Nhạc: áp ngay âm lượng mới.</summary>
        public static void Refresh()
        {
            if (source == null) return;
            source.DOKill(true);   // đang fade out thì xong luôn (sang bản mới), rồi bỏ fade in, đặt âm lượng mới
            source.DOKill();
            source.volume = Volume;
        }
    }
}
