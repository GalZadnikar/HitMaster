using UnityEngine;
using UnityEngine.UI;

namespace DawnOfPlay.HitMaster
{
    // Eight teeth and a transparent centre, drawn at the canvas resolution.
    [RequireComponent(typeof(CanvasRenderer))]
    public class GearIcon : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width,rect.height) * .5f;
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI / 32f;
                Vector2 dir = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * radius;
                float outer = i % 8 <= 2 ? 1f : .76f;
                mesh.AddVert(rect.center + dir * outer,color,Vector2.zero);
                mesh.AddVert(rect.center + dir * .34f,color,Vector2.zero);
                int a = i * 2, b = (a + 2) % 128;
                mesh.AddTriangle(a,a+1,b);
                mesh.AddTriangle(b,a+1,b+1);
            }
        }
    }
}
