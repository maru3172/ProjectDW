using System;
using System.Collections.Generic;
using ProjectDW.Combat;
using UnityEngine;

namespace ProjectDW.Presentation
{
    public readonly struct ReactionFeedbackProfile
    {
        public readonly float Scale,Density,Depth,Speed,Recoil,Life,Sound,BaseShare,Concentration;
        public readonly int Droplets;
        public readonly bool Pure;
        public ReactionFeedbackProfile(MixReaction reaction)
        {
            if(reaction==null)throw new ArgumentNullException(nameof(reaction));
            float fullness=Mathf.Clamp01((float)reaction.Fullness);
            Pure=reaction.IsPure;BaseShare=Pure ? 1 : Mathf.Clamp01((float)reaction.BaseRatio);
            float cohesion=Pure ? 1 : Mathf.Abs(BaseShare*2-1);
            // Keep composition and each pair's share of the consumed full gauge separate.
            Concentration=fullness*(Pure ? 1 : Mathf.Max(BaseShare,1-BaseShare));
            var recipe=reaction.Recipe;
            float budget=Mathf.Max(1,recipe.Damage+recipe.Healing+recipe.Shield*.8f+(recipe.StopsCharge ? 10 : 0));
            float output=(reaction.Damage+reaction.Healing+reaction.Shield*.8f+(float)reaction.PrimaryControl*10)/budget;
            float potency=Mathf.Clamp01(output/1.5f);
            float leading=Pure ? 1 : Mathf.Max(BaseShare,1-BaseShare);
            float size=.72f+.8f*leading*leading+.05f*potency+.08f*cohesion+(Pure ? .3f : 0);
            Scale=Mathf.Clamp(size*(.55f+.45f*Mathf.Pow(fullness,1.6f)),.45f,1.95f);
            Density=Mathf.Clamp(.2f+.7f*fullness+.1f*cohesion+(Pure ? .1f : 0),.25f,1.15f);
            Depth=Mathf.Clamp01(.2f+.6f*fullness+.1f*cohesion+(Pure ? .1f : 0));
            Speed=.75f+.35f*fullness+(Pure ? .1f : 0);
            Recoil=.95f+.55f*Concentration+.22f*potency+(Pure ? .40f : 0);
            Life=.4f+.2f*fullness+(Pure ? .10f : 0);
            Sound=Mathf.Clamp01(.4f+.5f*fullness+(Pure ? .1f : 0));
            Droplets=Mathf.RoundToInt(6+18*fullness+4*cohesion+(Pure ? 6 : 0));
        }
        public Color Tint(Color pigment)
        {
            Color.RGBToHSV(pigment,out float hue,out float saturation,out float value);
            if(saturation>.08f)pigment=Color.HSVToRGB(hue,Mathf.Min(.86f,saturation*1.5f+.06f),value);
            var wet=Color.Lerp(Palette.Paper,pigment,.58f+.42f*Depth);
            return Color.Lerp(wet,Palette.Ink,.09f*Depth);
        }
        public static float SupportScale(int amount,bool pure)
            =>(.55f+.5f*Mathf.Sqrt(Mathf.Clamp01(amount/20f)))*(pure ? 1.08f : 1);
    }
    internal enum ImpactShape { Strike, Skill, Blast, Flame, Scorch, Roots, Snare, Fracture, Bloom, Drain, Ward, Wave, Pierce, Charge, Hurt, Block, Parry, Shatter, Defeat, Counter, Passive, Spread, Coat }
    internal enum ImpactMotion { Hit, Critical, Counter, Block, Parry }

    // One dynamic mesh per event, with a fixed pool. Feedback never changes game time or input.
    internal sealed class CombatFeedback : IDisposable
    {
        sealed class Canvas
        {
            public Transform Root,Follow;
            public Mesh Mesh;
            public readonly List<Vector3> Vertices=new List<Vector3>(2048);
            public readonly List<Color> Colors=new List<Color>(2048);
            public readonly List<Vector3> UVs=new List<Vector3>(2048);
            public readonly List<int> Triangles=new List<int>(4096);
            public float Age,Life,Power,BurstLife,ResidualLife;
            public Color Color;
            public ImpactShape Shape;
            public int Seed;
            public bool Critical;
            public bool HasMix,Pure;
            public float Density=1,Speed=1,BaseShare=1;
            public int Droplets;
            public Color BaseTint,FinishTint;
            public void Clear() { Vertices.Clear(); Colors.Clear(); UVs.Clear(); Triangles.Clear(); }
            public void Upload() { Mesh.Clear(); Mesh.SetVertices(Vertices); Mesh.SetColors(Colors); Mesh.SetUVs(0,UVs); Mesh.SetTriangles(Triangles,0); Mesh.RecalculateBounds(); }
            public void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
            {
                int n=Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
                for(int i=0;i<4;i++) { Colors.Add(color);UVs.Add(Vector3.zero); }
                Triangles.Add(n); Triangles.Add(n+1); Triangles.Add(n+2); Triangles.Add(n); Triangles.Add(n+2); Triangles.Add(n+3);
            }
            public void Stamp(Vector2 center,Vector2 size,float angle,int cell,Color color)
            {
                float a=angle*Mathf.Deg2Rad;var x=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*size.x*.5f;var y=new Vector2(-Mathf.Sin(a),Mathf.Cos(a))*size.y*.5f;
                int n=Vertices.Count;Quad(center-x-y,center+x-y,center+x+y,center-x+y,color);
                int column=cell%4,row=3-cell/4;const float inset=.005f;
                float u=column*.25f+inset,v=row*.25f+inset,edge=.25f-inset*2;
                UVs[n]=new Vector3(u,v,1);UVs[n+1]=new Vector3(u+edge,v,1);UVs[n+2]=new Vector3(u+edge,v+edge,1);UVs[n+3]=new Vector3(u,v+edge,1);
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
            public float Age,Power,Direction,Hold;
            public ImpactMotion Motion;
            public Transform FaceTarget,Expression;
            public Transform[] Eyes=Array.Empty<Transform>();
            public Vector3[] EyeScales=Array.Empty<Vector3>();
        }
        readonly Transform root;
        readonly Camera camera;
        readonly Material material;
        readonly Canvas[] bursts=new Canvas[12],ready=new Canvas[4],spent=new Canvas[4];
        readonly Recoil[] recoils=new Recoil[8];
        int next,serial;
        Canvas lastEmitted;
        public CombatFeedback(Transform parent,Camera camera)
        {
            this.camera=camera;
            root=new GameObject("Combat impact pool").transform; root.SetParent(parent,false);
            material=new Material(Resources.Load<Shader>("CombatFeedback")) {name="Paper impact ink",hideFlags=HideFlags.DontSave};
            material.SetTexture("_MainTex",Resources.Load<Texture2D>("PaintImpactAtlas-wet-v2"));
            for(int i=0;i<bursts.Length;i++) bursts[i]=Create("Impact slot "+i);
            for(int i=0;i<ready.Length;i++) ready[i]=Create("Skill ready aura "+i);
            for(int i=0;i<spent.Length;i++) spent[i]=Create("Ordinary action spent "+i);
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
            canvas.Age=0; canvas.Life=shape==ImpactShape.Strike ? .34f : shape==ImpactShape.Spread ? .34f : shape==ImpactShape.Coat ? .46f : shape==ImpactShape.Skill ? .48f : shape==ImpactShape.Defeat ? .72f : .62f;
            canvas.BurstLife=canvas.Life;canvas.ResidualLife=0;
            canvas.Shape=shape; canvas.Color=color; canvas.Power=power;
            canvas.Critical=false;canvas.Follow=null;canvas.HasMix=false;canvas.Pure=false;canvas.Density=canvas.Speed=1;lastEmitted=canvas;
            canvas.Seed=++serial;
            canvas.Root.position=position; canvas.Root.rotation=camera.transform.rotation; canvas.Root.gameObject.SetActive(true);
            Draw(canvas);
        }
        public void EmitCritical(ImpactShape shape,Vector3 position,Color color,float power)
        {Emit(shape,position,color,power);lastEmitted.Critical=true;Draw(lastEmitted);}
        public void EmitReaction(ImpactShape shape,Vector3 position,Color color,MixReaction reaction,float power,bool critical)
        {
            var profile=new ReactionFeedbackProfile(reaction);
            Emit(shape,position,profile.Tint(color),power);
            var canvas=lastEmitted;canvas.HasMix=true;canvas.Pure=profile.Pure;canvas.Critical=critical;
            canvas.Density=profile.Density;canvas.Speed=profile.Speed;canvas.Life=profile.Life;
            canvas.BurstLife=profile.Life;
            if(Flowing(shape)){canvas.ResidualLife=.75f+.45f*profile.Density;canvas.Life+=canvas.ResidualLife;}
            canvas.BaseShare=profile.BaseShare;canvas.Droplets=profile.Droplets;
            canvas.BaseTint=profile.Tint(Palette.PigmentColor(reaction.BaseColor));
            canvas.FinishTint=profile.Tint(Palette.PigmentColor(reaction.FinishColor));
            Draw(canvas);
        }
        public void EmitPassive(Transform actor,Color color)
        {
            if(!actor)return;
            Emit(ImpactShape.Passive,actor.position+new Vector3(-.52f,1.75f,-.62f),color,.85f);
            lastEmitted.Follow=actor;
        }
        public void SetReady(int index,Transform hero,bool active)
        {
            if(index<0 || index>=ready.Length) return;
            var canvas=ready[index]; canvas.Follow=hero;
            if(active && !canvas.Root.gameObject.activeSelf) canvas.Age=0;
            canvas.Root.gameObject.SetActive(active && hero);
        }
        public void SetSpent(int index,Transform hero,bool active)
        {
            if(index<0 || index>=spent.Length) return;
            var canvas=spent[index];canvas.Follow=hero;
            if(active && !canvas.Root.gameObject.activeSelf)canvas.Age=0;
            canvas.Root.gameObject.SetActive(active && hero);
        }
        public bool IsSpent(int index)=>index>=0 && index<spent.Length && spent[index].Root.gameObject.activeSelf;
        public static Mesh CreateStampMesh(int cell,string name)
        {
            var canvas=new Canvas {Mesh=new Mesh {name=name,hideFlags=HideFlags.DontSave}};
            canvas.Stamp(Vector2.zero,Vector2.one,0,cell,Color.white);canvas.Upload();return canvas.Mesh;
        }
        public void Kick(Transform target,float power,float direction)
        {KickAs(target,power,direction,ImpactMotion.Hit);}
        public void KickAs(Transform target,float power,float direction,ImpactMotion motion)
        {
            if(!target) return;
            Recoil recoil=null;
            foreach(var item in recoils) if(item.Target==target) {recoil=item;break;}
            if(recoil==null) foreach(var item in recoils) if(!item.Target) {recoil=item;break;}
            if(recoil==null) return;
            if(!recoil.Target) {recoil.Target=target;recoil.Position=target.localPosition;recoil.Scale=target.localScale;recoil.Rotation=target.localRotation;}
            if(recoil.FaceTarget!=target)
            {
                recoil.FaceTarget=target;recoil.Expression=target.Find("Hurt expression");
                var eyes=new List<Transform>();
                foreach(var part in target.GetComponentsInChildren<Transform>(true))
                    if(part.name=="Eye" || part.name=="Creature eye" || part.name=="Ink pupil" || part.name=="Amber eye")eyes.Add(part);
                recoil.Eyes=eyes.ToArray();recoil.EyeScales=new Vector3[eyes.Count];
                for(int i=0;i<eyes.Count;i++)recoil.EyeScales[i]=eyes[i].localScale;
            }
            recoil.Power=power; recoil.Direction=direction; recoil.Age=0;
            recoil.Motion=motion;
            bool hurt=motion==ImpactMotion.Hit || motion==ImpactMotion.Critical;
            recoil.Hold=hurt ? Mathf.Lerp(.075f,.115f,Mathf.InverseLerp(.6f,1.8f,power)) : Mathf.Lerp(.018f,.045f,Mathf.InverseLerp(.6f,1.8f,power));
            if(motion==ImpactMotion.Critical)recoil.Hold+=.035f;
            if(motion==ImpactMotion.Parry)recoil.Hold+=.035f;
            if(motion==ImpactMotion.Block)recoil.Hold+=.02f;
            Pose(recoil,1);
        }
        public void Tick(float delta)
        {
            delta=Mathf.Min(delta,.05f);
            foreach(var canvas in bursts) if(canvas.Root.gameObject.activeSelf)
            {
                canvas.Age+=delta;
                if(canvas.Age>=canvas.Life) {canvas.Root.gameObject.SetActive(false);continue;}
                if(canvas.Shape==ImpactShape.Passive && canvas.Follow)canvas.Root.position=canvas.Follow.position+new Vector3(-.52f,1.75f,-.62f);
                Draw(canvas);
            }
            foreach(var canvas in ready) if(canvas.Root.gameObject.activeSelf)
            {
                if(!canvas.Follow) {canvas.Root.gameObject.SetActive(false);continue;}
                canvas.Age+=delta;canvas.Clear();float clock=canvas.Age;
                canvas.Root.position=canvas.Follow.position+new Vector3(0,1.02f,-.42f);canvas.Root.rotation=camera.transform.rotation;
                bool onlySkill=spent[Array.IndexOf(ready,canvas)].Root.gameObject.activeSelf;
                float emphasis=onlySkill ? 1.35f : 1;
                for(int i=0;i<5;i++)
                {
                    float t=Mathf.Repeat(clock*.28f+i*.2f,1),side=i%2==0 ? -1 : 1;
                    var point=new Vector2(side*(.43f+.06f*Mathf.Sin(clock+i)),-.68f+t*1.55f);
                    canvas.Stamp(point,new Vector2(.16f,.27f)*(1+.1f*Mathf.Sin(clock*2+i)),side*15,8+i%4,Palette.Alpha(Palette.SkillResource,Mathf.Min(1,Mathf.Sin(t*Mathf.PI)*.75f*emphasis)));
                }
                canvas.Stamp(new Vector2(-.42f,.02f),new Vector2(.36f,1.5f),-15,9,Palette.Alpha(Palette.SkillResource,.35f*emphasis));
                canvas.Stamp(new Vector2(.43f,.05f),new Vector2(.34f,1.45f),12,10,Palette.Alpha(Palette.SkillResource,.32f*emphasis));
                canvas.Upload();
            }
            foreach(var canvas in spent) if(canvas.Root.gameObject.activeSelf)
            {
                if(!canvas.Follow) {canvas.Root.gameObject.SetActive(false);continue;}
                canvas.Age+=delta;canvas.Clear();
                canvas.Root.position=canvas.Follow.position+new Vector3(.15f,.15f,-.76f);canvas.Root.rotation=camera.transform.rotation;
                if(canvas.Age<.42f)for(int i=0;i<3;i++)
                {
                    float t=canvas.Age/.42f,a=i*2.4f;
                    canvas.Stamp(new Vector2(Mathf.Cos(a)*(.18f+.3f*t),.04f+Mathf.Sin(a)*(.12f+.2f*t)),new Vector2(.075f,.12f),i*43,8+i,Palette.Alpha(Palette.Paper,(1-t)*.8f));
                }
                canvas.Upload();
            }
            foreach(var recoil in recoils) if(recoil.Target)
            {
                bool hurt=recoil.Motion==ImpactMotion.Hit || recoil.Motion==ImpactMotion.Critical;
                recoil.Age+=delta;float t=Mathf.Clamp01((recoil.Age-recoil.Hold)/(hurt ? .27f : .24f));
                float pulse=recoil.Age<recoil.Hold ? 1 : hurt ? (1-t)*(1-t) : Mathf.Cos(t*8)*Mathf.Exp(-t*5);
                Pose(recoil,pulse);
                if(t>=1) Restore(recoil);
            }
        }
        static void Pose(Recoil recoil,float pulse)
        {
            var target=recoil.Target;
            PoseFace(recoil,recoil.Motion==ImpactMotion.Block || recoil.Motion==ImpactMotion.Parry ? 0 : Mathf.Clamp01(pulse));
            if(recoil.Motion==ImpactMotion.Block)
            {
                target.localPosition=recoil.Position+Vector3.right*(recoil.Direction*recoil.Power*.12f*pulse);
                target.localScale=recoil.Scale;
                target.localRotation=recoil.Rotation*Quaternion.Euler(0,0,-recoil.Direction*recoil.Power*4*pulse);
                return;
            }
            if(recoil.Motion==ImpactMotion.Parry)
            {
                target.localPosition=recoil.Position+new Vector3(-recoil.Direction*recoil.Power*.15f*pulse,recoil.Power*.05f*pulse,0);
                target.localScale=recoil.Scale;
                target.localRotation=recoil.Rotation*Quaternion.Euler(0,0,recoil.Direction*recoil.Power*14*pulse);
                return;
            }
            if(recoil.Motion==ImpactMotion.Counter)
            {
                target.localPosition=recoil.Position+new Vector3(recoil.Direction*recoil.Power*.3f*pulse,recoil.Power*.12f*pulse,0);
                target.localScale=recoil.Scale;
                target.localRotation=recoil.Rotation*Quaternion.Euler(0,0,-recoil.Direction*recoil.Power*18*pulse);
                return;
            }
            bool heavy=recoil.Motion==ImpactMotion.Critical;
            float shudder=Mathf.Sin(recoil.Age*85)*.025f*pulse;
            target.localPosition=recoil.Position+new Vector3(recoil.Direction*(recoil.Power*(heavy ? .33f : .24f)*pulse+shudder),-.055f*recoil.Power*pulse,0);
            target.localScale=recoil.Scale;
            target.localRotation=recoil.Rotation*Quaternion.Euler(0,0,-recoil.Direction*(Mathf.Min(recoil.Power,2)*(heavy ? 6 : 4.5f)*pulse+shudder*45));
        }
        static void PoseFace(Recoil recoil,float pain)
        {
            for(int i=0;i<recoil.Eyes.Length;i++)if(recoil.Eyes[i])
                recoil.Eyes[i].localScale=Vector3.Scale(recoil.EyeScales[i],new Vector3(1,1-.6f*pain,1));
            if(recoil.Expression)
            {
                recoil.Expression.gameObject.SetActive(pain>.12f);
                recoil.Expression.localScale=Vector3.one*Mathf.Clamp01(pain*2);
            }
        }
        static float Noise(int seed) => Mathf.Repeat(Mathf.Sin(seed*12.9898f+78.233f)*43758.55f,1);
        static bool Flowing(ImpactShape shape)=>shape==ImpactShape.Wave || shape==ImpactShape.Flame || shape==ImpactShape.Scorch || shape==ImpactShape.Roots || shape==ImpactShape.Snare || shape==ImpactShape.Bloom || shape==ImpactShape.Drain || shape==ImpactShape.Pierce || shape==ImpactShape.Charge;
        void DrawResidual(Canvas c)
        {
            float release=c.BurstLife+c.ResidualLife*.18f;
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(release,c.Life,c.Age));
            int strands=c.Pure ? 5 : 3;
            for(int i=0;i<strands;i++)
            {
                float start=.10f+i*.045f;if(c.Age<start)continue;
                float age=Mathf.Clamp01((c.Age-start)/(c.Life-start));
                float spread=(i-(strands-1)*.5f)*.13f;
                var tint=c.Pure || i<Mathf.RoundToInt(strands*c.BaseShare) ? c.BaseTint : c.FinishTint;
                for(int s=0;s<3;s++)
                {
                    float flow=Mathf.Max(0,age-s*.075f);Vector2 p;float angle;
                    if(c.Shape==ImpactShape.Flame || c.Shape==ImpactShape.Scorch){p=new Vector2(spread+Mathf.Sin(flow*4+i)*.08f,.1f+flow*1.45f);angle=5+spread*25;}
                    else if(c.Shape==ImpactShape.Wave || c.Shape==ImpactShape.Pierce){p=new Vector2(.2f+flow*1.45f,spread-flow*flow*.45f);angle=80+flow*18;}
                    else if(c.Shape==ImpactShape.Drain || c.Shape==ImpactShape.Charge || c.Shape==ImpactShape.Bloom){float a=i*2.4f+flow*2;p=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.65f-flow*.45f)+Vector2.up*(flow*.28f);angle=a*Mathf.Rad2Deg;}
                    else {p=new Vector2(spread+Mathf.Sin(flow*3+i)*.08f,-.12f-flow*.7f);angle=spread*25;}
                    float width=(.075f+.035f*c.Density)*(1-age*.65f),length=.30f+.28f*(1-age);
                    var color=Palette.Alpha(tint,fade*(.68f-s*.15f)*Mathf.SmoothStep(0,1,Mathf.Clamp01((c.Age-start)/.12f)));
                    c.Stamp(p*c.Power,new Vector2(width,length)*c.Power,angle,8+i%4,color);
                }
            }
        }
        void Draw(Canvas c)
        {
            c.Clear();bool residual=c.HasMix && c.ResidualLife>0;
            if(residual && c.Age>=c.BurstLife){DrawResidual(c);c.Upload();return;}
            float t=Mathf.Clamp01(c.Age/(residual ? c.BurstLife : c.Life)),size=c.Power;
            float pop=1-Mathf.Pow(1-Mathf.Clamp01(t*5*c.Speed),3),fade=Mathf.Pow(1-t,1.65f);
            Color color=Palette.Alpha(c.Color,fade),light=Palette.Alpha(Color.Lerp(c.Color,Palette.Paper,.18f),fade*.8f);
            int seed=c.Seed*97;float tilt=-22+Noise(seed)*44;
            bool normal=c.Shape==ImpactShape.Strike,skill=c.Shape==ImpactShape.Skill;
            bool guard=c.Shape==ImpactShape.Ward || c.Shape==ImpactShape.Block;
            bool fire=c.Shape==ImpactShape.Flame || c.Shape==ImpactShape.Scorch;
            bool roots=c.Shape==ImpactShape.Roots || c.Shape==ImpactShape.Snare;
            bool healing=c.Shape==ImpactShape.Bloom || c.Shape==ImpactShape.Drain || c.Shape==ImpactShape.Charge;
            bool piercing=c.Shape==ImpactShape.Pierce || c.Shape==ImpactShape.Fracture;
            bool dying=c.Shape==ImpactShape.Defeat;
            void Stamp(Vector2 p,Vector2 scale,float rotation,int cell,Color tint)=>c.Stamp(p*size,scale*size,rotation,cell,tint);
            Color PigmentTint(int index,int count) => !c.HasMix ? c.Color : c.Pure || index<Mathf.RoundToInt(count*c.BaseShare) ? c.BaseTint : c.FinishTint;
            if(c.Shape==ImpactShape.Block || c.Shape==ImpactShape.Parry)
            {
                // A clean contact glint, not a paint explosion. Paint belongs to the counter's hit.
                float glint=Mathf.Pow(1-t,3),reach=(c.Critical ? .34f : .25f)*size;
                var tint=Palette.Alpha(c.Color,glint);
                c.Stroke(new Vector2(-reach*.5f,0),new Vector2(reach*.5f,0),.035f*size,tint);
                c.Stroke(new Vector2(0,-reach*.65f),new Vector2(0,reach*.65f),.025f*size,tint);
                c.Arc(Vector2.zero,new Vector2(reach*.7f,reach),-.8f,1.6f,.025f*size,tint,12);
                c.Upload();return;
            }
            if(c.Shape==ImpactShape.Spread || c.Shape==ImpactShape.Coat)
            {
                bool coating=c.Shape==ImpactShape.Coat;
                for(int i=0;i<(coating ? 4 : 2);i++)
                {
                    float angle=Noise(seed+i*23)*Mathf.PI*2;
                    var point=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(coating ? .35f : .14f)*pop;
                    float blot=(coating ? .72f : 1.1f)*(1-t*.35f)*pop;
                    Stamp(point+Vector2.down*(t*.12f),new Vector2(blot,blot*(coating ? 1.1f : .7f)),angle*Mathf.Rad2Deg,i%4,Palette.Alpha(c.Color,fade));
                }
                int drops=coating ? 8 : 16;
                for(int i=0;i<drops;i++)
                {
                    float a=Noise(seed+i*31)*Mathf.PI*2,n=Noise(seed+i*17);
                    var point=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.15f+pop*(coating ? .48f : 1.1f)*( .65f+n*.55f));point.y-=t*t*.3f;
                    Stamp(point,new Vector2(.13f,.23f)*(1-t*.5f),a*Mathf.Rad2Deg-90,8+i%4,Palette.Alpha(c.Color,fade));
                }
                c.Upload();return;
            }
            if(c.Shape==ImpactShape.Passive)
            {
                // A brief gold paint seal belongs to the actor, distinct from the teal ready aura.
                float seal=Mathf.Sin(Mathf.Min(1,t*3)*Mathf.PI*.5f)*(1-t*.35f);
                Stamp(Vector2.zero,Vector2.one*(.61f*seal),tilt,12,Palette.Alpha(Palette.Ink,fade*.9f));
                Stamp(Vector2.zero,Vector2.one*(.5f*seal),tilt,12,Palette.Alpha(Palette.Gold,fade));
                Stamp(Vector2.zero,new Vector2(.15f,.3f)*seal,-25,9,Palette.Alpha(c.Color,fade));
                for(int i=0;i<5;i++)
                {
                    float a=i*2.4f+t*1.3f,r=.18f+pop*.29f;
                    Stamp(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,new Vector2(.075f,.17f)*(1-t*.6f),a*Mathf.Rad2Deg-90,8+i%4,Palette.Alpha(Palette.Gold,fade));
                }
                c.Upload();return;
            }
            // The contact is a dense wet blot, followed by uneven bristle fans and ballistic drops.
            if(!guard || c.Pure)
            {
                int core=c.Pure ? 4 : normal ? 1 : skill ? 2 : healing ? 2 : 3;
                for(int i=0;i<core;i++)
                {
                    float a=Noise(seed+i*13)*Mathf.PI*2;var point=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(i*.12f);
                    float spread=(.55f+pop*.85f)*(1-t*.35f)*(i==0 ? 1 : .72f)*(.8f+.2f*c.Density);
                    if(c.Pure)spread*=1+.14f*Mathf.Exp(-c.Age*14);
                    int cell=healing ? 12+(seed+i)%4 : (seed+i)%4;
                    var ink=dying ? Color.Lerp(Palette.Ink,c.Color,.16f+i*.16f) : c.Color;
                    float twist=tilt+(Noise(seed+i*47)-.5f)*230;
                    var lobe=new Vector2(spread,spread*(.8f+Noise(seed+i*19)*.38f));
                    Stamp(point+new Vector2(.025f,-.025f),lobe*1.09f,twist,cell,Palette.Alpha(Color.Lerp(ink,Palette.Ink,.35f),fade*.7f));
                    Stamp(point,lobe,twist,cell,Palette.Alpha(ink,Mathf.Min(1,fade*(.75f+.5f*c.Density))));
                }
            }
            bool restrained=c.Shape==ImpactShape.Parry || c.Shape==ImpactShape.Counter || c.Shape==ImpactShape.Block;
            int fans=normal ? 1 : skill || restrained ? 2 : guard ? 3 : 4;
            for(int i=0;i<fans;i++)
            {
                float n=Noise(seed+i*29),angle=tilt+(n-.5f)*150;
                var position=new Vector2((n-.5f)*.3f,(Noise(seed+i*17)-.5f)*.28f);
                var scale=new Vector2((normal ? 1.6f : skill ? 1.9f : 1.5f)*(.7f+.3f*pop),.48f*(1-t*.5f));
                int cell=4+(seed+i)%4;
                if(piercing) {angle=c.Shape==ImpactShape.Pierce ? tilt*.3f : -48+i*45+(n-.5f)*28;scale=new Vector2((c.Shape==ImpactShape.Pierce ? 2.6f : 1.8f)*pop*(.9f+n*.2f),.38f);cell=8+(seed+i)%4;position.x+=c.Shape==ImpactShape.Pierce ? t*.55f : 0;}
                else if(fire){angle=70+n*35;scale=new Vector2(.8f+pop*.7f,.45f);position.y+=t*.65f;cell=8+(seed+i)%4;}
                else if(roots){angle=-65+i*43+t*25+(n-.5f)*24;float radius=c.Shape==ImpactShape.Snare ? Mathf.Lerp(.8f,.18f,pop) : Mathf.Lerp(.2f,.75f,pop);position=new Vector2(Mathf.Sin(i*2.4f+n*.4f)*radius,-.15f);scale=new Vector2(.9f+n*.35f,.48f);}
                else if(c.Shape==ImpactShape.Wave){angle=-18+i*12;position=new Vector2(-.35f+pop*.45f,(i-fans*.5f)*.18f);scale=new Vector2(1.8f+.3f*pop,.55f);cell=i%2==0 ? 5 : 7;}
                else if(healing){angle=n*360+t*35;position.y+=t*.45f;scale=Vector2.one*(.55f+.35f*pop);cell=12+(seed+i)%4;}
                else if(guard){angle=-80+i*80;position=new Vector2(Mathf.Sin(i*2.1f)*.53f,Mathf.Cos(i*2.1f)*.45f);scale=new Vector2(1.25f,.42f);}
                else if(c.Shape==ImpactShape.Parry){angle=-50+i*24;position=new Vector2(-.25f+pop*.65f,(i-1.5f)*.15f);scale=new Vector2(1.6f,.3f);cell=8+(seed+i)%4;}
                else if(c.Shape==ImpactShape.Counter){angle=-28+i*12;position=new Vector2(pop*.4f,-.12f+pop*.25f);scale=new Vector2(2.1f,.38f);cell=8+(seed+i)%4;}
                else if(dying){position.y-=t*.5f;scale*=.75f;}
                if(c.HasMix)scale.y*=.8f+.3f*c.Density;
                Stamp(position,scale,angle,cell,c.HasMix && !guard ? Palette.Alpha(PigmentTint(i,fans),fade) : i%2==0 ? color : light);
            }
            int count=c.HasMix ? c.Droplets : normal ? 9 : skill ? 16 : c.Shape==ImpactShape.Parry ? 8 : c.Shape==ImpactShape.Counter ? 10 : guard ? 6 : c.Shape==ImpactShape.Shatter ? 12 : 24;
            if(c.Pure && c.Age>.07f)
            {
                // One concentrated burst pushes a short, irregular crown of heavy paint outward.
                float wave=Mathf.Clamp01((c.Age-.07f)/.24f),crown=Mathf.Sin(wave*Mathf.PI)*(1-wave*.4f);
                for(int i=0;i<6;i++)
                {
                    float a=Noise(seed+i*61)*Mathf.PI*2;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    var point=d*(.28f+wave*(.65f+Noise(seed+i*43)*.25f));point.y-=wave*wave*.2f;
                    Stamp(point,new Vector2(.20f,.48f)*(.75f+Noise(seed+i*17)*.3f),a*Mathf.Rad2Deg-90,8+i%4,Palette.Alpha(c.BaseTint,crown*.9f));
                }
            }
            if(!guard && !healing && !dying)
                for(int i=0;i<(normal ? 2 : skill ? 3 : 5);i++)
                {
                    float a=Noise(seed+i*41+7)*Mathf.PI*2;
                    var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    var point=d*(.12f+pop*(.35f+Noise(seed+i*23)*.32f));point.y-=t*t*.3f;
                    Stamp(point,new Vector2(.07f,.22f+.18f*(1-pop))*(1-t*.6f),a*Mathf.Rad2Deg-90,9,Palette.Alpha(PigmentTint(i,5),fade*.6f));
                }
            for(int i=0;i<count;i++)
            {
                float n=Noise(seed+i*37+11),a=Noise(seed+i*71+3)*Mathf.PI*2;
                var direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));float speed=.65f+n*.85f;
                var point=direction*(.14f+pop*speed*c.Speed);point.y-=t*t*.75f;
                if(fire)point.y+=t*(.7f+n*.8f);
                if(c.Shape==ImpactShape.Scorch){point.x*=.48f;point.y+=pop*.4f;}
                if(c.Shape==ImpactShape.Pierce){point.x=.1f+pop*(.8f+n*.9f);point.y=direction.y*.4f-t*t*.3f;}
                if(c.Shape==ImpactShape.Drain || c.Shape==ImpactShape.Charge){float radius=Mathf.Lerp(1,.15f,pop);a+=t*2.4f;point=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;}
                if(c.Shape==ImpactShape.Bloom)point.y+=t*.6f;
                if(c.Shape==ImpactShape.Wave){point.x+=pop*.35f;point.y*=.45f;}
                if(roots)point*=new Vector2(.8f,.65f);
                if(guard)point*=.7f;
                if(c.Shape==ImpactShape.Parry){point.x=Mathf.Abs(point.x)*1.15f;point.y+=pop*.2f;}
                if(c.Shape==ImpactShape.Counter){point.x=.2f+pop*(.6f+n);point.y=direction.y*.45f+pop*.3f;}
                if(dying)point.y-=t*.5f;
                float width=(.11f+n*.2f)*(1-t*.7f)*(c.HasMix ? .8f+.3f*c.Density : 1),stretch=1+(1-pop)*2.5f;
                var scale=new Vector2(width,width*(fire ? stretch*1.7f : stretch));
                var tint=c.HasMix ? Palette.Alpha(PigmentTint(i,count),fade) : dying ? Palette.Alpha(Color.Lerp(Palette.Ink,c.Color,n*.65f),fade) : i%4==0 ? light : color;
                Stamp(point,scale,a*Mathf.Rad2Deg-90+i*17,8+(seed+i)%4,tint);
            }
            if(c.Critical)
            {
                for(int i=0;i<(restrained || guard ? 2 : 5);i++)
                {
                    float a=Noise(seed+i*53)*Mathf.PI*2;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    Stamp(d*(.2f+pop*.85f),new Vector2(.25f,.55f)*(1-t*.6f),a*Mathf.Rad2Deg-90,8+(seed+i)%4,Palette.Alpha(Color.Lerp(c.Color,Palette.Paper,.4f),fade*.9f));
                }
            }
            if(residual)DrawResidual(c);
            c.Upload();
        }
        static void Restore(Recoil recoil)
        {
            PoseFace(recoil,0);
            if(recoil.Target) {recoil.Target.localPosition=recoil.Position;recoil.Target.localScale=recoil.Scale;recoil.Target.localRotation=recoil.Rotation;}
            recoil.Target=null;
        }
        public void Clear()
        {
            foreach(var canvas in bursts) canvas.Root.gameObject.SetActive(false);
            foreach(var canvas in ready) canvas.Root.gameObject.SetActive(false);
            foreach(var canvas in spent) canvas.Root.gameObject.SetActive(false);
            foreach(var recoil in recoils) Restore(recoil);
        }
        public void Dispose()
        {
            foreach(var canvas in bursts) Destroy(canvas.Mesh);
            foreach(var canvas in ready) Destroy(canvas.Mesh);
            foreach(var canvas in spent) Destroy(canvas.Mesh);
            Destroy(material); if(root) Destroy(root.gameObject);
        }
        static void Destroy(UnityEngine.Object obj) {if(Application.isPlaying) UnityEngine.Object.Destroy(obj);else UnityEngine.Object.DestroyImmediate(obj);}
    }
}
