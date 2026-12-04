using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameUI
{
    /// <summary>Hover: nút nhích to nhẹ; bấm: nảy. Chạy cả khi pause (timeScale = 0).</summary>
    public class DungeonButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        Selectable sel;

        void Awake() => sel = GetComponent<Selectable>();

        bool Active => sel == null || sel.IsInteractable();

        public void OnPointerEnter(PointerEventData _)
        {
            if (Active) Scale(1.05f);
        }

        public void OnPointerExit(PointerEventData _) => Scale(1f);

        public void OnPointerDown(PointerEventData _)
        {
            if (!Active) return;
            GameAudio.Sfx.Play(GameAudio.Sfx.Click);
            transform.DOKill(true);
            transform.DOPunchScale(Vector3.one * -0.06f, 0.18f, 6, 0.5f).SetUpdate(true);
        }

        void Scale(float s)
        {
            transform.DOKill();
            transform.DOScale(s, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true);
        }

        void OnDisable()
        {
            transform.DOKill();
            transform.localScale = Vector3.one;
        }
    }
}
