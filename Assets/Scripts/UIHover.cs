using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WizardTower
{
    /// <summary>Animacja przycisku: powiekszenie, podswietlenie ramki i dzwiek przy najechaniu.</summary>
    public class UIHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        public Graphic frame;
        public Graphic glow;
        public Text label;
        public Color frameNormal = new Color(1f, 0.85f, 0.5f, 0.35f);
        public Color frameHover = new Color(1f, 0.82f, 0.4f, 1f);
        public Color labelNormal = new Color(0.95f, 0.92f, 0.85f);
        public Color labelHover = new Color(1f, 0.86f, 0.45f);
        public float hoverScale = 1.05f;
        [Header("Pozycja menu")]
        public RectTransform slide;
        public float slideX;
        public Graphic marker;
        public RectTransform underline;

        bool hover;
        float k;

        public void OnPointerEnter(PointerEventData e)
        {
            hover = true;
            Sfx.Play(Sfx.Id.UiHover, Vector3.zero, 0.5f, 1f, 0f);
        }

        public void OnPointerExit(PointerEventData e) => hover = false;

        public void OnPointerDown(PointerEventData e) => Sfx.Play(Sfx.Id.UiClick, Vector3.zero, 0.7f, 1f, 0f);

        void OnDisable()
        {
            hover = false;
            k = 0f;
            Apply();
        }

        void Update()
        {
            k = Mathf.MoveTowards(k, hover ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            Apply();
        }

        void Apply()
        {
            float e = Mathf.SmoothStep(0f, 1f, k);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, hoverScale, e);
            if (slide) slide.anchoredPosition = new Vector2(slideX * e, 0f);
            if (marker)
            {
                var mc = marker.color;
                mc.a = e;
                marker.color = mc;
                marker.rectTransform.localScale = Vector3.one * (0.4f + 0.6f * e);
            }
            if (underline) underline.localScale = new Vector3(e, 1f, 1f);
            if (frame) frame.color = Color.Lerp(frameNormal, frameHover, e);
            if (label) label.color = Color.Lerp(labelNormal, labelHover, e);
            if (glow)
            {
                var c = glow.color;
                c.a = e * 0.55f;
                glow.color = c;
            }
        }
    }
}
