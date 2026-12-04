using UnityEngine;

namespace Combat
{
    /// <summary>
    /// Giữ ảnh nền phủ kín khung camera (giữ tỉ lệ, cắt phần thừa).
    /// Canh lại mỗi khi tỉ lệ màn hình đổi, ví dụ Game view phóng to khi bật "Maximize on Play".
    /// Có neo: điểm imagePoint (0..1 trên ảnh, gốc dưới-trái) luôn nằm đúng worldPoint (toạ độ so với camera),
    /// ảnh tự phóng to vừa đủ để vẫn phủ kín màn hình. Dùng để đặt chân nhân vật lên đúng mặt sàn vẽ trong ảnh.
    /// </summary>
    public class BackgroundFit : MonoBehaviour
    {
        Camera cam;
        Vector2 native;
        Vector2? imagePoint;
        Vector2 worldPoint;
        float lastAspect = -1f, lastSize = -1f;

        public void Init(Camera camera, Sprite sprite, Vector2? anchorOnImage = null, Vector2 anchorInWorld = default)
        {
            cam = camera;
            native = sprite.bounds.size;
            imagePoint = anchorOnImage;
            worldPoint = anchorInWorld;
            Fit();
        }

        void LateUpdate()
        {
            if (cam != null && (!Mathf.Approximately(cam.aspect, lastAspect) || !Mathf.Approximately(cam.orthographicSize, lastSize)))
                Fit();
        }

        void Fit()
        {
            if (cam == null || native.x <= 0f || native.y <= 0f) return;
            lastAspect = cam.aspect;
            lastSize = cam.orthographicSize;
            float hh = cam.orthographicSize, hw = hh * cam.aspect;   // nửa chiều cao / rộng khung nhìn
            float k = Mathf.Max(2f * hw / native.x, 2f * hh / native.y);
            Vector2 offset = Vector2.zero;
            if (imagePoint is Vector2 uv)
            {
                Vector2 w = worldPoint;
                // Mỗi mép ảnh phải vượt ra ngoài mép màn hình tương ứng khi điểm neo bị ghim cố định
                k = Mathf.Max(k,
                    (hh - w.y) / ((1f - uv.y) * native.y), (hh + w.y) / (uv.y * native.y),
                    (hw - w.x) / ((1f - uv.x) * native.x), (hw + w.x) / (uv.x * native.x));
                offset = new Vector2(w.x - (uv.x - 0.5f) * native.x * k, w.y - (uv.y - 0.5f) * native.y * k);
            }
            // Bù scale của cha (Main Camera trong SampleScene có scale X 0.8) để ảnh không bị bóp méo
            var p = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(k / p.x, k / p.y, 1f);
            transform.localPosition = new Vector3(offset.x / p.x, offset.y / p.y, transform.localPosition.z);
        }
    }
}
