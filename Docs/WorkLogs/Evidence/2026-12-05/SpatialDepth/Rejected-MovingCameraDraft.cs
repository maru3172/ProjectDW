using System.Collections.Generic;
using ProjectDW.Combat;
using Unity.Cinemachine;
using UnityEngine;

namespace ProjectDW.Presentation
{
    public sealed partial class BattleStage
    {
        sealed class FloorPaint
        {
            public Transform Root;
            public Renderer[] Renderers;
            public Transform[] Beads;
            public readonly MaterialPropertyBlock Block=new MaterialPropertyBlock();
            public float Age,Power;
            public Color Color;
        }
        readonly List<FloorPaint> floorPaint=new List<FloorPaint>(6);
        int nextFloorPaint;
        bool spatialCameraReady;
        Vector3 spatialFocus=new Vector3(.15f,1.15f,.35f);

        void ResetSpatialStage()
        {floorPaint.Clear();nextFloorPaint=0;spatialCameraReady=false;}

        // Compose the existing Cinemachine shot; the Brain remains the owner of the output camera.
        public void UpdateSpatialCamera(CinemachineCamera rig,CombatModel model,bool immediate=false)
        {
            if(!rig || !stageCamera)return;
            if(model.Phase==BattlePhase.Choose && homes.Count>0 && enemyRoots.Count>0)
            {
                int painter=Mathf.Clamp(model.SelectedPainterIndex,0,homes.Count-1);
                int target=Mathf.Clamp(model.TargetIndex,0,enemyRoots.Count-1);
                var pair=(homes[painter]+enemyRoots[target].localPosition)*.5f;
                spatialFocus=new Vector3(.15f+pair.x*.12f,1.15f,.35f+pair.z*.18f);
            }
            float aspect=Mathf.Max(.7f,stageCamera.aspect);
            float fov=model.Phase==BattlePhase.Timing ? 33f : 33.8f;
            if(aspect<1.7f)fov=2*Mathf.Atan(Mathf.Tan(fov*Mathf.Deg2Rad*.5f)*1.7f/aspect)*Mathf.Rad2Deg;
            var position=new Vector3(-.35f+spatialFocus.x*2.2f,7.6f,-16.5f);
            var rotation=Quaternion.LookRotation(spatialFocus-position,Vector3.up);
            float blend=immediate || !spatialCameraReady ? 1 : 1-Mathf.Exp(-Time.unscaledDeltaTime*4);
            rig.transform.SetPositionAndRotation(Vector3.Lerp(rig.transform.position,position,blend),Quaternion.Slerp(rig.transform.rotation,rotation,blend));
            var lens=rig.Lens;lens.ModeOverride=LensSettings.OverrideModes.Perspective;
            lens.FieldOfView=Mathf.Lerp(lens.FieldOfView,fov,blend);lens.NearClipPlane=.1f;lens.FarClipPlane=100;rig.Lens=lens;
            if(!spatialCameraReady)stageCamera.orthographic=false;
            spatialCameraReady=true;
        }

        void BuildSpatialStage()
        {
            bool snow=map==MapId.Snowfield,village=map==MapId.Village;
            Color ground=snow ? Palette.Hex("#B9CFDA") : village ? Palette.Hex("#877B87") : Palette.Ground;
            var surface=world.Find(snow ? "Snowfield" : village ? "Village square" : "Forest clearing");
            if(surface)surface.localScale=new Vector3(9.4f/(snow||village ? 15 : 13),4.8f/(snow||village ? 10 : 8),1);
            var layers=Root("Layered paper terrain",world,Vector3.zero);
            TerrainBand(layers,"Paper lip",-.08f,-.18f,9.4f,4.8f,9.40f,4.8f,Color.Lerp(ground,Palette.Paper,.25f));
            TerrainBand(layers,"Upper cut edge",-.18f,-.38f,9.4f,4.8f,9.24f,4.64f,Color.Lerp(ground,Palette.Ink,.2f));
            TerrainBand(layers,"Middle paper seam",-.38f,-.43f,9.24f,4.64f,9.2f,4.6f,Color.Lerp(ground,Palette.Paper,.17f));
            TerrainBand(layers,"Lower cut edge",-.43f,-.83f,9.2f,4.6f,8.9f,4.3f,Color.Lerp(ground,Palette.Ink,.43f));

            var detail=Root("Ground depth details",world,Vector3.zero);
            // Rows recede in real world space; the perspective shot supplies their size falloff.
            for(int row=0;row<5;row++)for(int col=0;col<9;col++)
            {
                float x=-7.2f+col*1.8f+(row%2)*.55f,z=-2.5f+row*1.45f;
                if(row<3 && x>-6.5f && x<7)continue;
                var tint=Color.Lerp(ground,snow ? Palette.Paper : Palette.Muted,.32f);
                var stone=Ellipse(snow ? "Snow drift" : village ? "Paving stone" : "Path pebble",detail,new Vector3(x,-.045f,z),new Vector2(.28f+(col%3)*.08f,.16f),tint,village ? 6 : 8);
                stone.localRotation=Quaternion.Euler(90,0,col*23);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var prop=Root("Near framing prop",world,new Vector3(side*8.2f,0,-2.6f));
                var ink=Color.Lerp(ground,Palette.Ink,.6f);
                if(village)
                {
                    for(int p=0;p<3;p++)
                    {
                        var post=Polygon("Fence face",prop,new Vector3(side*p*.35f,0,0),ink,new Vector2(-.09f,0),new Vector2(.09f,0),new Vector2(.09f,.85f),new Vector2(0,1),new Vector2(-.09f,.85f));
                        Polygon("Fence side",post,new Vector3(.09f,0,0),Color.Lerp(ink,Palette.Ink,.4f),new Vector2(0,0),new Vector2(.13f,0),new Vector2(.13f,.8f),new Vector2(0,.85f)).localRotation=Quaternion.Euler(0,65,0);
                    }
                }
                else
                {
                    Polygon(snow ? "Near ice face" : "Near root face",prop,Vector3.zero,ink,new Vector2(-.5f,0),new Vector2(.6f,0),new Vector2(.24f,1.35f),new Vector2(-.13f,1.65f));
                    Polygon("Angled near face",prop,new Vector3(.05f,0,.06f),Color.Lerp(ink,ground,.28f),new Vector2(0,0),new Vector2(.45f,0),new Vector2(.05f,1.6f)).localRotation=Quaternion.Euler(0,58,0);
                }
            }
            var pool=Root("Floor paint pool",world,Vector3.zero);
            for(int i=0;i<6;i++)
            {
                var root=Root("Ground paint "+i,pool,Vector3.zero);
                for(int part=0;part<3;part++)
                {
                    var stamp=PaintStamp("Wet ground blot",root,new Vector3((part-1)*.2f,part*.001f,0),new Vector2(part==1 ? 1.15f : .65f,.75f),Palette.Paper,(i+part)%4);
                    stamp.localRotation=Quaternion.Euler(90,0,part*79+i*17);
                }
                var beads=new Transform[5];
                for(int bead=0;bead<beads.Length;bead++)beads[bead]=PaintStamp("Depth spray bead",root,Vector3.zero,new Vector2(.18f,.27f),Palette.Paper,8+bead%4);
                root.gameObject.SetActive(false);floorPaint.Add(new FloorPaint {Root=root,Renderers=root.GetComponentsInChildren<Renderer>(),Beads=beads});
            }
        }

        void TerrainBand(Transform parent,string name,float top,float bottom,float rx,float rz,float bx,float bz,Color color)
        {
            const int segments=64;
            var vertices=new Vector3[(segments+1)*2];var triangles=new int[segments*6];
            for(int i=0;i<=segments;i++)
            {
                float a=i*Mathf.PI*2/segments;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                vertices[i*2]=new Vector3(d.x*rx,top,1+d.y*rz);vertices[i*2+1]=new Vector3(d.x*bx,bottom,1+d.y*bz);
                if(i==segments)continue;int v=i*2,t=i*6;
                triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v+1;triangles[t+4]=v+3;triangles[t+5]=v+2;
            }
            var mesh=new Mesh {name=name,hideFlags=HideFlags.DontSave};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var root=Root(name,parent,Vector3.zero);root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat(color);
        }

        void StampFloorPaint(Vector3 point,Color color,float power)
        {
            if(floorPaint.Count==0)return;
            var paint=floorPaint[nextFloorPaint++%floorPaint.Count];paint.Age=0;paint.Power=power;paint.Color=color;
            paint.Root.localPosition=new Vector3(point.x,.018f,point.z-.14f);paint.Root.localScale=Vector3.one*.1f;paint.Root.gameObject.SetActive(true);
            DrawFloorPaint(paint);
        }
        void DrawFloorPaint(FloorPaint paint)
        {
            float spread=1-Mathf.Pow(1-Mathf.Clamp01(paint.Age/.18f),3);
            paint.Root.localScale=Vector3.one*Mathf.Lerp(.12f,paint.Power,spread);
            var tint=paint.Color;tint.a=.62f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1.25f,paint.Age)));
            paint.Block.SetColor("_BaseColor",tint);
            foreach(var renderer in paint.Renderers)if(renderer)renderer.SetPropertyBlock(paint.Block);
            float t=Mathf.Clamp01(paint.Age/.48f);
            for(int i=0;i<paint.Beads.Length;i++)
            {
                var bead=paint.Beads[i];bead.gameObject.SetActive(t<1);
                float a=i*2.4f;bead.localPosition=new Vector3(Mathf.Cos(a)*t*(.45f+i*.12f),Mathf.Max(0,.55f+1.1f*t-1.65f*t*t),Mathf.Sin(a)*t*(.45f+i*.1f));
                if(stageCamera)bead.rotation=stageCamera.transform.rotation;
                bead.localScale=new Vector3(.18f,.27f,1)*(1-t*.7f);
            }
        }
        Vector3 SpatialHitDirection(int painter,Vector3 victim)
        {
            var source=painter>=0 && painter<homes.Count ? homes[painter] : Vector3.left*4;
            var direction=victim-source;direction.y=0;return direction.sqrMagnitude>.01f ? direction.normalized : Vector3.right;
        }
        void TickSpatialStage(float delta)
        {
            foreach(var paint in floorPaint)if(paint.Root && paint.Root.gameObject.activeSelf)
            {paint.Age+=delta;if(paint.Age>=1.25f)paint.Root.gameObject.SetActive(false);else DrawFloorPaint(paint);}
            foreach(var actor in heroes)GroundShadow(actor);
            foreach(var actor in enemyRoots)GroundShadow(actor);
        }
        static void GroundShadow(Transform actor)
        {
            if(!actor)return;var shadow=actor.Find("Paper shadow");if(!shadow)return;
            shadow.localPosition=new Vector3(0,.012f-actor.localPosition.y,0);
            shadow.localScale=Vector3.one*(1-Mathf.Clamp(actor.localPosition.y,0,.6f)*.3f);
        }
    }
}
