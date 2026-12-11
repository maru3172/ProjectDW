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
            public Transform[] Stains;
            public readonly MaterialPropertyBlock Block=new MaterialPropertyBlock();
            public float Age,Power;
            public int Seed;
            public Color Color;
        }
        readonly List<FloorPaint> floorPaint=new List<FloorPaint>(6);
        readonly List<Transform> coverLinks=new List<Transform>(3);
        readonly List<MeshRenderer> coverLinkRenderers=new List<MeshRenderer>(3);
        readonly Dictionary<Transform,Transform> groundShadows=new Dictionary<Transform,Transform>();
        MaterialPropertyBlock coverBlock;
        int nextFloorPaint;
        bool spatialCameraReady;
        static readonly Vector3 SpatialFocus=new Vector3(.05f,.72f,.35f);

        void ResetSpatialStage()
        {floorPaint.Clear();coverLinks.Clear();coverLinkRenderers.Clear();groundShadows.Clear();nextFloorPaint=0;spatialCameraReady=false;}

        // Compose the existing Cinemachine shot; the Brain remains the owner of the output camera.
        public void UpdateSpatialCamera(CinemachineCamera rig,CombatModel model,bool immediate=false)
        {
            if(!rig || !stageCamera)return;
            float aspect=Mathf.Max(.7f,stageCamera.aspect);
            float fov=33.8f;
            if(aspect<1.7f)fov=2*Mathf.Atan(Mathf.Tan(fov*Mathf.Deg2Rad*.5f)*1.7f/aspect)*Mathf.Rad2Deg;
            // A stable horizon, pose and focal length: depth comes from the stage and the action.
            if(immediate || !spatialCameraReady)
            {
                var position=new Vector3(0,7.6f,-16.5f);
                rig.transform.SetPositionAndRotation(position,Quaternion.LookRotation(SpatialFocus-position,Vector3.up));
            }
            var lens=rig.Lens;lens.ModeOverride=LensSettings.OverrideModes.Perspective;
            lens.FieldOfView=fov;lens.NearClipPlane=.1f;lens.FarClipPlane=100;rig.Lens=lens;
            if(!spatialCameraReady)stageCamera.orthographic=false;
            spatialCameraReady=true;
        }

        void BuildSpatialStage()
        {
            coverBlock=new MaterialPropertyBlock();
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
            var floorMaterial=new Material(Resources.Load<Shader>("GroundPaint")) {name="Wet ground pigment",hideFlags=HideFlags.DontSave};
            floorMaterial.SetTexture("_MainTex",Resources.Load<Texture2D>("PaintImpactAtlas-wet-v2"));owned.Add(floorMaterial);
            for(int i=0;i<3;i++)
            {
                var link=PaintStamp("Enemy cover link "+i,pool,Vector3.zero,Vector2.one,Palette.Paper,2);
                var linkRenderer=link.GetComponent<MeshRenderer>();
                linkRenderer.sharedMaterial=floorMaterial;link.gameObject.SetActive(false);coverLinks.Add(link);coverLinkRenderers.Add(linkRenderer);
            }
            for(int i=0;i<6;i++)
            {
                var root=Root("Ground paint "+i,pool,Vector3.zero);
                var stains=new Transform[10];
                for(int part=0;part<stains.Length;part++)
                {
                    var stamp=PaintStamp("Wet ground blot",root,new Vector3(0,part*.0005f,0),Vector2.one,Palette.Paper,(i+part)%4);
                    stamp.localRotation=Quaternion.Euler(90,0,part*79+i*17);
                    stamp.GetComponent<MeshRenderer>().sharedMaterial=floorMaterial;
                    stains[part]=stamp;
                }
                var beads=new Transform[9];
                for(int bead=0;bead<beads.Length;bead++)
                {
                    beads[bead]=PaintStamp("Depth spray bead",root,Vector3.zero,new Vector2(.22f,.34f),Palette.Paper,8+bead%4);
                    beads[bead].GetComponent<MeshRenderer>().sharedMaterial=floorMaterial;
                }
                root.gameObject.SetActive(false);floorPaint.Add(new FloorPaint {Root=root,Renderers=root.GetComponentsInChildren<Renderer>(),Beads=beads,Stains=stains});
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
            var paint=floorPaint[nextFloorPaint++%floorPaint.Count];paint.Age=0;paint.Power=power;paint.Color=color;paint.Seed=nextFloorPaint;
            paint.Root.localPosition=new Vector3(point.x,.018f,point.z-.25f);paint.Root.localScale=Vector3.one;paint.Root.gameObject.SetActive(true);
            DrawFloorPaint(paint);
        }
        void DrawFloorPaint(FloorPaint paint)
        {
            bool quiet=paint.Power<=.2f;
            float lifetime=(quiet ? .8f : 1.9f)+paint.Power*.3f;
            var tint=Color.Lerp(paint.Color,Palette.Ink,.18f);
            tint.a=(quiet ? .55f : .88f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(quiet ? .2f : 1.05f,lifetime,paint.Age)));
            paint.Block.SetColor(BaseColorId,tint);
            foreach(var renderer in paint.Renderers)if(renderer)renderer.SetPropertyBlock(paint.Block);
            float core=(.45f+paint.Power*.45f)*Mathf.SmoothStep(.3f,1,Mathf.Clamp01(paint.Age/.075f));
            paint.Stains[0].gameObject.SetActive(true);paint.Stains[0].localScale=new Vector3(core,core*.8f,1);
            for(int i=0;i<paint.Beads.Length;i++)
            {
                int count=quiet ? 3 : paint.Power>=.7f ? 9 : paint.Power>=.4f ? 7 : 5;
                if(i>=count){paint.Beads[i].gameObject.SetActive(false);paint.Stains[i+1].gameObject.SetActive(false);continue;}
                bool rear=!quiet && i%3==0;
                float flight=.22f+paint.Power*.07f+i*.009f+(rear ? .12f : 0),t=Mathf.Clamp01(paint.Age/flight);
                float a=i*2.4f+paint.Seed*.31f;
                float radius=((quiet ? .35f : .65f)+paint.Power*1.3f)*(.55f+.45f*Mathf.Repeat(i*.618f+paint.Seed*.173f,1));
                var landing=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius*(quiet ? .85f : 1.35f));
                if(rear)landing=new Vector3((i%2==0 ? -1 : 1)*radius*.72f,0,radius*(.95f+paint.Power*.35f));
                var bead=paint.Beads[i];bead.gameObject.SetActive(t<1);
                bead.localPosition=landing*(1-Mathf.Pow(1-t,3))+Vector3.up*((.3f+Mathf.Sin(t*Mathf.PI)*(.55f+paint.Power*.3f+(rear ? .45f+paint.Power*.45f : 0)))*(1-t));
                if(stageCamera)
                {
                    var direction=stageCamera.transform.InverseTransformDirection(landing+Vector3.up*(.5f-1.6f*t));
                    bead.rotation=stageCamera.transform.rotation*Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90);
                }
                bead.localScale=new Vector3(.22f+paint.Power*.10f,.34f+paint.Power*.13f,1)*(1-t*.4f)*(quiet ? .65f : 1);
                var stain=paint.Stains[i+1];stain.gameObject.SetActive(t>=1);
                stain.localPosition=landing+Vector3.up*((i+1)*.0005f);
                float settle=Mathf.Clamp01((paint.Age-flight)/.15f);
                float size=(.32f+paint.Power*.30f)*(Mathf.SmoothStep(.6f,1,settle)+.18f*Mathf.Sin(settle*Mathf.PI))*(quiet ? .65f : 1);
                stain.localScale=new Vector3(size,size*(.7f+(i%3)*.2f),1);
            }
        }
        Vector3 SpatialHitDirection(int painter,Vector3 victim)
        {
            var source=painter>=0 && painter<homes.Count ? homes[painter] : Vector3.left*4;
            var direction=victim-source;direction.y=0;return direction.sqrMagnitude>.01f ? direction.normalized : Vector3.right;
        }
        void TickSpatialStage(float delta)
        {
            for(int i=0;i<coverLinks.Count;i++)
            {
                int protector=encounter!=null && encounter.Phase==BattlePhase.Choose ? encounter.ProtectorIndex(i) : -1;
                var link=coverLinks[i];link.gameObject.SetActive(protector>=0 && i<enemyRoots.Count);
                if(!link.gameObject.activeSelf)continue;
                var a=enemyRoots[i].localPosition;var b=enemyRoots[protector].localPosition;var d=b-a;
                link.localPosition=(a+b)*.5f+Vector3.up*.021f;
                link.localRotation=Quaternion.Euler(90,0,Mathf.Atan2(d.z,d.x)*Mathf.Rad2Deg);
                link.localScale=new Vector3(Mathf.Max(.1f,d.magnitude-1.25f),.12f,1);
                coverBlock.SetColor(BaseColorId,Palette.Alpha(Palette.Gold,.6f));coverLinkRenderers[i].SetPropertyBlock(coverBlock);
            }
            foreach(var paint in floorPaint)if(paint.Root && paint.Root.gameObject.activeSelf)
            {paint.Age+=delta;if(paint.Age>=(paint.Power<=.2f ? .8f : 1.9f)+paint.Power*.3f)paint.Root.gameObject.SetActive(false);else DrawFloorPaint(paint);}
            foreach(var actor in heroes)GroundShadow(actor);
            foreach(var actor in enemyRoots)GroundShadow(actor);
        }
        void GroundShadow(Transform actor)
        {
            if(!actor)return;
            // Keep the found shadow instead of a name search every frame; look again if it was destroyed or moved.
            if(!groundShadows.TryGetValue(actor,out var shadow) || !shadow || shadow.parent!=actor)
            {
                shadow=actor.Find("Paper shadow");
                if(!shadow){groundShadows.Remove(actor);return;}
                groundShadows[actor]=shadow;
            }
            shadow.localPosition=new Vector3(0,.012f-actor.localPosition.y,0);
            shadow.localScale=Vector3.one*(1-Mathf.Clamp(actor.localPosition.y,0,.6f)*.3f);
        }
    }
}
