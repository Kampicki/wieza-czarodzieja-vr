using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WizardTower
{
    /// <summary>Pionowy gradient koloru dla tekstu / obrazka UI (np. zloty tytul).</summary>
    public class UIGradient : BaseMeshEffect
    {
        public Color top = Color.white;
        public Color bottom = Color.gray;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var verts = new List<UIVertex>();
            vh.GetUIVertexStream(verts);
            float min = float.MaxValue, max = float.MinValue;
            foreach (var v in verts)
            {
                min = Mathf.Min(min, v.position.y);
                max = Mathf.Max(max, v.position.y);
            }
            float h = Mathf.Max(0.001f, max - min);
            for (int i = 0; i < verts.Count; i++)
            {
                var v = verts[i];
                var c = Color.Lerp(bottom, top, (v.position.y - min) / h);
                Color vc = v.color;
                c.r *= vc.r; c.g *= vc.g; c.b *= vc.b; c.a *= vc.a;
                v.color = c;
                verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }
}
