using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectDW.Presentation
{
    internal enum ImpactShape { Strike, Skill, Blast, Flame, Scorch, Roots, Snare, Fracture, Bloom, Drain, Ward, Wave, Pierce, Charge, Hurt, Block, Parry, Shatter, Defeat }

    // One dynamic mesh per event, with a fixed pool. Feedback never changes game time or input.
    internal sealed class CombatFeedback : IDisposable
    {
        sealed class Canvas
        {
            public Transform Root,Follow;
            public Mesh Mesh;
            public readonly List<Vector3> Vertices=new List<Vector3>(2048);
            public readonly List<Color> Colors=new List<Color>(2048);
            public readonly List<int> Triangles=new List<int>(4096);
            public float Age,Life,Power;
            public Color Color;
            public ImpactShape Shape;
            public void Clear() { Vertices.Clear(); Colors.Clear(); Triangles.Clear(); }
            public void Upload() { Mesh.Clear(); Mesh.SetVertices(Vertices); Mesh.SetColors(Colors); Mesh.SetTriangles(Triangles,0); Mesh.RecalculateBounds(); }
            public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
            {
                int n=Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
                for(int i=0;i<4;i++) Colors.Add(color);
                Triangles.Add(n); Triangles.Add(n+1); Triangles.Add(n+2); Triangles.Add(n); Triangles.Add(n+2); Triangles.Add(n+3);
            }
            public void Stroke(Vector2 a,Vector2 b,float width,Color color)
            {
                var normal=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
                Quad(a+normal,b+normal,b-normal,a-normal,color);
            }
            public void Leaf(Vector2 center,Vector2 direction,float length,float width,Color color)
            {
                var side=new Vector2(-direction.y,direction.x)*width;
                Quad(center-direction*length*.5f,center+side,center+direction*length*.5f,center-side,color);
            }
            public void Arc(Vector2 center,Vector2 radius,float start,float span,float width,Color color,int segments=36)
            {
                for(int i=0;i<segments;i++)
                {
                    float a=start+span*i/segments,b=start+span*(i+1)/segments;
                    Vector2 Point(float angle,float inset) => center+new Vector2(Mathf.Cos(angle)*(radius.x-inset),Mathf.Sin(angle)*(radius.y-inset));
                    Quad(Point(a,0),Point(b,0),Point(b,width),Point(a,width),color);
                }
            }
        }
        sealed class Recoil
        {
            public Transform Target;
            public Vector3 Position,Scale;
            public Quaternion Rotation;
            public float Age,Power,Direction;
        }
        readonly Transform root;
        readonly Camera camera;
        readonly Material material;
        readonly Canvas[] bursts=new Canvas[12],ready=new Canvas[4];
        readonly Recoil[] recoils=new Recoil[8];
        int next;
        public CombatFeedback(Transform parent,Camera camera)
        {
            this.camera=camera;
            root=new GameObject("Combat impact pool").transform; root.SetParent(parent,false);
            material=new Material(Resources.Load<Shader>("CombatFeedback")) {name="Paper impact ink",hideFlags=HideFlags.DontSave};
            for(int i=0;i<bursts.Length;i++) bursts[i]=Create("Impact slot "+i);
            for(int i=0;i<ready.Length;i++) ready[i]=Create("Skill ready aura "+i);
            for(int i=0;i<recoils.Length;i++) recoils[i]=new Recoil();
        }
        Canvas Create(string name)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.transform.SetParent(root,false);
            var mesh=new Mesh {name=name,hideFlags=HideFlags.DontSave}; mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh=mesh; go.GetComponent<MeshRenderer>().sharedMaterial=material;
            go.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            go.GetComponent<MeshRenderer>().receiveShadows=false; go.SetActive(false);
            return new Canvas {Root=go.transform,Mesh=mesh};
        }
        public void Emit(ImpactShape shape,Vector3 position,Color color,float power=1)
        {
            Canvas canvas=null;
            foreach(var candidate in bursts) if(!candidate.Root.gameObject.activeSelf) {canvas=candidate;break;}
            if(canvas==null) canvas=bursts[next++%bursts.Length];
            canvas.Age=0; canvas.Life=shape==ImpactShape.Strike ? .34f : shape==ImpactShape.Skill ? .48f : shape==ImpactShape.Defeat ? .72f : .62f;
            canvas.Shape=shape; canvas.Color=color; canvas.Power=power;
            canvas.Root.position=position; canvas.Root.rotation=camera.transform.rotation; canvas.Root.gameObject.SetActive(true);
            Draw(canvas);
        }
        public void SetReady(int index,Transform hero,bool active)
        {
            if(index<0 || index>=ready.Length) return;
            var canvas=ready[index]; canvas.Follow=hero;
            if(active && !canvas.Root.gameObject.activeSelf) canvas.Age=0;
            canvas.Root.gameObject.SetActive(active && hero);
        }
        public void Kick(Transform target,float power,float direction)
        {
            if(!target) return;
            Recoil recoil=null;
            foreach(var item in recoils) if(item.Target==target) {recoil=item;break;}
            if(recoil==null) foreach(var item in recoils) if(!item.Target) {recoil=item;break;}
            if(recoil==null) return;
            if(!recoil.Target) {recoil.Target=target;recoil.Position=target.localPosition;recoil.Scale=target.localScale;recoil.Rotation=target.localRotation;}
            recoil.Power=power; recoil.Direction=direction; recoil.Age=0;
        }
        public void Tick(float delta)
        {
            delta=Mathf.Min(delta,.05f);
            foreach(var canvas in bursts) if(canvas.Root.gameObject.activeSelf)
            {
                canvas.Age+=delta;
                if(canvas.Age>=canvas.Life) {canvas.Root.gameObject.SetActive(false);continue;}
                Draw(canvas);
            }
            foreach(var canvas in ready) if(canvas.Root.gameObject.activeSelf)
            {
                if(!canvas.Follow) {canvas.Root.gameObject.SetActive(false);continue;}
                canvas.Age+=delta; canvas.Clear();
                canvas.Root.position=canvas.Follow.position+new Vector3(0,1.04f,-.42f); canvas.Root.rotation=camera.transform.rotation;
                float clock=canvas.Age; var ink=Palette.Alpha(Palette.Gold,.5f+.08f*Mathf.Sin(clock*2.4f));
                for(int i=0;i<3;i++)
                {
                    float angle=clock*.75f+i*Mathf.PI*2/3;
                    canvas.Arc(Vector2.zero,new Vector2(.57f,.9f),angle,.9f,.075f,Palette.Alpha(Palette.Ink,.4f),14);
                    canvas.Arc(Vector2.zero,new Vector2(.56f,.89f),angle,.9f,.045f,ink,14);
                    var point=new Vector2(Mathf.Cos(angle)*.56f,Mathf.Sin(angle)*.91f);
                    canvas.Leaf(point,Vector2.up,.14f,.045f,Palette.Alpha(Palette.Paper,.7f));
                }
                for(int i=0;i<4;i++)
                {
                    float t=Mathf.Repeat(clock*.4f+i*.25f,1);
                    canvas.Leaf(new Vector2((i%2==0 ? -1 : 1)*(.3f+.05f*Mathf.Sin(clock+i)),-.6f+1.2f*t),Vector2.up,.13f,.025f,Palette.Alpha(Palette.Gold,Mathf.Sin(t*Mathf.PI)*.65f));
                }
                canvas.Upload();
            }
            foreach(var recoil in recoils) if(recoil.Target)
            {
                recoil.Age+=delta; float t=Mathf.Clamp01(recoil.Age/.27f),pulse=Mathf.Sin(Mathf.PI*Mathf.Min(1,t*2.4f))*(1-t);
                recoil.Target.localPosition=recoil.Position+new Vector3(recoil.Direction*recoil.Power*.27f*pulse,recoil.Power*.07f*pulse,0);
                recoil.Target.localScale=Vector3.Scale(recoil.Scale,new Vector3(1+recoil.Power*.13f*pulse,1-recoil.Power*.18f*pulse,1));
                recoil.Target.localRotation=recoil.Rotation*Quaternion.Euler(0,0,-recoil.Direction*recoil.Power*14*pulse);
                if(t>=1) Restore(recoil);
            }
        }
        void Draw(Canvas c)
        {
            c.Clear(); float t=c.Age/c.Life,ease=1-Mathf.Pow(1-Mathf.Clamp01(t*3.5f),3),fade=Mathf.Pow(1-t,1.35f);
            float size=c.Power; Color color=Palette.Alpha(c.Color,fade),light=Palette.Alpha(Color.Lerp(c.Color,Palette.Paper,.4f),fade*.9f);
            Color ink=Palette.Alpha(Palette.Ink,fade*.75f);
            Vector2 Dir(float angle) => new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            void Ray(Vector2 a,Vector2 b,float width)
            { c.Stroke(a*size,b*size,width*size*1.55f,ink);c.Stroke(a*size,b*size,width*size,color); }
            if(c.Shape==ImpactShape.Strike || c.Shape==ImpactShape.Skill || c.Shape==ImpactShape.Hurt || c.Shape==ImpactShape.Parry)
            {
                bool skill=c.Shape==ImpactShape.Skill,parry=c.Shape==ImpactShape.Parry;
                float reach=(.32f+.72f*ease)*(1-.25f*t);
                Ray(new Vector2(-reach,-reach*.5f),new Vector2(reach,reach*.5f),skill || parry ? .12f : .075f);
                if(skill || parry || c.Shape==ImpactShape.Hurt) Ray(new Vector2(-reach*.65f,reach*.7f),new Vector2(reach*.65f,-reach*.7f),.065f);
                c.Arc(Vector2.zero,Vector2.one*(.18f+.7f*ease)*size,0,Mathf.PI*2,.035f*size,light);
                int count=skill || parry ? 12 : 7;
                for(int i=0;i<count;i++) {var d=Dir(i*Mathf.PI*2/count+.2f);c.Leaf(d*(.2f+ease*.8f)*size,d,(.19f*(1-t)+.03f)*size,.035f*size,light);}
            }
            else if(c.Shape==ImpactShape.Snare)
            {
                for(int band=0;band<3;band++)
                {
                    var center=new Vector2(0,-.4f+band*.4f)*size;
                    var radius=new Vector2(Mathf.Lerp(1.1f,.64f,ease),.21f)*size;
                    c.Arc(center,radius,band*.35f+t,Mathf.PI*2,.075f*size,color);
                    var end=center+new Vector2(radius.x,0);c.Leaf(end,Vector2.up,.35f*size,.09f*size,light);
                }
                for(int side=-1;side<=1;side+=2)
                    Ray(new Vector2(side*.85f,-.7f),new Vector2(side*(.8f-.3f*ease),.75f*ease),.07f);
            }
            else if(c.Shape==ImpactShape.Roots)
            {
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3+.25f;Vector2 previous=Dir(a)*(.8f+.3f*t)*size;
                    for(int p=1;p<=9;p++)
                    { float u=p/9f;var point=Dir(a+u*1.1f)*Mathf.Lerp(1,.12f,u*ease)*size;c.Stroke(previous,point,.07f*size,color);previous=point; }
                    c.Leaf(Dir(a+.55f)*(.46f+.15f*t)*size,Dir(a+1.1f),.38f*size,.11f*size,light);
                }
                c.Arc(Vector2.zero,new Vector2(.9f,.27f)*size,0,Mathf.PI*2,.045f*size,light);
            }
            else if(c.Shape==ImpactShape.Fracture)
            {
                for(int i=0;i<7;i++)
                {
                    var d=Dir(i*Mathf.PI*2/7+.13f);var side=new Vector2(-d.y,d.x);Vector2 previous=d*.08f;
                    for(int p=1;p<=4;p++) {var point=d*(p*.26f*ease)+side*((p%2==0 ? -1 : 1)*.1f);Ray(previous,point,.07f*(1-p*.12f));previous=point;}
                    c.Leaf(d*(.5f+ease*.75f)*size,d,.26f*(1-t)*size,.08f*size,light);
                }
            }
            else if(c.Shape==ImpactShape.Ward || c.Shape==ImpactShape.Block)
            {
                float radius=(.55f+.35f*ease)*size;
                for(int i=0;i<6;i++)
                {
                    var a=Dir(i*Mathf.PI/3+.52f)*radius;var b=Dir((i+1)*Mathf.PI/3+.52f)*radius;
                    c.Stroke(a,b,.11f*size,ink);c.Stroke(a,b,.065f*size,light);
                    if(c.Shape==ImpactShape.Ward) c.Leaf(Dir(i*Mathf.PI/3)*radius*1.2f,Dir(i*Mathf.PI/3),.22f*size,.07f*size,color);
                }
                c.Arc(Vector2.zero,Vector2.one*radius*.72f,0,Mathf.PI*2,.025f*size,color);
            }
            else if(c.Shape==ImpactShape.Bloom)
            {
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.PI/4+t*.65f;var d=Dir(a);
                    c.Leaf((d*(.15f+ease*.55f)+Vector2.up*t*.5f)*size,d,(.5f*(1-t)+.12f)*size,.14f*size,i%2==0 ? color : light);
                }
                c.Arc(new Vector2(0,-.15f)*size,new Vector2(.8f,.24f)*ease*size,0,Mathf.PI*2,.035f*size,light);
            }
            else if(c.Shape==ImpactShape.Pierce)
            {
                for(int i=0;i<5;i++)
                {
                    float y=(i-2)*.18f;
                    Ray(new Vector2(-1.3f*ease,y-.12f),new Vector2(1.25f*ease,y+.12f),i==2 ? .12f : .045f);
                }
                c.Arc(new Vector2(.65f*ease,0)*size,new Vector2(.2f+.3f*ease,.3f+.42f*ease)*size,-Mathf.PI*.5f,Mathf.PI,.06f*size,light);
            }
            else if(c.Shape==ImpactShape.Wave)
            {
                for(int i=0;i<3;i++)
                { float p=Mathf.Clamp01(ease-i*.17f);c.Arc(new Vector2(.25f*p,0)*size,new Vector2(p*1.15f,p*.65f)*size,-.7f,Mathf.PI*1.6f,(.07f-i*.014f)*size,i==0 ? light : color); }
                Ray(new Vector2(-1,.12f)*ease,new Vector2(1.15f,-.12f)*ease,.055f);
            }
            else if(c.Shape==ImpactShape.Drain)
            {
                for(int arm=0;arm<4;arm++)
                {
                    Vector2 previous=Vector2.zero;
                    for(int p=0;p<15;p++)
                    {
                        float u=p/14f,angle=arm*Mathf.PI*.5f+u*2.4f+t*1.8f;
                        var point=Dir(angle)*(.12f+u*(1.1f-.35f*ease))*size;
                        if(p>0)c.Stroke(previous,point,.055f*size,arm%2==0 ? color : light);previous=point;
                    }
                    var mote=Dir(arm*Mathf.PI*.5f+t*2.4f)*(1-.8f*ease)*size;
                    c.Leaf(mote,Vector2.up,.25f*size,.08f*size,light);
                }
            }
            else if(c.Shape==ImpactShape.Charge)
            {
                for(int i=0;i<8;i++) {var d=Dir(i*Mathf.PI/4+t*1.2f);float r=Mathf.Lerp(1.05f,.15f,ease);c.Leaf(d*r*size,d,.35f*size,.08f*size,i%2==0 ? light : color);}
                c.Arc(Vector2.zero,Vector2.one*(.25f+.7f*t)*size,0,Mathf.PI*2,.05f*size,light);
            }
            else if(c.Shape==ImpactShape.Scorch)
            {
                c.Arc(new Vector2(0,-.45f)*size,new Vector2(.68f,.22f)*size,0,Mathf.PI*2,.045f*size,color);
                for(int i=0;i<10;i++)
                {
                    float x=Mathf.Sin(i*2.4f)*(.55f-.15f*ease),y=-.25f+ease*(.4f+i%3*.2f)+t*.55f;
                    c.Leaf(new Vector2(x,y)*size,Vector2.up,(.5f+i%3*.12f)*(1-t)*size,.09f*size,i%3==0 ? light : color);
                }
            }
            else if(c.Shape==ImpactShape.Defeat)
            {
                c.Arc(new Vector2(0,-.4f)*size,new Vector2(.25f+ease,.12f+.18f*ease)*size,0,Mathf.PI*2,.045f*size,color);
                for(int i=0;i<18;i++)
                {
                    var d=Dir(i*2.4f);var point=d*(.12f+ease*(.6f+i%4*.14f));point.y+=.35f*Mathf.Sin(t*Mathf.PI)-.55f*t*t;
                    var tint=i%3==0 ? light : Palette.Alpha(Color.Lerp(Palette.Ink,c.Color,.15f+i%3*.17f),fade);
                    c.Leaf(point*size,Dir(i*1.7f+t*3),(.24f+.045f*(i%3))*(1-t)*size,.1f*(1-t)*size,tint);
                }
            }
            else
            {
                bool fire=c.Shape==ImpactShape.Flame,broken=c.Shape==ImpactShape.Shatter;
                c.Arc(Vector2.zero,new Vector2(1,.55f)*(.12f+ease)*size,0,Mathf.PI*2,.065f*(1-t)*size,color);
                if(!broken) c.Arc(Vector2.zero,Vector2.one*(.12f+ease*.7f)*size,.2f,Mathf.PI*1.7f,.035f*size,light);
                for(int i=0;i<14;i++)
                {
                    var d=Dir(i*2.4f);var center=d*(.12f+ease*(.6f+i%3*.14f));
                    if(fire) center.y+=t*.85f;
                    else center.y-=t*t*.35f;
                    c.Leaf(center*size,fire ? Vector2.up : d,(fire ? .48f : broken ? .3f : .28f)*(1-t)*size,(broken ? .08f : .06f)*size,i%3==0 ? light : color);
                }
            }
            c.Upload();
        }
        static void Restore(Recoil recoil)
        {
            if(recoil.Target) {recoil.Target.localPosition=recoil.Position;recoil.Target.localScale=recoil.Scale;recoil.Target.localRotation=recoil.Rotation;}
            recoil.Target=null;
        }
        public void Clear()
        {
            foreach(var canvas in bursts) canvas.Root.gameObject.SetActive(false);
            foreach(var canvas in ready) canvas.Root.gameObject.SetActive(false);
            foreach(var recoil in recoils) Restore(recoil);
        }
        public void Dispose()
        {
            foreach(var canvas in bursts) Destroy(canvas.Mesh);
            foreach(var canvas in ready) Destroy(canvas.Mesh);
            Destroy(material); if(root) Destroy(root.gameObject);
        }
        static void Destroy(UnityEngine.Object obj) {if(Application.isPlaying) UnityEngine.Object.Destroy(obj);else UnityEngine.Object.DestroyImmediate(obj);}
    }
}
