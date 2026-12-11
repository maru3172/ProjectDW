using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectDW.UI
{
    public sealed class BrushPlanSlot : UnityEngine.UI.MaskableGraphic, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public int Slot;
        public bool DragEnabled,DropEnabled;
        public Action<int,int> Move;
        RectTransform dragRoot;
        CanvasGroup dragGroup;
        Vector2 home;
        float scale=1;
        bool dragging;
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper mesh)
        {
            mesh.Clear();var rect=GetPixelAdjustedRect();const int segments=64;
            var center=rect.center;float rx=rect.width*.46f,ry=rect.height*.44f;
            mesh.AddVert(center,Color.Lerp(color,Color.white,.15f),Vector2.zero);
            for(int ring=0;ring<3;ring++)for(int i=0;i<=segments;i++)
            {
                float a=i*Mathf.PI*2/segments;
                float wave=.88f+.055f*Mathf.Sin(a*3+Slot*.8f)+.035f*Mathf.Sin(a*7+Slot*1.3f);
                float radius=ring==0 ? .72f : ring==1 ? .96f : 1.04f;
                var tint=ring==0 ? color : Color.Lerp(color,Color.white,.09f);if(ring==2)tint.a=0;
                mesh.AddVert(center+new Vector2(Mathf.Cos(a)*rx,Mathf.Sin(a)*ry)*wave*radius,tint,Vector2.zero);
                if(i==segments)continue;
                int v=1+ring*(segments+1)+i;
                if(ring==0)mesh.AddTriangle(0,v,v+1);
                else {mesh.AddTriangle(v-(segments+1),v,v+1);mesh.AddTriangle(v-(segments+1),v+1,v-segments);}
            }
        }
        public void OnBeginDrag(PointerEventData data)
        {
            if(!DragEnabled)return;
            dragRoot=transform.parent as RectTransform;if(!dragRoot)return;
            home=dragRoot.anchoredPosition;dragGroup=dragRoot.GetComponent<CanvasGroup>();
            if(!dragGroup)dragGroup=dragRoot.gameObject.AddComponent<CanvasGroup>();
            var owner=GetComponentInParent<Canvas>();scale=owner ? owner.scaleFactor : 1;
            dragGroup.blocksRaycasts=false;dragRoot.SetAsLastSibling();dragging=true;
        }
        public void OnDrag(PointerEventData data)
        {if(dragging && dragRoot)dragRoot.anchoredPosition+=data.delta/Mathf.Max(.01f,scale);}
        public void OnEndDrag(PointerEventData data){ResetDrag();}
        public void OnDrop(PointerEventData data)
        {
            if(!DropEnabled || !data.pointerDrag)return;
            var source=data.pointerDrag.GetComponent<BrushPlanSlot>();
            if(source && source.DragEnabled)Move?.Invoke(source.Slot,Slot);
        }
        void ResetDrag(){if(dragging && dragRoot)dragRoot.anchoredPosition=home;if(dragGroup)dragGroup.blocksRaycasts=true;dragging=false;}
        protected override void OnDisable(){ResetDrag();base.OnDisable();}
    }
}
