using System.Collections.Generic;
using UnityEngine;

namespace GameAudio
{
    /// <summary>
    /// Phát hiệu ứng âm thanh. Mỗi sự kiện là một thư mục Resources/Sfx/&lt;tên&gt;/ có thể chứa nhiều biến thể,
    /// mỗi lần phát chọn ngẫu nhiên 1. Thiếu file thì im lặng. Âm lượng: Tổng (AudioListener) × Hiệu ứng hoặc Giao diện (GameSettings).
    /// Nguồn âm thanh: docs/CREDITS.md.
    /// </summary>
    public static class Sfx
    {
        public const string CardDraw = "card_draw", CardPlay = "card_play", Shuffle = "shuffle";
        public const string Slash = "slash", Hurt = "hurt", BlockHit = "block_hit", BlockHitMulti = "block_hit_multi", BlockGain = "block_gain";
        public const string Buff = "buff", Heal = "heal", Curse = "curse", Scream = "scream", EnemyDie = "enemy_die";
        public const string Insane = "insane", Recover = "recover", Ultimate = "ultimate", Epiphany = "epiphany";
        public const string TurnPlayer = "turn_player", TurnEnemy = "turn_enemy", Victory = "victory", Defeat = "defeat";
        public const string Click = "click", ChestOpen = "chest_open", Coins = "coins", Door = "door", Step = "step", Equip = "equip";

        /// <summary>Mọi sự kiện có âm thanh (test kiểm tra mỗi cái đều có file).</summary>
        public static readonly string[] All =
        {
            CardDraw, CardPlay, Shuffle, Slash, Hurt, BlockHit, BlockHitMulti, BlockGain, Buff, Heal, Curse, Scream, EnemyDie,
            Insane, Recover, Ultimate, Epiphany, TurnPlayer, TurnEnemy, Victory, Defeat,
            Click, ChestOpen, Coins, Door, Step, Equip,
        };

        const float MinGap = 0.04f;   // cùng một tiếng không phát chồng quá dày (đòn nhiều hit, đánh cả nhóm)

        static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        static AudioSource source;

        public static AudioClip[] Clips(string key)
        {
            if (!cache.TryGetValue(key, out var clips)) cache[key] = clips = Resources.LoadAll<AudioClip>("Sfx/" + key);
            return clips;
        }

        public static void Play(string key, float volume = 1f)
        {
            if (!Application.isPlaying) return;
            var clips = Clips(key);
            if (clips.Length == 0) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(key, out float t) && now - t < MinGap) return;
            lastPlayed[key] = now;
            if (source == null)
            {
                var go = new GameObject("Sfx");
                Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
            }
            volume *= GameUI.GameSettings.Loudness(key == Click ? GameUI.GameSettings.UiVolume : GameUI.GameSettings.SfxVolume);   // tổng nhân sẵn qua AudioListener
            // UnityEngine.Random (không phải GameRng) để âm thanh không làm lệch chuỗi random của trận
            source.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
        }
    }
}
