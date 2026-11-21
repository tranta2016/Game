using UnityEngine;

namespace Combat
{
    /// <summary>
    /// Giữ ảnh nền phủ kín khung camera (giữ tỉ lệ, cắt phần thừa).
    /// Canh lại mỗi khi tỉ lệ màn hình đổi, ví dụ Game view phóng to khi bật "Maximize on Play".
    /// </summary>
    public class BackgroundFit : MonoBehaviour
    {
        Camera cam;
        Vector2 native;
        float lastAspect = -1f, lastSize = -1f;

        public void Init(Camera camera, Sprite sprite)
        {
            cam = camera;
            native = sprite.bounds.size;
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
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            float k = Mathf.Max(w / native.x, h / native.y);
            // Bù scale của cha (Main Camera trong SampleScene có scale X 0.8) để ảnh không bị bóp méo
            var p = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(k / p.x, k / p.y, 1f);
        }
    }
}
