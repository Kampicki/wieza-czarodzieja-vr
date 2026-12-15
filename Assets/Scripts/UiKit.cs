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
        /// <summary>Cinzel - naglowki i przyciski. Cinzel Decorative - tytul gry.</summary>
        public static Font FontDisplay, FontTitle;

        public static Text Display(this Text t) { if (FontDisplay) t.font = FontDisplay; return t; }
        public static Text TitleFont(this Text t) { if (FontTitle) t.font = FontTitle; return t; }

        // ------------------------------------------------------------------ ikony (wielokaty rasteryzowane w kodzie)

        static readonly System.Collections.Generic.Dictionary<string, Sprite> polyCache = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>Wypelniony wielokat w przestrzeni 0..128 (y w gore), wygladzony 3x3 probkami.</summary>
        public static Sprite Poly(string key, Vector2[] pts)
        {
            if (polyCache.TryGetValue(key, out var sp) && sp) return sp;
            sp = Make("Poly_" + key, 128, 128, (x, y) =>
            {
                int inside = 0;
                for (int sy = 0; sy < 3; sy++)
                for (int sx = 0; sx < 3; sx++)
                {
                    float px = x - 0.5f + (sx + 0.5f) / 3f, py = y - 0.5f + (sy + 0.5f) / 3f;
                    bool c = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                        if ((pts[i].y > py) != (pts[j].y > py) &&
                            px < (pts[j].x - pts[i].x) * (py - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x) c = !c;
                    if (c) inside++;
                }
                return inside / 9f;
            }, 0);
            polyCache[key] = sp;
            return sp;
        }

        static Vector2[] Star(int points, float r1, float r2, float rot = 90f)
        {
            var p = new Vector2[points * 2];
            for (int i = 0; i < p.Length; i++)
            {
                float a = (rot + i * 180f / points) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? r1 : r2;
                p[i] = new Vector2(64f + Mathf.Cos(a) * r, 64f + Mathf.Sin(a) * r);
            }
            return p;
        }

        static Vector2[] Drop()
        {
            var list = new System.Collections.Generic.List<Vector2> { new Vector2(64f, 124f) };
            for (int i = 0; i <= 24; i++)
            {
                float a = Mathf.Lerp(30f, -210f, i / 24f) * Mathf.Deg2Rad;
                list.Add(new Vector2(64f + Mathf.Cos(a) * 42f, 50f + Mathf.Sin(a) * 42f));
            }
            return list.ToArray();
        }

        static readonly Vector2[] FlamePts =
        {
            new Vector2(64, 124), new Vector2(74, 104), new Vector2(92, 84), new Vector2(104, 60), new Vector2(100, 34),
            new Vector2(86, 14), new Vector2(64, 4), new Vector2(42, 14), new Vector2(28, 34), new Vector2(24, 58),
            new Vector2(36, 80), new Vector2(46, 70), new Vector2(50, 96)
        };
        static readonly Vector2[] BoltPts =
        {
            new Vector2(74, 124), new Vector2(28, 58), new Vector2(58, 58), new Vector2(42, 4),
            new Vector2(100, 74), new Vector2(68, 74), new Vector2(90, 124)
        };
        static readonly Vector2[] ShieldPts =
        {
            new Vector2(16, 112), new Vector2(64, 124), new Vector2(112, 112), new Vector2(108, 60),
            new Vector2(92, 30), new Vector2(64, 6), new Vector2(36, 30), new Vector2(20, 60)
        };
        static readonly Vector2[] ArrowPts =
        {
            new Vector2(64, 124), new Vector2(92, 88), new Vector2(71, 88), new Vector2(71, 34), new Vector2(88, 10), new Vector2(64, 24),
            new Vector2(40, 10), new Vector2(57, 34), new Vector2(57, 88), new Vector2(36, 88)
        };

        static readonly Vector2[] ChevronPts =
        {
            new Vector2(64, 116), new Vector2(108, 76), new Vector2(92, 60), new Vector2(64, 86), new Vector2(36, 60), new Vector2(20, 76)
        };

        static readonly Vector2[] HammerHeadPts =
        {
            new Vector2(14, 104), new Vector2(114, 104), new Vector2(114, 66), new Vector2(14, 66)
        };

        /// <summary>Ikona ulepszenia zlozona z prostych ksztaltow.</summary>
        public static RectTransform Icon(Transform parent, UpgradeType t, float size, Color col) => Emblem(parent, t.ToString(), size, col);

        /// <summary>Herb postaci (Hunter / Elf / Dwarf).</summary>
        public static RectTransform HeroIcon(Transform parent, HeroId h, float size, Color col) => Emblem(parent, h.ToString(), size, col);

        /// <summary>
        /// Okragla ikona: poswiata, ciemny krazek, kolorowy pierscien i znak w srodku.
        /// kind = nazwa ulepszenia (UpgradeType), "Repair" albo postac (HeroId).
        /// </summary>
        public static RectTransform Emblem(Transform parent, string kind, float size, Color col)
        {
            var root = Rect("Icon_" + kind, parent);
            root.sizeDelta = new Vector2(size, size);
            var halo = Img(root, "Halo", Glow, new Color(col.r, col.g, col.b, 0.55f));
            halo.rectTransform.Stretch(-size * 0.35f);
            var disc = Img(root, "Disc", Circle, new Color(0.05f, 0.04f, 0.07f, 0.9f));
            disc.rectTransform.Stretch();
            var ring = Img(root, "Ring", Ring, new Color(col.r, col.g, col.b, 0.9f));
            ring.rectTransform.Stretch(-2f);
            Color light = Color.Lerp(col, Color.white, 0.35f);

            Image Shape(Sprite s, float scale, Vector2 off, Color c, float rot = 0f)
            {
                var im = Img(root, "S", s, Color.white);
                im.rectTransform.Place(new Vector2(0.5f, 0.5f), off * size, Vector2.one * size * scale);
                im.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
                im.Gradient(Color.Lerp(c, Color.white, 0.3f), c * 0.85f);
                return im;
            }
            Text Glyph(string g, float scale, Vector2 off, Color c)
            {
                var tx = Txt(root, "G", g, Mathf.RoundToInt(size * scale), c, TextAnchor.MiddleCenter);
                tx.rectTransform.Place(new Vector2(0.5f, 0.5f), off * size, Vector2.one * size);
                return tx;
            }

            switch (kind)
            {
                case nameof(UpgradeType.Damage): Shape(Poly("spark", Star(4, 60f, 15f)), 0.7f, Vector2.zero, light); break;
                case nameof(UpgradeType.Radius): Shape(Poly("burst", Star(8, 60f, 28f, 0f)), 0.68f, Vector2.zero, light); break;
                case nameof(UpgradeType.ChargeSpeed):
                    Shape(Poly("chev", ChevronPts), 0.55f, new Vector2(0f, 0.1f), light);
                    Shape(Poly("chev", ChevronPts), 0.55f, new Vector2(0f, -0.12f), col);
                    break;
                case nameof(UpgradeType.Pierce):
                    Shape(Poly("arrow", ArrowPts), 0.7f, Vector2.zero, light);
                    break;
                case nameof(UpgradeType.Headshot):
                    Shape(Circle, 0.64f, Vector2.zero, light);
                    Shape(Circle, 0.48f, Vector2.zero, new Color(0.06f, 0.05f, 0.08f));
                    Shape(Circle, 0.32f, Vector2.zero, light);
                    Shape(Circle, 0.14f, Vector2.zero, col);
                    break;
                case nameof(UpgradeType.Walls): Shape(Poly("shield", ShieldPts), 0.58f, Vector2.zero, light); break;
                case nameof(UpgradeType.Multishot):
                    for (int i = -1; i <= 1; i++)
                        Shape(Circle, 0.2f, new Vector2(i * 0.2f, 0.12f - Mathf.Abs(i) * 0.12f), i == 0 ? light : col);
                    break;
                case nameof(UpgradeType.Chain): Shape(Poly("bolt", BoltPts), 0.62f, Vector2.zero, light); break;
                case nameof(UpgradeType.Burn):
                    Shape(Poly("flame", FlamePts), 0.62f, Vector2.zero, col);
                    Shape(Poly("flame", FlamePts), 0.32f, new Vector2(0f, -0.1f), new Color(1f, 0.85f, 0.4f));
                    break;
                case nameof(UpgradeType.Frost):
                    for (int i = 0; i < 3; i++) Shape(Rounded, 0.09f, Vector2.zero, light, i * 60f).rectTransform.sizeDelta = new Vector2(size * 0.08f, size * 0.62f);
                    Shape(Circle, 0.16f, Vector2.zero, Color.white);
                    break;
                case nameof(UpgradeType.Meteor):
                    var tail = Shape(HGrad, 0.5f, new Vector2(-0.12f, 0.12f), col, -45f + 180f);
                    tail.rectTransform.sizeDelta = new Vector2(size * 0.55f, size * 0.2f);
                    Shape(Circle, 0.3f, new Vector2(0.1f, -0.1f), light);
                    break;
                case nameof(UpgradeType.Crit):
                    Shape(Ring, 0.5f, Vector2.zero, light);
                    for (int i = 0; i < 4; i++)
                    {
                        var d = Quaternion.Euler(0f, 0f, i * 90f) * Vector3.up;
                        var tick = Shape(null, 0.1f, (Vector2)(d * 0.25f), light, i * 90f);
                        tick.rectTransform.sizeDelta = new Vector2(size * 0.05f, size * 0.16f);
                    }
                    Shape(Circle, 0.08f, Vector2.zero, Color.white);
                    break;
                case nameof(UpgradeType.Leech): Glyph("♥", 0.55f, new Vector2(0f, -0.02f), light); break;
                case nameof(UpgradeType.Spirit):
                    Shape(Poly("flame", FlamePts), 0.64f, Vector2.zero, light);
                    Shape(Circle, 0.08f, new Vector2(-0.08f, -0.06f), new Color(0.15f, 0.05f, 0f));
                    Shape(Circle, 0.08f, new Vector2(0.08f, -0.06f), new Color(0.15f, 0.05f, 0f));
                    break;

                // naprawa wiezy: tarcza z plusem
                case "Repair":
                    Shape(Poly("shield", ShieldPts), 0.6f, Vector2.zero, light);
                    Shape(null, 0.1f, new Vector2(0f, 0.02f), new Color(0.08f, 0.2f, 0.1f)).rectTransform.sizeDelta = new Vector2(size * 0.09f, size * 0.32f);
                    Shape(null, 0.1f, new Vector2(0f, 0.02f), new Color(0.08f, 0.2f, 0.1f)).rectTransform.sizeDelta = new Vector2(size * 0.32f, size * 0.09f);
                    break;

                // postacie
                case nameof(HeroId.Hunter):   // strzala na ukos
                    Shape(Poly("arrow", ArrowPts), 0.74f, Vector2.zero, light, -45f);
                    break;
                case nameof(HeroId.Elf):      // lisc z zylka
                    var leaf = Shape(Poly("drop", Drop()), 0.7f, Vector2.zero, light, -35f);
                    leaf.rectTransform.sizeDelta = new Vector2(size * 0.44f, size * 0.7f);
                    Shape(null, 0.1f, new Vector2(0.01f, 0f), new Color(0.1f, 0.3f, 0.15f, 0.8f), -35f).rectTransform.sizeDelta = new Vector2(size * 0.03f, size * 0.46f);
                    break;
                case nameof(HeroId.Dwarf):    // mlot
                    Shape(Rounded, 0.1f, new Vector2(0f, -0.06f), col).rectTransform.sizeDelta = new Vector2(size * 0.1f, size * 0.56f);
                    Shape(Poly("hammer", HammerHeadPts), 0.66f, new Vector2(0f, 0.02f), light);
                    break;
            }
            return root;
        }

        /// <summary>Zlota moneta (HUD, ceny w sklepie).</summary>
        public static RectTransform CoinIcon(Transform parent, float size)
        {
            var root = Rect("Coin", parent);
            root.sizeDelta = new Vector2(size, size);
            var face = Img(root, "Face", Circle, Color.white);
            face.rectTransform.Stretch();
            face.Gradient(new Color(1f, 0.92f, 0.55f), new Color(0.88f, 0.55f, 0.12f));
            face.Shadowed(Mathf.Max(1f, size * 0.05f), 0.5f);
            var rim = Img(root, "Rim", Ring, new Color(0.62f, 0.36f, 0.05f, 0.85f));
            rim.rectTransform.Stretch(size * 0.12f);
            var glint = Img(root, "Glint", Poly("spark", Star(4, 60f, 15f)), new Color(1f, 1f, 0.9f, 0.95f));
            glint.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.44f);
            return root;
        }

        /// <summary>Klodka (zablokowana postac).</summary>
        public static RectTransform Padlock(Transform parent, float size, Color col)
        {
            var root = Rect("Lock", parent);
            root.sizeDelta = new Vector2(size, size);
            var shackle = Img(root, "Shackle", Ring, col);
            shackle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, size * 0.16f), Vector2.one * size * 0.62f);
            var body = Img(root, "Body", Rounded, Color.white, true, 3f);
            body.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.17f), new Vector2(size * 0.74f, size * 0.56f));
            body.Gradient(Color.Lerp(col, Color.white, 0.3f), col * 0.8f);
            var hole = Img(root, "Hole", Circle, new Color(0.08f, 0.06f, 0.1f));
            hole.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -size * 0.14f), Vector2.one * size * 0.15f);
            return root;
        }

        static Sprite tri, rounded, roundedSmall, frame, circle, ring, glow, vignette, hgrad, vgrad;

        public static Sprite Rounded => rounded ? rounded : rounded = Make("Rounded", 64, 64, (x, y) => Fill(RoundSdf(x, y, 64, 64, 16f)), 18);
        public static Sprite Frame => frame ? frame : frame = Make("Frame", 64, 64, (x, y) =>
        {
            float d = RoundSdf(x, y, 64, 64, 16f);
            return Fill(d) * Mathf.Clamp01(0.5f + d + 2.6f);
        }, 18);
        public static Sprite Circle => circle ? circle : circle = Make("Circle", 128, 128, (x, y) => Fill(Dist(x, y, 128) - 62f), 0);
        public static Sprite Ring => ring ? ring : ring = Make("Ring", 128, 128, (x, y) => Mathf.Clamp01(5.5f - Mathf.Abs(Dist(x, y, 128) - 56f)), 0);
        static Sprite thinRing;
        /// <summary>Cienki okrag na samej krawedzi (radar).</summary>
        public static Sprite ThinRing => thinRing ? thinRing : thinRing = Make("ThinRing", 256, 256, (x, y) => Mathf.Clamp01(1.4f - Mathf.Abs(Dist(x, y, 256) - 125.5f)), 0);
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

        /// <summary>Dawniej twardy obrys - teraz delikatny, ciemny cien pod tekstem (czysciej wyglada).</summary>
        public static T Outlined<T>(this T g, Color c, float dist = 2f) where T : Graphic
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectDistance = new Vector2(dist * 0.6f, -dist * 0.9f);
            s.effectColor = new Color(c.r, c.g, c.b, c.a * 0.55f);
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
        public static readonly Color PanelBg = new Color(0.07f, 0.055f, 0.09f, 0.86f);
        public static readonly Color PanelTop = new Color(0.15f, 0.115f, 0.17f, 0.9f);
        public static readonly Color PanelBottom = new Color(0.05f, 0.04f, 0.065f, 0.92f);

        /// <summary>Panel z ciemnym tlem i zlota ramka.</summary>
        public static RectTransform Card(Transform parent, string name, Vector2 size, Vector2 pos, Vector2 anchor)
        {
            var bg = Img(parent, name, Rounded, Color.white, true);
            bg.rectTransform.Place(anchor, pos, size);
            bg.Gradient(PanelTop, PanelBottom);
            var fr = Img(bg.transform, "Frame", Frame, new Color(1f, 0.8f, 0.45f, 0.5f), true);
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

            var txt = Txt(root, "Label", label, fontSize, Parchment, TextAnchor.MiddleCenter).Display();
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

        /// <summary>
        /// Pozycja menu glownego: sam napis (Cinzel), po najechaniu przesuwa sie w prawo,
        /// pojawia sie rombik i zlota linia pod spodem.
        /// </summary>
        public static Button MakeMenuItem(Transform parent, string label, UnityAction onClick, int fontSize, bool primary = false)
        {
            var root = Rect("Menu_" + label, parent);
            root.sizeDelta = new Vector2(560f, fontSize * 1.7f);
            var glowImg = Img(root, "Glow", Glow, new Color(1f, 0.62f, 0.25f, 0f));
            glowImg.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(-60f, 0f), new Vector2(460f, fontSize * 2.6f), new Vector2(0f, 0.5f));
            var hit = Img(root, "Hit", null, new Color(0f, 0f, 0f, 0f));
            hit.rectTransform.Stretch();
            hit.raycastTarget = true;

            var content = Rect("Content", root);
            content.Stretch();
            var marker = Img(content, "Marker", Rounded, GoldLight, true, 4f);
            marker.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(-34f, 0f), new Vector2(15f, 15f));
            marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            marker.color = new Color(1f, 0.93f, 0.66f, 0f);

            var txt = Txt(content, "Label", label, fontSize, Parchment, TextAnchor.MiddleLeft).Display();
            txt.rectTransform.Stretch();
            if (primary) txt.Gradient(new Color(1f, 0.95f, 0.75f), new Color(0.95f, 0.62f, 0.2f)).Outlined(new Color(0.2f, 0.08f, 0.02f, 0.8f), 1.5f);
            txt.Shadowed(3f, 0.6f);

            var under = Img(content, "Underline", HGrad, Gold);
            under.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, fontSize * 0.12f), new Vector2(txt.preferredWidth + 60f, 2f), new Vector2(0f, 0.5f));
            under.rectTransform.localScale = new Vector3(0f, 1f, 1f);

            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);

            var hover = root.gameObject.AddComponent<UIHover>();
            hover.glow = glowImg;
            hover.label = txt;
            hover.hoverScale = 1f;
            hover.slide = content;
            hover.slideX = 16f;
            hover.marker = marker;
            hover.underline = under.rectTransform;
            hover.labelNormal = primary ? Color.white : new Color(0.93f, 0.9f, 0.84f, 0.92f);
            hover.labelHover = primary ? new Color(1f, 1f, 0.92f) : GoldLight;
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
            var fill = Img(fillArea, "Fill", Rounded, Color.white, true, 2.4f);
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
            var bg = Img(parent, "Key_" + key, Rounded, Color.white, true, 2.2f);
            bg.rectTransform.Place(anchor, pos, new Vector2(w, h));
            bg.Gradient(new Color(0.22f, 0.17f, 0.24f, 0.96f), new Color(0.09f, 0.07f, 0.11f, 0.96f));
            bg.Shadowed(2f, 0.55f);
            var kf = Img(bg.transform, "Frame", Frame, new Color(1f, 0.82f, 0.48f, 0.75f), true, 2.2f);
            kf.rectTransform.Stretch();
            var t = Txt(bg.transform, "K", key, fontSize, GoldLight, TextAnchor.MiddleCenter);
            t.rectTransform.Stretch();
            return bg.rectTransform;
        }

        /// <summary>
        /// Przycisk kontrolera VR jak na Quescie: okragly z litera (A/B/X/Y), MENU = trzy kreski,
        /// dluzsza nazwa (SPUST, GRIP) = pigulka.
        /// </summary>
        public static RectTransform VrButton(Transform parent, string key, float h = 38f, int fontSize = 20)
        {
            bool round = key.Length == 1 || key == "MENU";
            float w = round ? h : Mathf.Max(h, 26f + key.Length * fontSize * 0.66f);
            var bg = Img(parent, "Btn_" + key, round ? Circle : Rounded, Color.white, !round, 4f);
            bg.rectTransform.sizeDelta = new Vector2(w, h);
            bg.Gradient(new Color(0.24f, 0.23f, 0.28f, 0.98f), new Color(0.07f, 0.065f, 0.09f, 0.98f));
            bg.Shadowed(2f, 0.55f);
            if (round)
            {
                var ring = Img(bg.transform, "Ring", Ring, new Color(1f, 0.82f, 0.48f, 0.9f));
                ring.rectTransform.Stretch();
            }
            else
            {
                var kf = Img(bg.transform, "Frame", Frame, new Color(1f, 0.82f, 0.48f, 0.8f), true, 4f);
                kf.rectTransform.Stretch();
            }
            if (key == "MENU")
            {
                for (int i = -1; i <= 1; i++)
                {
                    var bar = Img(bg.transform, "Bar", Rounded, GoldLight, true, 8f);
                    bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, i * h * 0.15f), new Vector2(h * 0.42f, Mathf.Max(2f, h * 0.075f)));
                }
            }
            else
            {
                var t = Txt(bg.transform, "K", key, fontSize, GoldLight, TextAnchor.MiddleCenter).Display();
                t.rectTransform.Stretch();
            }
            return bg.rectTransform;
        }

        /// <summary>Wiersz podpowiedzi: przycisk (VR) albo klawisz (PC) + opis.</summary>
        public static RectTransform HintRow(Transform parent, string key, bool vr, string text, Vector2 anchor, Vector2 pos, float h = 34f, int fontSize = 20, Color? color = null)
        {
            var row = Rect("Hint_" + key, parent);
            row.Place(anchor, pos, new Vector2(700f, h), new Vector2(0f, 0.5f));
            var g = vr ? VrButton(row, key, h, Mathf.RoundToInt(h * 0.5f)) : KeyCap(row, key, Vector2.zero, new Vector2(0f, 0.5f), h, Mathf.RoundToInt(h * 0.5f));
            g.anchorMin = g.anchorMax = g.pivot = new Vector2(0f, 0.5f);
            g.anchoredPosition = Vector2.zero;
            var t = Txt(row, "T", text, fontSize, color ?? Parchment, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(g.sizeDelta.x + 12f, 0f), new Vector2(640f, h), new Vector2(0f, 0.5f));
            return row;
        }

        public static CanvasGroup Group(this RectTransform rt)
        {
            var g = rt.gameObject.GetComponent<CanvasGroup>();
            if (!g) g = rt.gameObject.AddComponent<CanvasGroup>();
            return g;
        }
    }
}
