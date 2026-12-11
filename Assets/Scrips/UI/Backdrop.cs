using UnityEngine;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>
    /// Nền của một lớp phủ kín màn (panel phòng trên Map, chọn người mặc, tổng kết run...).
    /// Có ảnh Resources/UI/Rooms/&lt;room&gt;: ảnh phủ kín màn + lớp tối mỏng cho chữ dễ đọc.
    /// Chưa có ảnh: thế giới phía sau (Map / trận) mờ tối đi, nội dung nằm trong một khung panel đá ở giữa.
    /// </summary>
    public class Backdrop : MonoBehaviour
    {
        public static readonly Vector2 FrameSize = new Vector2(1840f, 1040f);
        static readonly Color Dim = new Color(DungeonTheme.Shadow.r, DungeonTheme.Shadow.g, DungeonTheme.Shadow.b, 0.78f);

        Image page, art, shade, frame;
        AspectRatioFitter fit;

        /// <summary>Gắn vào Image phủ kín màn có sẵn (Page của MapPanel...). Các lớp nền nằm dưới mọi con khác.</summary>
        public static Backdrop On(Image page)
        {
            var b = page.GetComponent<Backdrop>();
            if (b != null) return b;
            b = page.gameObject.AddComponent<Backdrop>();
            b.page = page;
            b.art = Layer(page.transform, "BackdropArt", Color.white);
            b.fit = b.art.gameObject.AddComponent<AspectRatioFitter>();
            b.fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;   // phủ kín màn, giữ tỉ lệ ảnh
            b.shade = Layer(page.transform, "BackdropShade", new Color(0f, 0f, 0f, 0.35f));
            b.frame = Layer(page.transform, "BackdropFrame", Color.white);
            var rt = b.frame.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = FrameSize;
            var skin = Resources.Load<Sprite>("UI/Skin/ui_panel");
            if (skin != null)
            {
                b.frame.sprite = skin;
                b.frame.type = Image.Type.Sliced;
                b.frame.pixelsPerUnitMultiplier = 2.5f;
            }
            else b.frame.color = DungeonTheme.StoneDark;
            b.art.transform.SetSiblingIndex(0);
            b.shade.transform.SetSiblingIndex(1);
            b.frame.transform.SetSiblingIndex(2);
            return b;
        }

        static Image Layer(Transform parent, string name, Color color)
        {
            var img = UiKit.Image(UiKit.Fill(parent, name), color);
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Đổi nền theo tên phòng; trả về true nếu có ảnh riêng.</summary>
        public bool Show(string room)
        {
            var s = string.IsNullOrEmpty(room) ? null : UiArt.Room(room);
            bool has = s != null;
            art.sprite = s;
            art.enabled = has;
            if (has) fit.aspectRatio = s.rect.width / s.rect.height;
            shade.enabled = has;
            frame.enabled = !has;
            // Image gốc vẫn bật để chặn click xuống Map; chỉ đổi màu
            page.sprite = null;
            page.color = has ? Color.black : Dim;
            return has;
        }
    }
}
