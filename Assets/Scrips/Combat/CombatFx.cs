using System.Collections;
using DG.Tweening;
using UnityEngine;

namespace Combat
{
    /// <summary>
    /// Hiệu ứng ngắn kiểu Slay the Spire: vết chém khi trúng đòn, khiên khi có Block,
    /// vòng sáng khi Buff, hạt xanh khi hồi máu, nhún người khi niệm phép.
    /// Mỗi hiệu ứng tự tạo sprite tạm rồi tự huỷ.
    /// </summary>
    public static class CombatFx
    {
        const int Order = 60;   // nằm trên nhân vật/quái
        static readonly Color ShieldColor = new Color(0.45f, 0.72f, 1f);
        static readonly Color BuffColor = new Color(1f, 0.82f, 0.3f);
        static readonly Color HealColor = new Color(0.45f, 1f, 0.5f);

        /// <summary>Vết chém trắng lóe qua mục tiêu.</summary>
        public static void Slash(Vector3 at)
        {
            var sr = Make("FxSlash", ShapeFactory.Square, Color.white, new Vector2(0.1f, 2.2f), at);
            var t = sr.transform;
            t.rotation = Quaternion.Euler(0, 0, Random.Range(30f, 60f) * (Random.value < 0.5f ? 1 : -1));
            Vector3 full = t.localScale;
            t.localScale = new Vector3(full.x, 0f, 1f);
            DOTween.Sequence().SetLink(t.gameObject)
                .Append(t.DOScaleY(full.y, 0.08f).SetEase(Ease.OutQuad))
                .Append(sr.DOFade(0f, 0.18f))
                .Join(t.DOScaleX(full.x * 0.2f, 0.18f))
                .OnComplete(() => Object.Destroy(t.gameObject));
        }

        /// <summary>Khiên xanh bật ra trước người nhận Block rồi bay lên mờ dần.</summary>
        public static void Shield(Vector3 at)
        {
            var outer = Make("FxShield", ShapeFactory.Plate, ShieldColor, new Vector2(0.9f, 1.1f), at + new Vector3(0, 0.2f, 0));
            var inner = ShapeFactory.MakeSprite(outer.transform, "Inner", ShapeFactory.Plate,
                new Color(0.15f, 0.3f, 0.6f), new Vector2(0.62f, 0.8f), Vector3.zero, Order + 1);
            var t = outer.transform;
            t.localScale = Vector3.zero;
            DOTween.Sequence().SetLink(t.gameObject)
                .Append(t.DOScale(1.2f, 0.15f).SetEase(Ease.OutBack))
                .Append(t.DOScale(1f, 0.1f))
                .AppendInterval(0.3f)
                .Append(outer.DOFade(0f, 0.3f))
                .Join(inner.DOFade(0f, 0.3f))
                .Join(t.DOMoveY(t.position.y + 0.5f, 0.3f))
                .OnComplete(() => Object.Destroy(t.gameObject));
        }

        /// <summary>Vòng sáng vàng loang ra + mũi tên bay lên, thân hình nhún.</summary>
        public static void Buff(Vector3 at, Transform visual)
        {
            Ring(at, BuffColor);
            for (int i = 0; i < 3; i++)
            {
                var arrow = Make("FxArrow", ShapeFactory.Triangle, BuffColor, new Vector2(0.3f, 0.3f),
                    at + new Vector3((i - 1) * 0.45f, -0.3f, 0));
                var t = arrow.transform;
                DOTween.Sequence().SetLink(t.gameObject)
                    .AppendInterval(i * 0.06f)
                    .Append(t.DOMoveY(t.position.y + 1.2f, 0.55f).SetEase(Ease.OutQuad))
                    .Join(arrow.DOFade(0f, 0.55f).SetEase(Ease.InQuad))
                    .OnComplete(() => Object.Destroy(t.gameObject));
            }
            Cast(visual);
        }

        /// <summary>Hạt xanh lá bay lên quanh người được hồi máu.</summary>
        public static void Heal(Vector3 at)
        {
            Ring(at, HealColor);
            for (int i = 0; i < 8; i++)
            {
                var p = Make("FxHeal", ShapeFactory.Circle, HealColor, Vector2.one * Random.Range(0.12f, 0.22f),
                    at + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.8f, 0f), 0));
                var t = p.transform;
                DOTween.Sequence().SetLink(t.gameObject)
                    .AppendInterval(Random.Range(0f, 0.25f))
                    .Append(t.DOMoveY(t.position.y + Random.Range(0.9f, 1.4f), 0.7f).SetEase(Ease.OutSine))
                    .Join(p.DOFade(0f, 0.7f).SetEase(Ease.InQuad))
                    .OnComplete(() => Object.Destroy(t.gameObject));
            }
        }

        /// <summary>Nhún nhẹ thân hình (người dùng lá không tấn công).</summary>
        public static void Cast(Transform visual)
        {
            if (visual == null) return;
            visual.DOComplete(); // trả scale về gốc nếu đang nhún dở, tránh lệch dần
            visual.DOPunchScale(new Vector3(0.12f, 0.18f, 0f) * visual.localScale.x, 0.35f, 6, 0.6f).SetLink(visual.gameObject);
        }

        // ───────────── Animation nhân vật / quái ─────────────

        static readonly Color HitColor = new Color(1f, 0.35f, 0.35f);

        /// <summary>Bọc body trong "Rig" đặt ở chân rồi cho thở liên tục (co giãn neo theo chân).
        /// Rig riêng để không đụng scale của body (Cast/Hit đang punch trên body).</summary>
        public static Transform Idle(Transform body, float footY, float amount)
        {
            var rig = new GameObject("Rig").transform;
            rig.SetParent(body.parent, false);
            rig.localPosition = new Vector3(0, footY, 0);
            body.SetParent(rig, true);
            if (amount <= 0f) return rig; // không thở, nhưng vẫn cần rig cho hiệu ứng chết
            float dur = Random.Range(0.9f, 1.2f);
            rig.DOScale(new Vector3(1f - amount * 0.5f, 1f + amount, 1f), dur)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetDelay(Random.value * dur)
                .SetLink(rig.gameObject);
            return rig;
        }

        /// <summary>Lắc lư nghiêng qua lại quanh chân (rig neo ở chân), như đang nổi trên sóng.</summary>
        public static void Sway(Transform rig, float degrees, float period = 2.5f)
        {
            rig.localRotation = Quaternion.Euler(0, 0, -degrees);
            rig.DOLocalRotate(new Vector3(0, 0, degrees), period / 2f)
                .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetDelay(Random.value * period)
                .SetLink(rig.gameObject);
        }

        /// <summary>Lùi lấy đà → lao tới. Trả về đúng lúc chạm mục tiêu, phần dội về chạy tiếp ở nền.</summary>
        public static IEnumerator Lunge(Transform root, Vector3 home, Transform visual, Vector3 toward)
        {
            Vector3 dir = (toward - home).normalized;
            root.DOKill();
            visual.DOComplete();
            visual.DOPunchScale(new Vector3(0.12f, -0.1f, 0f) * visual.localScale.x, 0.3f, 1, 0f).SetLink(visual.gameObject);
            yield return root.DOMove(home - dir * 0.3f, 0.14f).SetEase(Ease.OutQuad).SetLink(root.gameObject).WaitForCompletion();
            yield return root.DOMove(home + dir * 0.7f, 0.07f).SetEase(Ease.InQuad).SetLink(root.gameObject).WaitForCompletion();
            root.DOMove(home, 0.25f).SetEase(Ease.OutQuad).SetLink(root.gameObject);
        }

        /// <summary>Bị đánh: giật lùi ra xa giữa sân, nháy đỏ, nghiêng và bẹp người.</summary>
        public static void Hit(Transform root, Vector3 home, SpriteRenderer body, Color baseColor)
        {
            float away = Mathf.Sign(home.x);   // đội bên trái bị đẩy sang trái, quái bên phải sang phải
            root.DOKill();
            root.position = home;
            root.DOPunchPosition(new Vector3(0.35f * away, 0, 0), 0.3f, 3, 0.4f).SetLink(root.gameObject);

            var v = body.transform;
            v.DOComplete();
            v.DOPunchRotation(new Vector3(0, 0, -10f * away), 0.3f, 3, 0.4f).SetLink(v.gameObject);
            v.DOPunchScale(new Vector3(0.1f, -0.1f, 0f) * v.localScale.x, 0.25f, 2, 0.5f).SetLink(v.gameObject);

            body.DOKill();
            body.color = HitColor;
            body.DOColor(baseColor, 0.3f).SetLink(body.gameObject);
        }

        /// <summary>Chết: nháy đỏ, giật mạnh rồi xẹp xuống chân và mờ dần.</summary>
        public static Tween Die(Transform root, Vector3 home, Transform rig, SpriteRenderer body)
        {
            root.DOKill();
            rig.DOKill();
            body.DOKill();
            root.position = home;
            body.color = HitColor;
            Shake(0.1f);
            return DOTween.Sequence().SetLink(root.gameObject)
                .Append(root.DOShakePosition(0.25f, new Vector3(0.15f, 0.05f, 0f), 30, 90, false, true))
                .Append(rig.DOScale(new Vector3(1.4f, 0f, 1f), 0.3f).SetEase(Ease.InQuad))
                .Join(body.DOFade(0f, 0.3f));
        }

        /// <summary>Tung Ultimate: lóe vòng sáng màu nhân vật, rung màn hình (giữ nguyên cỡ nhân vật).</summary>
        public static void Ultimate(Vector3 at, Color color)
        {
            Ring(at, color);
            Shake(0.25f);
        }

        static Material silhouette;   // vẽ sprite thành một mảng màu đặc (bóng sáng)

        /// <summary>Hồi phục khỏi INSANE: thân hình lóe sáng trắng-vàng 2 nhịp rồi tắt dần, kèm nhún người.</summary>
        public static void Recover(SpriteRenderer body)
        {
            if (body == null) return;
            if (silhouette == null)
            {
                var shader = Shader.Find("GUI/Text Shader");
                if (shader != null) silhouette = new Material(shader);
            }
            var glow = new GameObject("FxRecover").AddComponent<SpriteRenderer>();
            glow.transform.SetParent(body.transform, false);
            glow.sprite = body.sprite;
            glow.flipX = body.flipX;
            glow.sortingLayerID = body.sortingLayerID;
            glow.sortingOrder = body.sortingOrder + 1;
            if (silhouette != null) glow.material = silhouette; // không có shader thì chỉ là hình sáng mờ phủ lên
            glow.color = new Color(1f, 0.95f, 0.7f, 0f);

            DOTween.Sequence().SetLink(glow.gameObject)
                .Append(glow.DOFade(0.95f, 0.08f))
                .Append(glow.DOFade(0.25f, 0.12f))
                .Append(glow.DOFade(0.95f, 0.08f))
                .Append(glow.DOFade(0f, 0.6f).SetEase(Ease.InQuad))
                .OnComplete(() => Object.Destroy(glow.gameObject));
            Cast(body.transform);
        }

        /// <summary>Rung màn hình (camera trả về đúng chỗ cũ khi xong).</summary>
        public static void Shake(float strength)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var t = cam.transform;
            t.DOComplete();   // rung chồng lên nhau thì kết thúc cái cũ trước, tránh camera trôi
            t.DOShakePosition(0.25f, new Vector3(strength, strength, 0f), 20, 90, false, true).SetLink(t.gameObject);
        }

        static void Ring(Vector3 at, Color color)
        {
            var ring = Make("FxRing", ShapeFactory.Circle, new Color(color.r, color.g, color.b, 0.55f), Vector2.one * 0.6f, at);
            var t = ring.transform;
            DOTween.Sequence().SetLink(t.gameObject)
                .Append(t.DOScale(t.localScale * 4f, 0.45f).SetEase(Ease.OutCubic))
                .Join(ring.DOFade(0f, 0.45f))
                .OnComplete(() => Object.Destroy(t.gameObject));
        }

        static SpriteRenderer Make(string name, Sprite sprite, Color color, Vector2 size, Vector3 at) =>
            ShapeFactory.MakeSprite(null, name, sprite, color, size, at, Order);
    }
}
