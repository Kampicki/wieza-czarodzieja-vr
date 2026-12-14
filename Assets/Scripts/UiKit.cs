using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WizardTower
{
    /// <summary>
    /// Proceduralne sprite'y i pomocnicze funkcje do budowy UI w kodzie (bez plikow graficznych).
    /// </summary>
    public static class UiKit
    {
        public static Font Font, FontLight;

        static Sprite tri, rounded, roundedSmall, frame, circle, ring, glow, vignette, hgrad, vgrad;

        public static Sprite Rounded => rounded ? rounded : rounded = Make("Rounded", 64, 64, (x, y) => Fill(RoundSdf(x, y, 64, 64, 16f)), 18);
        public static Sprite Frame => frame ? frame : frame = Make("Frame", 64, 64, (x, y) =>
        {
            float d = RoundSdf(x, y, 64, 64, 16f);
            return Fill(d) * Mathf.Clamp01(0.5f + d + 2.6f);
        }, 18);
        public static Sprite Circle => circle ? circle : circle = Make("Circle", 128, 128, (x, y) => Fill(Dist(x, y, 128) - 62f), 0);
        public static Sprite Ring => ring ? ring : ring = Make("Ring", 128, 128, (x, y) => Mathf.Clamp01(5.5f - Mathf.Abs(Dist(x, y, 128) - 56f)), 0);
        public static Sprite Glow => glow ? glow : glow = Make("Glow", 128, 128, (x, y) =>
        {
            float t = Mathf.Clamp01(1f - Dist(x, y, 128) / 64f);
            return t * t * t;
        }, 0);
        public static Sprite Vignette => vignette ? vignette : vignette = Make("Vignette", 256, 256, (x, y) =>
        {
            float d = Dist(x, y, 256) / 128f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, d));
        }, 0);
        /// <summary>Gradient poziomy: lewa krawedz pelna, prawa przezroczysta.</summary>
        public static Sprite HGrad => hgrad ? hgrad : hgrad = Make("HGrad", 256, 4, (x, y) => Mathf.Pow(1f - x / 256f, 1.6f), 0);
        /// <summary>Gradient pionowy: dol pelny, gora przezroczysta.</summary>
        public static Sprite VGrad => vgrad ? vgrad : vgrad = Make("VGrad", 4, 256, (x, y) => Mathf.Pow(1f - y / 256f, 1.6f), 0);

        /// <summary>Trojkat wierzcholkiem w dol (znacznik wroga).</summary>
        public static Sprite Tri => tri ? tri : tri = Make("Tri", 64, 64, (x, y) =>
        {
            float e1 = Edge(x, y, 6f, 58f, 58f, 58f), e2 = Edge(x, y, 58f, 58f, 32f, 8f), e3 = Edge(x, y, 32f, 8f, 6f, 58f);
            return Mathf.Clamp01(Mathf.Min(e1, Mathf.Min(e2, e3)) + 0.5f);
        }, 0);

        static float Edge(float px, float py, float ax, float ay, float bx, float by)
        {
            float ex = bx - ax, ey = by - ay;
            return ((px - ax) * ey - (py - ay) * ex) / Mathf.Sqrt(ex * ex + ey * ey);
        }

        static float Fill(float sdf) => Mathf.Clamp01(0.5f - sdf);

        static float Dist(float x, float y, int size)
        {
            float c = size * 0.5f;
            return Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
        }

        static float RoundSdf(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - r - 1f);
            float qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - r - 1f);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static Sprite Make(string name, int w, int h, Func<float, float, float> alpha, int border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f)) * 255f));
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        // ------------------------------------------------------------------ budowanie

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = false, float ppuMul = 1f)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = ppuMul;
            }
            return img;
        }

        public static Text Txt(Transform parent, string name, string text, int size, Color color, TextAnchor anchor, bool light = false)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = light && FontLight ? FontLight : Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        public static T Shadowed<T>(this T g, float dist = 2f, float alpha = 0.6f) where T : Graphic
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectDistance = new Vector2(dist, -dist);
            s.effectColor = new Color(0f, 0f, 0f, alpha);
            return g;
        }

        public static T Outlined<T>(this T g, Color c, float dist = 2f) where T : Graphic
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectDistance = new Vector2(dist, -dist);
            o.effectColor = c;
            return g;
        }

        public static T Gradient<T>(this T g, Color top, Color bottom) where T : Graphic
        {
            var gr = g.gameObject.AddComponent<UIGradient>();
            gr.top = top;
            gr.bottom = bottom;
            return g;
        }

        public static readonly Color Gold = new Color(1f, 0.8f, 0.38f);
        public static readonly Color GoldLight = new Color(1f, 0.93f, 0.66f);
        public static readonly Color GoldDark = new Color(0.85f, 0.5f, 0.16f);
        public static readonly Color Parchment = new Color(0.95f, 0.92f, 0.85f);
        public static readonly Color PanelBg = new Color(0.07f, 0.055f, 0.09f, 0.82f);

        /// <summary>Panel z ciemnym tlem i zlota ramka.</summary>
        public static RectTransform Card(Transform parent, string name, Vector2 size, Vector2 pos, Vector2 anchor)
        {
            var bg = Img(parent, name, Rounded, PanelBg, true);
            bg.rectTransform.Place(anchor, pos, size);
            var fr = Img(bg.transform, "Frame", Frame, new Color(1f, 0.8f, 0.45f, 0.45f), true);
            fr.rectTransform.Stretch();
            return bg.rectTransform;
        }

        public static Button MakeButton(Transform parent, string label, UnityAction onClick, Vector2 size, bool primary = false, int fontSize = 30)
        {
            var root = Rect("Btn_" + label, parent);
            root.sizeDelta = size;

            var glowImg = Img(root, "Glow", Glow, new Color(1f, 0.7f, 0.3f, 0f));
            glowImg.rectTransform.Stretch(-26f);

            var bg = Img(root, "Bg", Rounded, primary ? Color.white : new Color(0.06f, 0.05f, 0.08f, 0.78f), true);
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;
            if (primary) bg.Gradient(new Color(1f, 0.82f, 0.42f), new Color(0.86f, 0.47f, 0.14f));

            var frameImg = Img(root, "Frame", Frame, new Color(1f, 0.85f, 0.5f, 0.35f), true);
            frameImg.rectTransform.Stretch();

            var txt = Txt(root, "Label", label, fontSize, Parchment, TextAnchor.MiddleCenter);
            txt.rectTransform.Stretch();
            if (!primary) txt.Shadowed(2f, 0.5f);

            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);

            var hover = root.gameObject.AddComponent<UIHover>();
            hover.frame = frameImg;
            hover.glow = glowImg;
            hover.label = txt;
            if (primary)
            {
                hover.labelNormal = new Color(0.22f, 0.1f, 0.03f);
                hover.labelHover = new Color(0.1f, 0.03f, 0f);
                hover.frameNormal = new Color(1f, 0.95f, 0.75f, 0.6f);
                hover.frameHover = new Color(1f, 1f, 0.9f, 1f);
            }
            txt.color = hover.labelNormal;
            return btn;
        }

        /// <summary>Suwak z etykieta i wartoscia.</summary>
        public static Slider MakeSlider(Transform parent, string label, float min, float max, float value,
            Func<float, string> fmt, Action<float> onChange, float width = 640f)
        {
            var root = Rect("Slider_" + label, parent);
            root.sizeDelta = new Vector2(width, 74f);

            var lab = Txt(root, "Label", label, 26, Parchment, TextAnchor.UpperLeft);
            lab.rectTransform.Place(new Vector2(0f, 1f), Vector2.zero, new Vector2(width * 0.6f, 32f));
            var val = Txt(root, "Value", fmt(value), 26, Gold, TextAnchor.UpperRight);
            val.rectTransform.Place(new Vector2(1f, 1f), Vector2.zero, new Vector2(width * 0.4f, 32f));

            var area = Rect("Track", root);
            area.Place(new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(width, 14f));
            var bg = Img(area, "Bg", Rounded, new Color(0f, 0f, 0f, 0.55f), true, 2.4f);
            bg.rectTransform.Stretch();

            var fillArea = Rect("FillArea", area);
            fillArea.Stretch();
            var fill = Img(fillArea, "Fill", Rounded, Gold, true, 2.4f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            fill.Gradient(GoldLight, GoldDark);

            var handleArea = Rect("HandleArea", area);
            handleArea.Stretch();
            var handle = Img(handleArea, "Handle", Circle, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(30f, 30f);
            handle.raycastTarget = true;
            handle.Shadowed(2f, 0.5f);

            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min;
            s.maxValue = max;
            s.value = value;
            s.onValueChanged.AddListener(v =>
            {
                val.text = fmt(v);
                onChange(v);
            });
            // klikniecie w tor tez przesuwa
            bg.raycastTarget = true;
            return s;
        }

        /// <summary>"Klawisz" - jasny kafelek z napisem (np. Q, LPM).</summary>
        public static RectTransform KeyCap(Transform parent, string key, Vector2 pos, Vector2 anchor, float h = 38f, int fontSize = 20)
        {
            float w = Mathf.Max(h, 18f + key.Length * fontSize * 0.62f);
            var bg = Img(parent, "Key_" + key, Rounded, new Color(0.96f, 0.91f, 0.8f), true, 2.2f);
            bg.rectTransform.Place(anchor, pos, new Vector2(w, h));
            bg.Shadowed(2f, 0.55f);
            var t = Txt(bg.transform, "K", key, fontSize, new Color(0.2f, 0.12f, 0.06f), TextAnchor.MiddleCenter);
            t.rectTransform.Stretch();
            return bg.rectTransform;
        }

        public static CanvasGroup Group(this RectTransform rt)
        {
            var g = rt.gameObject.GetComponent<CanvasGroup>();
            if (!g) g = rt.gameObject.AddComponent<CanvasGroup>();
            return g;
        }
    }
}
