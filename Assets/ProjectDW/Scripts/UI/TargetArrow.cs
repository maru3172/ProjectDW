using UnityEngine;

namespace ProjectDW.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TargetArrow : UnityEngine.UI.MaskableGraphic
    {
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();
            var rect=GetPixelAdjustedRect();
            float x=rect.center.x, shoulder=rect.center.y;
            float stem=rect.width*.16f;
            mesh.AddVert(new Vector3(x-stem,shoulder),color,Vector2.zero);
            mesh.AddVert(new Vector3(x-stem,rect.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector3(x+stem,rect.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector3(x+stem,shoulder),color,Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin,shoulder),color,Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMax,shoulder),color,Vector2.zero);
            mesh.AddVert(new Vector3(x,rect.yMin),color,Vector2.zero);
            mesh.AddTriangle(0,1,2); mesh.AddTriangle(2,3,0);
            mesh.AddTriangle(4,5,6);
        }
    }
}
