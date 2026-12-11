using System;
using TMPro;
using UnityEngine;

namespace GameUI
{
    /// <summary>Hộp hỏi lại trước thao tác khó hoàn tác (Quit, về Main Menu, New Run đè save, bỏ món đồ). Trên mọi màn, kể cả Pause.</summary>
    public class ConfirmDialog : MonoBehaviour
    {
        static ConfirmDialog current;
        public static bool IsOpen => current != null;

        Action onYes, onNo;

        public static void Show(string message, string yesLabel, Action onYes, Action onNo = null)
        {
            if (current != null) Destroy(current.gameObject);
            var canvas = UiKit.Canvas("ConfirmDialog", 1100);   // trên Pause (1000)
            current = canvas.gameObject.AddComponent<ConfirmDialog>();
            current.onYes = onYes;
            current.onNo = onNo;

            UiKit.Image(UiKit.Fill(canvas.transform, "Dim"), new Color(0, 0, 0, 0.75f));   // chặn click xuống dưới
            var panel = UiKit.Rect(canvas.transform, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 380));
            UiKit.Image(panel, Color.gray);
            var text = UiKit.Text(UiKit.Fill(panel, "Message", new Vector4(70, 130, 70, 60)), message, 34);
            text.textWrappingMode = TextWrappingModes.Normal;
            UiKit.Button(panel, yesLabel, new Vector2(0.5f, 0), new Vector2(-150, 45), new Vector2(260, 70), () => current?.Finish(true));
            UiKit.Button(panel, "Cancel", new Vector2(0.5f, 0), new Vector2(150, 45), new Vector2(260, 70), () => current?.Finish(false));
            DungeonTheme.Skin(canvas.transform);
        }

        /// <summary>Đóng như bấm Cancel (Esc).</summary>
        public static void Cancel() => current?.Finish(false);

        void Finish(bool yes)
        {
            var cb = yes ? onYes : onNo;
            current = null;
            Destroy(gameObject);
            cb?.Invoke();
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }
    }
}
