using System;
using GameAudio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Dựng 4 hàng âm lượng (Tổng / Nhạc / Hiệu ứng / Giao diện) bằng cách nhân bản một nhãn + một slider mẫu,
    /// xếp dọc từ topY xuống. Dùng ở Settings (Main Menu) và Pause Menu. Gọi trước DungeonTheme.Skin để slider được tô.
    /// </summary>
    public static class VolumeSliders
    {
        const float RowGap = 85f;        // khoảng cách giữa các hàng
        const float LabelToSlider = 40f; // nhãn nằm trên slider

        static float lastPreview;

        /// <returns>Toạ độ y ngay dưới hàng cuối (để xếp tiếp các nút).</returns>
        public static float Build(Transform parent, TMP_Text labelTemplate, Slider sliderTemplate, float topY)
        {
            var rows = new (string name, Func<float> get, Action<float> set, string preview)[]
            {
                ("Master Volume", () => GameSettings.Volume, v => GameSettings.Volume = v, Sfx.BlockGain),
                ("Music", () => GameSettings.MusicVolume, v => GameSettings.MusicVolume = v, null),   // nhạc đang chạy là tiếng thử
                ("Effects", () => GameSettings.SfxVolume, v => GameSettings.SfxVolume = v, Sfx.BlockGain),
                ("Interface", () => GameSettings.UiVolume, v => GameSettings.UiVolume = v, Sfx.Click),
            };

            float y = topY;
            foreach (var row in rows)
            {
                var label = UnityEngine.Object.Instantiate(labelTemplate, parent);
                var slider = UnityEngine.Object.Instantiate(sliderTemplate, parent);
                label.name = row.name + " Label";
                slider.name = row.name + " Slider";
                label.gameObject.SetActive(true);
                slider.gameObject.SetActive(true);
                SetY(label.rectTransform, y);
                SetY((RectTransform)slider.transform, y - LabelToSlider);

                slider.onValueChanged.RemoveAllListeners();
                slider.minValue = 0f;
                slider.maxValue = 1f;
                slider.value = row.get();
                label.text = Text(row.name, slider.value);
                slider.onValueChanged.AddListener(v =>
                {
                    row.set(v);
                    label.text = Text(row.name, v);
                    Preview(row.preview);
                });
                y -= RowGap;
            }
            return y;
        }

        static string Text(string name, float v) => $"{name}  {Mathf.RoundToInt(v * 100f)}%";

        static void SetY(RectTransform rt, float y) => rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);

        /// <summary>Kéo slider thì phát thử tiếng tương ứng (thưa ra để không rè).</summary>
        static void Preview(string key)
        {
            if (key == null || Time.unscaledTime - lastPreview < 0.2f) return;
            lastPreview = Time.unscaledTime;
            Sfx.Play(key);
        }
    }
}
