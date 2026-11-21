using UnityEngine;
using TMPro;

namespace Combat
{
    /// <summary>Chữ bay lên rồi mờ dần (số sát thương, +Block...).</summary>
    public class FloatingText : MonoBehaviour
    {
        TextMeshPro text;
        float life;
        const float Duration = 0.9f;

        public static void Spawn(Vector3 pos, string msg, Color color, float size = 4.5f)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = pos + new Vector3(Random.Range(-0.2f, 0.2f), 0, 0);
            var ft = go.AddComponent<FloatingText>();
            ft.text = ShapeFactory.MakeText(go.transform, "Text", msg, size, color, Vector3.zero, 200,
                new Vector2(5, 1), FontStyles.Bold);
            ft.text.outlineWidth = 0.2f;
            ft.text.outlineColor = Color.black;
        }

        void Update()
        {
            life += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 1.2f;
            var c = text.color;
            c.a = 1f - life / Duration;
            text.color = c;
            if (life >= Duration) Destroy(gameObject);
        }
    }
}
