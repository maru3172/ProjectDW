using UnityEngine;

namespace ProjectDW.UI
{
    [DisallowMultipleComponent,RequireComponent(typeof(CanvasRenderer))]
    public sealed class SketchbookBinding : UnityEngine.UI.MaskableGraphic
    {
        [SerializeField] int rings=7;
        public void SetRings(int count) { rings=Mathf.Clamp(count,1,12); SetVerticesDirty(); }
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            var rect=GetPixelAdjustedRect();
            float spacing=rect.width/rings,ry=rect.height*.42f;
            float rx=Mathf.Min(ry*.32f,spacing*.15f),thickness=Mathf.Max(1.2f,ry*.16f);
            const int segments=20;
            for(int ring=0;ring<rings;ring++)
            {
                float cx=rect.xMin+spacing*(ring+.5f),cy=rect.center.y;
                for(int part=0;part<segments;part++)
                {
                    float a=part*Mathf.PI*2/segments,b=(part+1)*Mathf.PI*2/segments;
                    int start=mesh.currentVertCount;
                    var tint=Color.Lerp(color,Color.white,Mathf.Max(0,Mathf.Sin(a))*.28f);
                    mesh.AddVert(new Vector3(cx+rx*Mathf.Cos(a),cy+ry*Mathf.Sin(a)),tint,Vector2.zero);
                    mesh.AddVert(new Vector3(cx+rx*Mathf.Cos(b),cy+ry*Mathf.Sin(b)),tint,Vector2.zero);
                    mesh.AddVert(new Vector3(cx+(rx-thickness)*Mathf.Cos(b),cy+(ry-thickness)*Mathf.Sin(b)),tint,Vector2.zero);
                    mesh.AddVert(new Vector3(cx+(rx-thickness)*Mathf.Cos(a),cy+(ry-thickness)*Mathf.Sin(a)),tint,Vector2.zero);
                    mesh.AddTriangle(start,start+1,start+2); mesh.AddTriangle(start+2,start+3,start);
                }
            }
        }
    }
}
