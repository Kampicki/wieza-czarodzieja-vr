using UnityEngine;

namespace WizardTower
{

    public class FloatingText : MonoBehaviour
    {
        TextMesh tm;
        Color col;
        float t;
        const float Life = 1.4f;

        public static void Spawn(Vector3 pos, string text, Color color, float height)
        {
            var go = new GameObject("FloatingText");
            go.transform.position = pos;
            var tm = TextUtil.Make(go.transform, text, height, color, TextAnchor.MiddleCenter);
            tm.transform.localPosition = Vector3.zero;
            var ft = go.AddComponent<FloatingText>();
            ft.tm = tm;
            ft.col = color;
            ft.Face();
        }

        void Face()
        {
            var cam = Camera.main;
            if (cam) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }

        void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 0.8f;
            Face();
            var c = col;
            c.a = Mathf.Clamp01((Life - t) / 0.5f);
            if (tm) tm.color = c;
            if (t > Life) Destroy(gameObject);
        }
    }

    public static class TextUtil
    {
        static Font font;

        public static Font Font
        {
            get
            {
                if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        /// <summary>Tworzy TextMesh o zadanej wysokosci linii (w metrach).</summary>
        public static TextMesh Make(Transform parent, string text, float lineHeight, Color color, TextAnchor anchor)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = 96;
            tm.characterSize = lineHeight * 10f / tm.fontSize;
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return tm;
        }
    }
}
