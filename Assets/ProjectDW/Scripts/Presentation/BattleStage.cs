// File: Assets/ProjectDW/Scripts/Presentation/BattleStage.cs
// Target: Unity 6000.7.0f1 / Windows x64 / URP 17.7.0.
using System;
using System.Collections;
using System.Collections.Generic;
using ProjectDW.Combat;
using UnityEngine;

namespace ProjectDW.Presentation
{
    // Style: layered paper theatre in a moonlit forest. Warm paper, cool violet shadows.
    public static class Palette
    {
        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        public static readonly Color Paper = Hex("#F8F1DF"), Ink = Hex("#302737"), Muted = Hex("#897A87"),
            Wine = Hex("#783C48"), Gold = Hex("#ECC365"), Ground = Hex("#535369"),
            Forest = Hex("#33394E"), Sky = Hex("#66617F"), Moon = Hex("#EAC9AE"), Skin = Hex("#E1B79F"), HealthEmpty = Hex("#17141B");
        public static readonly Color Shield = Hex("#9CDAF4");
        public static readonly Color SkillResource = Hex("#35D6C7");
        static readonly Color[] Pigments = { Hex("#DD8276"), Hex("#ECC365"), Hex("#8BAECB"), Hex("#FDF9ED"), Hex("#D9935F"), Hex("#91AA79"), Hex("#AC91BB") };
        public static Color PigmentColor(Pigment color) => Pigments[Mathf.Clamp((int)color, 0, Pigments.Length-1)];
        public static Color MixColor(MixRecipe recipe)
            => recipe==null ? Gold : MixPigments(recipe.First,.5f,recipe.Second);
        static Vector3 PaintCoordinates(Pigment pigment)
        {
            switch(pigment)
            {
                case Pigment.Red:return Vector3.right;
                case Pigment.Yellow:return Vector3.up;
                case Pigment.Blue:return Vector3.forward;
                case Pigment.Orange:return new Vector3(1,1,0);
                case Pigment.Green:return new Vector3(0,1,1);
                case Pigment.Purple:return new Vector3(1,0,1);
                default:return Vector3.zero;
            }
        }
        public static Color MixPigments(Pigment first,float firstShare,Pigment second)
        {
            firstShare=Mathf.Clamp01(firstShare);
            if(first==second)return PigmentColor(first);
            float white=(first==Pigment.White ? firstShare : 0)+(second==Pigment.White ? 1-firstShare : 0);
            var ryb=PaintCoordinates(first)*firstShare+PaintCoordinates(second)*(1-firstShare);
            float concentration=Mathf.Max(ryb.x,Mathf.Max(ryb.y,ryb.z));
            if(concentration<=0)return PigmentColor(Pigment.White);
            ryb/=concentration;
            // Artist's RYB cube: red+yellow orange, yellow+blue green, red+blue purple.
            var front=Color.Lerp(Color.Lerp(PigmentColor(Pigment.White),PigmentColor(Pigment.Red),ryb.x),Color.Lerp(PigmentColor(Pigment.Yellow),PigmentColor(Pigment.Orange),ryb.x),ryb.y);
            var back=Color.Lerp(Color.Lerp(PigmentColor(Pigment.Blue),PigmentColor(Pigment.Purple),ryb.x),Color.Lerp(PigmentColor(Pigment.Green),Hex("#675044"),ryb.x),ryb.y);
            return Color.Lerp(Color.Lerp(front,back,ryb.z),PigmentColor(Pigment.White),white);
        }
        public static Color ReactionColor(MixReaction reaction)
        {
            if(reaction.IsPure) return PigmentColor(reaction.BaseColor);
            return MixPigments(reaction.BaseColor,(float)reaction.BaseRatio,reaction.FinishColor);
        }
        public static Color Alpha(Color c, float a) { c.a = a; return c; }
        public static Color HealthTrail(Color color) => Color.Lerp(color,Color.white,.55f);
    }

    [ExecuteAlways, DisallowMultipleComponent]
    public sealed partial class BattleStage : MonoBehaviour
    {
        static readonly int BaseColorId=Shader.PropertyToID("_BaseColor");
        static readonly Color WhitePigmentInk=Palette.Hex("#D8C9B3"), FadedPigmentInk=Palette.Hex("#A39AA6");
        [SerializeField] Camera stageCamera;
        [SerializeField] Material paperMaterial;
        [SerializeField] MapId map;
        public MapId Map => map;
        readonly List<Transform> enemyRoots = new List<Transform>();
        readonly List<Transform> enemyHealthArcs = new List<Transform>();
        readonly List<Mesh> enemyHealthMeshes = new List<Mesh>();
        readonly List<DamageRing> enemyDamageRings = new List<DamageRing>();
        readonly List<Transform> enemySelectionRings = new List<Transform>();
        readonly List<Transform> regionalTells=new List<Transform>();
        readonly HashSet<EnemyState> presentedDefeats=new HashSet<EnemyState>();
        readonly Dictionary<int,Color> lastHitColors=new Dictionary<int,Color>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly Dictionary<Color,Material> materials = new Dictionary<Color,Material>();
        readonly Dictionary<Color,Material> paintMaterials=new Dictionary<Color,Material>();
        readonly Dictionary<int,Mesh> paintMeshes=new Dictionary<int,Mesh>();
        readonly List<Transform> heroes = new List<Transform>();
        readonly List<Vector3> homes = new List<Vector3>();
        readonly List<Transform> brushes = new List<Transform>();
        sealed class PainterRig
        {
            public Transform Body;
            public readonly Transform[] Arms=new Transform[4],Hands=new Transform[2],Feet=new Transform[2];
        }
        readonly List<PainterRig> painterRigs=new List<PainterRig>();
        sealed class PainterShade
        {
            public Renderer[] Renderers;
            public Color[] Colors;
            public float Amount;
            public readonly MaterialPropertyBlock Block=new MaterialPropertyBlock();
        }
        readonly List<PainterShade> painterShades=new List<PainterShade>();
        static readonly Vector3 HeldBrush=new Vector3(.32f,.55f,-.09f),RestingBrush=new Vector3(.42f,.93f,-.09f);
        static readonly Quaternion RestingBrushRotation=Quaternion.Euler(0,0,155);
        sealed class AllyEffects
        {
            public Transform Healing, Ward, Charge, Absorption;
            public readonly List<Transform> Petals = new List<Transform>();
            public readonly List<Transform> Crosses = new List<Transform>();
            public float HealingAge=1, WardAge=1;
            public float HealingPower=1, WardPower=1;
            public Mesh WardMesh;
            public float WardVisibility,ChargeVisibility,ChargeAge=1;
            public int LastCharge=-1;
            public float AbsorptionAge=1;
        }
        readonly List<AllyEffects> allyEffects = new List<AllyEffects>();
        readonly List<Transform> motes = new List<Transform>();
        readonly List<Transform> paintSpots = new List<Transform>();
        readonly List<Transform> droplets = new List<Transform>();
        sealed class PaintVisual
        {
            public readonly List<PigmentMark> Marks=new List<PigmentMark>();
            public readonly List<Transform> Spots=new List<Transform>();
            public readonly List<Transform> Beads=new List<Transform>();
            public Transform Ring, Burning, Binding, Fracture, Guarding;
            public Material Material;
            public float Density;
            public Pigment Color;
            public float BurningVisibility,BindingVisibility,FractureVisibility,GuardVisibility;
        }
        sealed class PigmentMark
        {
            public Pigment Color;
            public Transform Root;
            public Material Material;
            public float Amount;
            public float LastAmount,WetAge=1;
            public readonly List<Transform> Runs=new List<Transform>();
            public readonly List<Vector3> RunStarts=new List<Vector3>();
        }
        readonly List<PaintVisual> paintVisuals=new List<PaintVisual>();
        readonly Dictionary<string,Transform> reactionAccents=new Dictionary<string,Transform>();
        readonly HashSet<int> hiddenPaintGauges=new HashSet<int>();
        readonly Dictionary<int,MixReaction> stackPreviews=new Dictionary<int,MixReaction>();
        readonly Dictionary<int,float> stackPreviewFill=new Dictionary<int,float>();
        public bool TryGetStackPreview(int index,out MixReaction reaction,out float fill)
        {
            fill=0;
            return stackPreviews.TryGetValue(index,out reaction) && stackPreviewFill.TryGetValue(index,out fill);
        }
        public void PrepareStackPreview(int index,MixReaction reaction)
        {
            if(reaction==null || encounter==null || !encounter.Enemies[index].Alive) return;
            if(stackPreviews.TryGetValue(index,out var current) && ReferenceEquals(current,reaction)) return;
            float start=IsStackHidden(index) ? 0 : Mathf.Clamp01((float)(encounter.Enemies[index].PaintPercent/100));
            SetStackHidden(index,false);
            float contact=start+(1-start)*.22f;
            stackPreviews[index]=reaction; stackPreviewFill[index]=contact;
            StartCoroutine(FillStackPreview(index,reaction,contact));
        }
        IEnumerator FillStackPreview(int index,MixReaction reaction,float start)
        {
            yield return Animate(.12f,t=>stackPreviewFill[index]=Mathf.Lerp(start,1,1-Mathf.Pow(1-t,3)));
            if(stackPreviews.TryGetValue(index,out var current) && ReferenceEquals(current,reaction)) stackPreviewFill[index]=1;
        }
        IEnumerator ShowFullStackBeforeBurst(int index,MixReaction reaction)
        {
            if(reaction==null || encounter==null || !encounter.Enemies[index].Alive) yield break;
            PrepareStackPreview(index,reaction);
            while(paused || stackPreviewFill[index]<1) yield return null;
            // Render completion, then consume it with the first effect.
            yield return null;
            yield return null;
            while(paused) yield return null;
            SetStackHidden(index,true);
            stackPreviews.Remove(index); stackPreviewFill.Remove(index);
        }
        public bool IsStackHidden(int index) => hiddenPaintGauges.Contains(index);
        public void SetStackHidden(int index,bool hidden)
        {
            if(!hidden) { hiddenPaintGauges.Remove(index); return; }
            hiddenPaintGauges.Add(index);
            if(index<0 || index>=paintVisuals.Count) return;
            var visual=paintVisuals[index]; visual.Density=0;
            foreach(var mark in visual.Marks) { mark.Amount=0; mark.Root.gameObject.SetActive(false); }
            visual.Ring.gameObject.SetActive(false);
            foreach(var bead in visual.Beads) bead.gameObject.SetActive(false);
        }
        Transform world, enemy;
        Transform impactCue;
        MeshRenderer cueSpark;
        Vector3 enemyHome;
        LineRenderer stroke;
        Material wetPaintMaterial;
        bool paused;
        bool playingEnemyAction;
        CombatModel encounter;
        Transform bossBody, bossDecorations, bossHead, bossGathering;
        readonly List<Transform> bossPaws = new List<Transform>();
        readonly List<Vector3> bossPawHomes = new List<Vector3>();
        readonly List<Transform> gatheringDrops = new List<Transform>();
        float tellTime;
        int attacker = -1;
        int defenderIndex;
        readonly List<Transform> painterHealthRings = new List<Transform>();
        readonly List<Transform> painterHealthArcs = new List<Transform>();
        readonly List<Transform> painterSelections = new List<Transform>();
        readonly List<Mesh> painterHealthMeshes = new List<Mesh>();
        sealed class DamageRing
        {
            public readonly HealthDamageTrail State = new HealthDamageTrail();
            public Transform Arc;
            public Mesh Mesh;
            public Vector3[] Vertices;
        }
        readonly List<DamageRing> painterDamageRings = new List<DamageRing>();
        CombatFeedback feedback;
        public Vector3 PainterLabelPosition(int index) => index >= 0 && index < heroes.Count ? heroes[index].position + new Vector3(0,-.04f,-1.20f) : Vector3.zero;
        public Vector3 PainterClickPosition(int index) => index >= 0 && index < heroes.Count ? heroes[index].position + Vector3.up * .9f : Vector3.zero;
        public Vector3 PainterEffectPosition(int index) => index >= 0 && index < heroes.Count ? heroes[index].position + Vector3.up*2.35f : Vector3.zero;
        public void SetDefender(int index) { defenderIndex = index; }
        public Vector3 EnemyLabelPosition(int index) => index >= 0 && index < enemyRoots.Count ? enemyRoots[index].position + Vector3.up * 2.55f : Vector3.zero;
        public Vector3 EnemyFootPosition(int index) => index >= 0 && index < enemyRoots.Count ? enemyRoots[index].position + new Vector3(0,-.04f,-.85f) : Vector3.zero;
        public Vector3 EnemyImpactPosition(int index) => index >= 0 && index < enemyRoots.Count ? enemyRoots[index].position + Vector3.up*(encounter!=null && encounter.IsBossRound ? 1.65f : 2.9f) : Vector3.zero;
        public Vector3 EnemyStackPosition(int index) => index >= 0 && index < enemyRoots.Count ? enemyRoots[index].position + Vector3.up*(encounter!=null && encounter.IsBossRound ? 3.1f : 1.95f) : Vector3.zero;
        static readonly Color EnemyPaint = Palette.Hex("#35263F");
        static readonly Color ParryColor = Palette.Hex("#B9E3EE");
        static readonly Color PainterSelectionColor = Palette.Hex("#FF3BA7");
        static readonly Vector3 PaintCenter = new Vector3(.34f, 1.03f, -.18f);
        public Camera StageCamera => stageCamera;
        public int HeroCount => heroes.Count;
        public int EnemyCount => enemyRoots.Count;
        double pausedSeconds,pauseStartedAt;
        public void SetPaused(bool value)
        {
            if(value && !paused) pauseStartedAt=Time.unscaledTimeAsDouble;
            else if(!value && paused) pausedSeconds+=Time.unscaledTimeAsDouble-pauseStartedAt;
            paused=value;
        }
        // Real time minus paused time, so beats anchored to a contact ignore any pause in between.
        double ActiveClock => Time.unscaledTimeAsDouble-pausedSeconds-(paused ? Time.unscaledTimeAsDouble-pauseStartedAt : 0);
        public void Configure(Camera camera, Material material) { stageCamera = camera; paperMaterial = material; }
        public void SetMap(MapId value)
        {
            if(map == value && world) return;
            OnDisable(); map = value; Build();
        }
        void OnEnable() { if (stageCamera && paperMaterial) Build(); }
        void OnDisable()
        {
            StopAllCoroutines();
            ResetSpatialStage();
            feedback?.Dispose(); feedback=null;
            if (world) Release(world.gameObject);
            foreach (var obj in owned) if (obj) Release(obj);
            owned.Clear(); materials.Clear(); heroes.Clear(); homes.Clear(); brushes.Clear();brushTrails.Clear();pressPunchPainter=-1;painterRigs.Clear(); motes.Clear();
            paintMaterials.Clear();paintMeshes.Clear();
            allyEffects.Clear(); paintVisuals.Clear(); reactionAccents.Clear();
            hiddenPaintGauges.Clear(); stackPreviews.Clear(); stackPreviewFill.Clear();
            wetPaintMaterial=null;
            paintSpots.Clear(); droplets.Clear(); enemyRoots.Clear(); world = null; attacker = -1; playingEnemyAction = false;
            painterHealthRings.Clear(); painterHealthArcs.Clear(); painterSelections.Clear(); painterHealthMeshes.Clear();
            painterDamageRings.Clear(); enemyDamageRings.Clear();
            enemyHealthArcs.Clear(); enemyHealthMeshes.Clear(); enemySelectionRings.Clear();
            regionalTells.Clear();
            presentedDefeats.Clear();lastHitColors.Clear();activeDefeatAnimations=0;
            encounter=null; bossBody=bossDecorations=bossHead=bossGathering=null;
            bossPaws.Clear(); bossPawHomes.Clear(); gatheringDrops.Clear(); tellTime=0;
        }
        static void Release(UnityEngine.Object obj)
        { if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj); }
        Material Mat(Color color)
        {
            if(materials.TryGetValue(color,out var existing) && existing) return existing;
            var material = new Material(paperMaterial) { name = "ProjectDW paper pigment", hideFlags = HideFlags.DontSave };
            material.SetColor("_BaseColor",color); material.SetFloat("_Cull",0); owned.Add(material); materials[color]=material; return material;
        }
        Transform Root(string label, Transform parent, Vector3 position)
        {
            var go = new GameObject(label); go.transform.SetParent(parent,false); go.transform.localPosition = position;
            return go.transform;
        }
        Material PaintMat(Color color)
        {
            if(paintMaterials.TryGetValue(color,out var cached) && cached) return cached;
            var material=new Material(Resources.Load<Shader>("CombatFeedback")) {name="Wet pigment stamp",hideFlags=HideFlags.DontSave};
            material.SetTexture("_MainTex",Resources.Load<Texture2D>("PaintImpactAtlas-wet-v2"));material.SetColor("_BaseColor",color);
            paintMaterials[color]=material;owned.Add(material);return material;
        }
        Transform PaintStamp(string label,Transform parent,Vector3 position,Vector2 size,Color color,int cell)
        {
            if(!paintMeshes.TryGetValue(cell,out var mesh))
            {mesh=CombatFeedback.CreateStampMesh(cell,"Paint atlas cell "+cell);paintMeshes[cell]=mesh;owned.Add(mesh);}
            var stamp=Root(label,parent,position);stamp.localScale=new Vector3(size.x,size.y,1);
            stamp.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            stamp.gameObject.AddComponent<MeshRenderer>().sharedMaterial=PaintMat(color);return stamp;
        }
        Transform Polygon(string label, Transform parent, Vector3 pos, Color color, params Vector2[] points)
        {
            var root = Root(label,parent,pos);
            var mesh = new Mesh { name = label, hideFlags = HideFlags.DontSave };
            var vertices = new Vector3[points.Length + 1]; var indices = new int[points.Length*3];
            Vector2 center = Vector2.zero; foreach (var p in points) center += p; center /= points.Length;
            vertices[0] = center;
            for (int i=0;i<points.Length;i++)
            { vertices[i+1] = points[i]; indices[i*3]=0; indices[i*3+1]=i+1; indices[i*3+2]=(i+1)%points.Length+1; }
            mesh.vertices=vertices; mesh.triangles=indices; mesh.RecalculateNormals(); mesh.RecalculateBounds(); owned.Add(mesh);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat(color);
            return root;
        }
        Transform Ellipse(string label, Transform parent, Vector3 pos, Vector2 size, Color color, int sides=32)
        {
            var points=new Vector2[sides];
            for(int i=0;i<sides;i++) { float a=i*Mathf.PI*2/sides; points[i]=new Vector2(Mathf.Cos(a)*size.x,Mathf.Sin(a)*size.y); }
            return Polygon(label,parent,pos,color,points);
        }
        void Build()
        {
            if (world) return;
            world=Root("Paper stage · " + Expeditions.Get(map).Name,transform,Vector3.zero);
            world.gameObject.hideFlags=HideFlags.DontSave;
            if(Application.isPlaying) feedback=new CombatFeedback(world,stageCamera);
            var random=new System.Random(47);
            stageCamera.backgroundColor = Palette.Sky;
            if (map != MapId.MistForest) BuildOtherMap(random);
            else
            {
            // A real XZ stage; characters and scenery are flat cutouts at different depths.
            var floor=Ellipse("Forest clearing",world,new Vector3(0,-.08f,1),new Vector2(13,8),Palette.Ground,64);
            floor.rotation=Quaternion.Euler(90,0,0);
            var path=Ellipse("Moonlit path",world,new Vector3(0,-.06f,1),new Vector2(8,3.1f),Palette.Hex("#777084"),64);
            path.rotation=Quaternion.Euler(90,0,0);
            Ellipse("Harvest moon",world,new Vector3(1.4f,4.3f,7),new Vector2(1.6f,1.6f),Palette.Moon,64);
            for(int layer=0;layer<3;layer++)
            {
                for(int i=0;i<18;i++)
                {
                    float x=-14+i*1.65f+(float)random.NextDouble();
                    float z=7-layer*2+(float)random.NextDouble();
                    float h=2.2f+(float)random.NextDouble()*3.2f;
                    var color=Color.Lerp(Palette.Sky,Palette.Forest,(layer+1)/3f);
                    var tree=Root("Pine cutout",world,new Vector3(x,0,z));
                    Polygon("Trunk",tree,new Vector3(0,0,.02f),color,new Vector2(-.10f,0),new Vector2(.09f,0),new Vector2(.07f,h),new Vector2(-.06f,h));
                    for(int tier=0;tier<4;tier++)
                    {
                        float top=h-tier*h*.19f, width=.35f+tier*.22f;
                        Polygon("Paper needles",tree,new Vector3(0,0,-tier*.015f),color,
                            new Vector2(-width,top-h*.38f),new Vector2(width,top-h*.38f),new Vector2(.03f,top));
                    }
                }
            }
            for(int i=0;i<50;i++)
            {
                float x=-11+(float)random.NextDouble()*22, z=-3+(float)random.NextDouble()*10;
                if (Mathf.Abs(x)<6 && z<2) continue;
                var grass=Root("Paper fern",world,new Vector3(x,0,z));
                Polygon("Fern",grass,Vector3.zero,Palette.Forest,new Vector2(-.4f,0),new Vector2(-.24f,.18f),
                    new Vector2(-.17f,.02f),new Vector2(-.08f,.47f),new Vector2(.06f,.07f),new Vector2(.32f,.25f),new Vector2(.4f,0));
            }
            for(int i=0;i<26;i++)
            {
                var pos=new Vector3(-10+(float)random.NextDouble()*20,.6f+(float)random.NextDouble()*3.5f,-1+(float)random.NextDouble()*7);
                var mote=Ellipse("Firefly",world,pos,new Vector2(.025f,.025f),Palette.Gold,8); motes.Add(mote);
            }
            }
            BuildSpatialStage();
            SetParty(new[]{Pigment.Red,Pigment.Yellow,Pigment.Blue});
            enemyHome=new Vector3(3.7f,0,.2f); enemy=Root("Inkbeast",world,enemyHome);
            enemyRoots.Add(enemy);
            Shadow(enemy,1.4f);
            var body=Root("Ink silhouette",enemy,new Vector3(0,.05f,0));
            Polygon("Body",body,Vector3.zero,Palette.Ink,new Vector2(-1.4f,.5f),new Vector2(-1.1f,.95f),new Vector2(-.8f,1.3f),
                new Vector2(.45f,1.45f),new Vector2(1.12f,1.2f),new Vector2(1.55f,.75f),new Vector2(.8f,.35f),new Vector2(-.9f,.25f));
            Polygon("Head and ears",body,new Vector3(0,0,-.02f),Palette.Ink,new Vector2(-1.3f,.8f),new Vector2(-1.85f,1.35f),
                new Vector2(-1.6f,1.8f),new Vector2(-1.52f,2.25f),new Vector2(-1.18f,1.91f),new Vector2(-.7f,2.13f),new Vector2(-.8f,1.4f));
            for(int i=0;i<4;i++) Polygon("Ink paw",body,new Vector3(-.9f+i*.6f,0,-.05f),Palette.Ink,
                new Vector2(-.17f,0),new Vector2(.22f,0),new Vector2(.1f,.75f),new Vector2(-.2f,.75f));
            Polygon("Tail",body,new Vector3(0,0,.03f),Palette.Ink,new Vector2(.9f,.6f),new Vector2(1.75f,.8f),
                new Vector2(2.2f,1.55f),new Vector2(2.05f,.4f),new Vector2(1.4f,.15f));
            Ellipse("Amber eye",body,new Vector3(-1.52f,1.51f,-.07f),new Vector2(.14f,.065f),Palette.Gold,12);
            for(int i=0;i<3;i++) Polygon("Shell facets",body,new Vector3(-.6f+i*.47f,.8f,-.06f),Palette.Hex("#53415D"),
                new Vector2(-.24f,0),new Vector2(.12f,.38f),new Vector2(.25f,.01f),new Vector2(.03f,-.18f));
            var lineRoot=Root("Paint stroke",world,Vector3.zero); stroke=lineRoot.gameObject.AddComponent<LineRenderer>();
            stroke.sharedMaterial=Mat(Palette.Gold); stroke.positionCount=0; stroke.startWidth=.14f; stroke.endWidth=.04f;
            stroke.numCapVertices=6; stroke.useWorldSpace=true;
            impactCue = Root("Swing cue", world, Vector3.zero);
            cueCore = Root("Cue core", impactCue, Vector3.zero);
            var cue = Ellipse("Cue outline", cueCore, Vector3.zero, new Vector2(.23f, .23f), Palette.Ink);
            cue.localRotation = Quaternion.Euler(0, 0, 45);
            cueSpark = Ellipse("Cue spark", cueCore, new Vector3(0, 0, -.02f), new Vector2(.18f, .18f), Palette.Gold, 4).GetComponent<MeshRenderer>();
            approachRing = ApproachRing(impactCue);
            impactCue.gameObject.SetActive(false);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * 2.4f;
                float distance = i == 0 ? 0 : .13f + i * .045f;
                var offset = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance * .65f, -i * .005f);
                var size = i == 0 ? new Vector2(.33f, .23f) : new Vector2(.09f, .065f);
                paintSpots.Add(Ellipse("Paint on inkbeast", enemy, PaintCenter + offset, size, Palette.Gold, 11));
            }
            for (int i = 0; i < 12; i++)
                droplets.Add(PaintStamp("Paint droplet",world,Vector3.zero,new Vector2(.34f,.23f),Palette.Gold,8+i%4));
            ClearPaint();
        }

        void BuildOtherMap(System.Random random)
        {
            bool snow = map == MapId.Snowfield;
            stageCamera.backgroundColor = Palette.Hex(snow ? "#657D99" : "#797184");
            Color ground = Palette.Hex(snow ? "#B9CFDA" : "#877B87");
            var floor = Ellipse(snow ? "Snowfield" : "Village square", world, new Vector3(0,-.08f,1),new Vector2(15,10),ground,64);
            floor.rotation = Quaternion.Euler(90,0,0);
            var road = Ellipse(snow ? "Frozen trail" : "Cobblestone plaza",world,new Vector3(0,-.06f,1),new Vector2(8,3.1f),Palette.Hex(snow ? "#89A9BD" : "#B7A09D"),64);
            road.rotation = Quaternion.Euler(90,0,0);
            Ellipse(snow ? "Winter moon" : "Evening sun",world,new Vector3(1.4f,4.3f,8),new Vector2(1.35f,1.35f),Palette.Hex(snow ? "#DCEAF0" : "#F2C5A0"),64);
            if(snow)
            {
                for(int i=0;i<8;i++)
                {
                    float x=-15+i*4.3f, h=4+(float)random.NextDouble()*2;
                    Polygon("Distant snowy peak",world,new Vector3(x,0,9),Palette.Hex("#7E98B0"),new Vector2(-4,0),new Vector2(4,0),new Vector2(.3f,h));
                    Polygon("Snow cap",world,new Vector3(x,0,8.9f),Palette.Hex("#DFE8E8"),new Vector2(-1.1f,h-1.7f),new Vector2(-.25f,h-1.3f),new Vector2(.3f,h),new Vector2(1.6f,h-1.8f));
                }
                for(int i=0;i<12;i++)
                {
                    float x=-13+i*2.3f, h=2.6f+(float)random.NextDouble()*1.5f;
                    var tree=Root("Snow laden fir",world,new Vector3(x,0,4+(i%2)*1.3f));
                    Polygon("Blue fir",tree,Vector3.zero,Palette.Hex("#48687D"),new Vector2(-.85f,0),new Vector2(.85f,0),new Vector2(0,h));
                    for(int k=0;k<3;k++) Polygon("Snow branches",tree,new Vector3(0,0,-.02f-k*.01f),Palette.Hex("#CEDFE2"),new Vector2(-.3f-k*.21f,h-1-k*.67f),new Vector2(.3f+k*.21f,h-1-k*.67f),new Vector2(0,h-k*.67f));
                }
                for(int i=0;i<50;i++)
                {
                    var p=new Vector3(-12+(float)random.NextDouble()*24,.5f+(float)random.NextDouble()*5,-1+(float)random.NextDouble()*8);
                    motes.Add(Ellipse("Snowflake",world,p,new Vector2(.035f,.035f),Palette.Paper,6));
                }
            }
            else
            {
                for(int i=0;i<8;i++)
                {
                    float x=-13+i*3.7f, h=2.1f+(i%3)*.55f;
                    var house=Root("Village house",world,new Vector3(x,0,5.5f+(i%2)));
                    Polygon("Plaster wall",house,Vector3.zero,Palette.Hex(i%2==0 ? "#CCB5A2" : "#AC9CAC"),new Vector2(-1.45f,0),new Vector2(1.45f,0),new Vector2(1.45f,h),new Vector2(-1.45f,h));
                    Polygon("Terracotta roof",house,new Vector3(0,0,-.04f),Palette.Hex("#735263"),new Vector2(-1.7f,h),new Vector2(1.7f,h),new Vector2(.1f,h+1.1f));
                    for(int w=0;w<2;w++) Polygon("Lit window",house,new Vector3(-.85f+w*1.6f,.9f,-.08f),Palette.Gold,new Vector2(-.26f,0),new Vector2(.26f,0),new Vector2(.26f,.6f),new Vector2(-.26f,.6f));
                    Polygon("Door",house,new Vector3(0,0,-.09f),Palette.Wine,new Vector2(-.3f,0),new Vector2(.3f,0),new Vector2(.3f,1.25f),new Vector2(-.3f,1.25f));
                }
                var tower=Root("Village bell tower",world,new Vector3(1.5f,0,7));
                Polygon("Clocktower",tower,Vector3.zero,Palette.Hex("#C3A991"),new Vector2(-.65f,0),new Vector2(.65f,0),new Vector2(.65f,5),new Vector2(-.65f,5));
                Polygon("Tower roof",tower,new Vector3(0,0,-.03f),Palette.Wine,new Vector2(-.9f,4.8f),new Vector2(.9f,4.8f),new Vector2(0,5.8f));
                Ellipse("Tower clock",tower,new Vector3(0,4.25f,-.05f),new Vector2(.42f,.42f),Palette.Paper);
                for(int i=0;i<7;i++)
                {
                    float x=-9+i*3;
                    var lantern=Root("Village lantern",world,new Vector3(x,0,3));
                    Polygon("Lamp post",lantern,Vector3.zero,Palette.Ink,new Vector2(-.035f,0),new Vector2(.035f,0),new Vector2(.035f,2.1f),new Vector2(-.035f,2.1f));
                    Ellipse("Lantern glow",lantern,new Vector3(0,2.2f,-.02f),new Vector2(.16f,.23f),Palette.Gold,6);
                }
            }
        }

        void BuildCreature(Transform art,EnemySpecies species)
        {
            var body=Root("Creature · "+species,art,Vector3.zero);
            Transform Blob(string name,float x,float y,float rx,float ry,Color color)=>Ellipse(name,body,new Vector3(x,y,-.025f),new Vector2(rx,ry),color,24);
            Transform Cut(string name,Color color,params Vector2[] points)=>Polygon(name,body,new Vector3(0,0,-.02f),color,points);
            void Eyes(float x,float y,float gap,bool narrow=false)
            {
                for(int eye=0;eye<2;eye++)
                {
                    var p=new Vector3(x+(eye==0 ? -gap : gap),y,-.11f);
                    Ellipse("Creature eye",body,p,new Vector2(.075f,narrow ? .045f : .095f),Palette.Moon,12);
                    Ellipse("Ink pupil",body,p+new Vector3(-.018f,0,-.005f),new Vector2(.027f,.04f),Palette.Ink,10);
                }
            }
            void Feet(Color color,int count,float width)
            {
                for(int i=0;i<count;i++)
                {
                    float x=Mathf.Lerp(-width,width,count==1 ? .5f : i/(float)(count-1));
                    Polygon("Creature foot",body,new Vector3(x,0,-.01f),color,new Vector2(-.1f,.05f),new Vector2(.14f,.05f),new Vector2(.08f,.42f),new Vector2(-.06f,.4f));
                }
            }
            switch(species)
            {
                case EnemySpecies.MistSpitter:
                    var mist=Palette.Hex("#435766");Blob("Mist sac",0,.68f,.58f,.6f,mist);Blob("Long paint snout",-.55f,.78f,.31f,.2f,mist);
                    Cut("Mushroom veil",Palette.Hex("#61777C"),new Vector2(-.67f,1.08f),new Vector2(.68f,1.08f),new Vector2(.35f,1.46f),new Vector2(-.18f,1.55f));
                    Blob("Spitter nozzle",-.78f,.8f,.08f,.105f,Palette.Ink);Eyes(-.08f,.98f,.21f);Feet(mist,2,.27f);break;
                case EnemySpecies.RootStump:
                    var bark=Palette.Hex("#654A4C");Cut("Crooked trunk",bark,new Vector2(-.5f,.14f),new Vector2(.48f,.14f),new Vector2(.39f,1.42f),new Vector2(-.42f,1.35f));
                    Blob("Cut wood crown",0,1.4f,.5f,.14f,Palette.Hex("#987B66"));Blob("Tree growth ring",0,1.42f,.29f,.06f,bark);
                    for(int side=-1;side<=1;side+=2)Cut("Branch and root",bark,new Vector2(side*.25f,.18f),new Vector2(side*.88f,.03f),new Vector2(side*.58f,.36f),new Vector2(side*.68f,1.08f),new Vector2(side*.45f,.89f));
                    Eyes(-.03f,.86f,.2f,true);break;
                case EnemySpecies.ThornHopper:
                    var moss=Palette.Hex("#465C49");Blob("Hopper thorax",0,.68f,.62f,.46f,moss);Blob("Hopper head",-.4f,.99f,.32f,.3f,moss);Feet(moss,4,.58f);
                    for(int i=0;i<5;i++){float x=-.3f+i*.23f;Cut("Leaf thorn",Palette.PigmentColor(Pigment.Green),new Vector2(x-.12f,1),new Vector2(x+.1f,1),new Vector2(x+.2f,1.55f+(i%2)*.12f));}
                    Eyes(-.4f,1.08f,.14f,true);break;
                case EnemySpecies.SnowMote:
                    var frost=Palette.Hex("#6E91AA");Blob("Floating frost puff",0,.87f,.52f,.5f,frost);Blob("Left cloud lobe",-.4f,.82f,.26f,.3f,frost);Blob("Right cloud lobe",.39f,.85f,.25f,.29f,frost);
                    Blob("Snow cap",0,1.22f,.44f,.18f,Palette.Hex("#D1E5E7"));Eyes(-.07f,.95f,.2f);Cut("Drifting frost tail",frost,new Vector2(-.3f,.65f),new Vector2(.33f,.65f),new Vector2(.12f,.23f),new Vector2(-.08f,.38f));break;
                case EnemySpecies.FrostTurret:
                    var ice=Palette.Hex("#557A8C");Cut("Ice stalk",ice,new Vector2(-.28f,.12f),new Vector2(.32f,.12f),new Vector2(.2f,1.35f),new Vector2(-.22f,1.35f));
                    Blob("Ice cannon crown",0,1.35f,.62f,.35f,ice);Blob("Cannon muzzle",-.6f,1.32f,.34f,.19f,ice);Blob("Cannon bore",-.86f,1.33f,.07f,.12f,Palette.Ink);
                    Cut("Crystal fins",Palette.Hex("#B3DAE4"),new Vector2(-.47f,1.5f),new Vector2(.45f,1.5f),new Vector2(.28f,1.91f),new Vector2(.1f,1.61f),new Vector2(-.13f,1.98f));Eyes(.05f,1.38f,.16f,true);Feet(ice,3,.38f);break;
                case EnemySpecies.IceRam:
                    var ram=Palette.Hex("#405D79");Blob("Ram body",.12f,.68f,.73f,.49f,ram);Blob("Ram head",-.53f,.93f,.37f,.35f,ram);Feet(ram,4,.55f);
                    for(int side=0;side<2;side++){float x=-.6f+side*.29f;Cut("Swept ice horn",Palette.Hex("#B3DAE4"),new Vector2(x-.1f,1.08f),new Vector2(x+.1f,1.1f),new Vector2(x+.31f,1.85f),new Vector2(x+.02f,1.59f));}
                    Eyes(-.55f,1.03f,.13f,true);break;
                case EnemySpecies.BellKeeper:
                    var wine=Palette.Hex("#5D3B4C");Cut("Bell keeper coat",wine,new Vector2(-.44f,.1f),new Vector2(.44f,.1f),new Vector2(.28f,1.32f),new Vector2(-.28f,1.32f));Feet(wine,2,.24f);
                    Cut("Golden bell hood",Palette.Gold,new Vector2(-.58f,1.16f),new Vector2(.55f,1.16f),new Vector2(.36f,1.76f),new Vector2(-.05f,1.98f),new Vector2(-.36f,1.72f));
                    Blob("Bell hood rim",0,1.17f,.58f,.09f,Palette.Wine);Blob("Hood clapper",0,1.07f,.1f,.13f,Palette.Gold);Eyes(-.04f,1.5f,.2f);break;
                case EnemySpecies.AlleySlinger:
                    var alley=Palette.Hex("#6B5051");Blob("Slinger body",.08f,.71f,.56f,.6f,alley);Blob("Heavy paint satchel",.52f,.73f,.3f,.36f,Palette.Wine);Feet(alley,2,.32f);
                    Cut("Long throwing arm",alley,new Vector2(-.3f,.9f),new Vector2(-.88f,.72f),new Vector2(-.94f,.48f),new Vector2(-.26f,.65f));
                    Cut("Paint pail",Palette.Wine,new Vector2(-1.02f,.38f),new Vector2(-.66f,.38f),new Vector2(-.59f,.83f),new Vector2(-1.09f,.83f));Blob("Paint pail rim",-.84f,.84f,.26f,.08f,Palette.Muted);Eyes(-.08f,1.03f,.19f);break;
                case EnemySpecies.RoofRunner:
                    var roof=Palette.Hex("#62465F");Blob("Lean runner body",0,.85f,.35f,.61f,roof);Feet(roof,2,.37f);
                    Cut("Roof tile hat",Palette.Wine,new Vector2(-.65f,1.31f),new Vector2(.67f,1.31f),new Vector2(.08f,1.96f));
                    Cut("Streaming sash",Palette.Gold,new Vector2(.22f,1.08f),new Vector2(.96f,.85f),new Vector2(.65f,.72f),new Vector2(.22f,.91f));Eyes(-.08f,1.2f,.14f,true);break;
                default:Blob("Ink minion",0,.7f,.65f,.6f,Palette.Ink);Eyes(0,.9f,.21f);break;
            }
        }

        void CreateHurtExpression(Transform art)
        {
            if(!art || art.Find("Hurt expression"))return;
            var center=Vector3.zero;int count=0;
            foreach(var part in art.GetComponentsInChildren<Transform>(true))
                if(part.name=="Eye" || part.name=="Creature eye" || part.name=="Amber eye")
                {center+=art.InverseTransformPoint(part.position);count++;}
            if(count==0)return;
            center/=count;
            var expression=Root("Hurt expression",art,center+new Vector3(0,-.14f,-.045f));
            Ellipse("Pained open mouth",expression,Vector3.zero,new Vector2(.065f,.09f),Palette.Ink,12);
            Ellipse("Pained lower lip",expression,new Vector3(0,-.04f,-.006f),new Vector2(.04f,.018f),Palette.Wine,10);
            expression.gameObject.SetActive(false);
        }

        public void SetEncounter(CombatModel model)
        {
            if(!world || enemyRoots.Count == 0) return;
            encounter=model; tellTime=0;
            feedback?.Clear();
            presentedDefeats.Clear();lastHitColors.Clear();activeDefeatAnimations=0;
            hiddenPaintGauges.Clear(); stackPreviews.Clear(); stackPreviewFill.Clear();
            bossBody=bossDecorations=bossHead=bossGathering=null;
            bossPaws.Clear(); bossPawHomes.Clear(); gatheringDrops.Clear();
            for(int i=1;i<enemyRoots.Count;i++) if(enemyRoots[i]) { enemyRoots[i].gameObject.SetActive(false); Release(enemyRoots[i].gameObject); }
            var first=enemyRoots[0]; enemyRoots.Clear(); enemyRoots.Add(first);
            first.gameObject.SetActive(true);
            for(int i=first.childCount-1;i>=0;i--)
            {
                var child=first.GetChild(i);
                if(child.name!="Minion health ring" && child.name!="Boss health ring" && child.name!="Encounter appearance" && child.name!="Target outline") continue;
                child.name="Retired encounter decoration";
                child.gameObject.SetActive(false); Release(child.gameObject);
            }
            enemyHealthArcs.Clear(); enemyHealthMeshes.Clear(); enemySelectionRings.Clear();
            regionalTells.Clear();
            first.Find("Ink silhouette").gameObject.SetActive(model.IsBossRound);
            enemyDamageRings.Clear();
            var art=Root("Encounter appearance",first,Vector3.zero);
            Color baseColor=Palette.Hex(map==MapId.Snowfield ? "#506980" : map==MapId.Village ? "#685063" : "#4E4963");
            if(!model.IsBossRound) BuildCreature(art,model.Enemies[0].Species);
            else if(map==MapId.Snowfield)
            {
                for(int horn=0;horn<2;horn++) Polygon("Frost antler",art,new Vector3(-1.5f+horn*.5f,1.7f,-.08f),Palette.Hex("#B3DAE4"),new Vector2(-.12f,0),new Vector2(.08f,0),new Vector2(.35f,1),new Vector2(.05f,.65f),new Vector2(-.2f,1.05f));
                Ellipse("Frost mantle",art,new Vector3(.3f,1.25f,-.09f),new Vector2(.85f,.27f),Palette.Hex("#97B5CC"));
            }
            else if(map==MapId.Village)
            {
                Polygon("Bell keeper crown",art,new Vector3(-1.2f,1.9f,-.09f),Palette.Gold,new Vector2(-.5f,0),new Vector2(.45f,0),new Vector2(.5f,.65f),new Vector2(.15f,.32f),new Vector2(-.1f,.8f),new Vector2(-.25f,.3f),new Vector2(-.55f,.55f));
                Ellipse("Keeper medallion",art,new Vector3(.25f,1.15f,-.10f),new Vector2(.38f,.38f),Palette.Wine,12);
            }
            if(model.IsBossRound) CreateBossTell(first,art);
            for(int i=1;i<model.Enemies.Count;i++) enemyRoots.Add(Instantiate(first,world));
            for(int i=0;i<enemyRoots.Count;i++)
            {
                var root=enemyRoots[i]; root.name=model.Enemies[i].Name;
                if(i>0 && !model.IsBossRound)
                {
                    var appearance=root.Find("Encounter appearance");
                    for(int child=appearance.childCount-1;child>=0;child--){var old=appearance.GetChild(child);old.gameObject.SetActive(false);Release(old.gameObject);}
                    BuildCreature(appearance,model.Enemies[i].Species);
                }
                root.localPosition=model.IsBossRound ? new Vector3(3.7f,0,.65f) : new Vector3(2.2f+i*1.9f,0,i==1 ? -.65f : 1.25f-i*.15f);
                root.localScale=Vector3.one;
                CreateHurtExpression(model.IsBossRound ? bossBody : root.Find("Encounter appearance"));
                foreach(var child in root.GetComponentsInChildren<Transform>(true)) if(child.name=="Paint on inkbeast") child.gameObject.SetActive(false);
                {
                    bool large=model.IsBossRound;
                    var ring=MakeHealthRing(large ? "Boss health ring" : "Minion health ring",root,large ? 1.45f : .82f,large ? 1.28f : .64f,Palette.HealthEmpty,out _);
                    ring.localPosition=new Vector3(0,.035f,0);
                    var arc=MakeHealthRing("Enemy health arc",ring,large ? 1.42f : .79f,large ? 1.31f : .67f,Palette.PigmentColor(Pigment.Red),out var mesh);
                    arc.localPosition=Vector3.up*.005f;
                    enemyDamageRings.Add(MakeDamageRing("Enemy damage trail",ring,large ? 1.42f : .79f,large ? 1.31f : .67f,Palette.PigmentColor(Pigment.Red)));
                    enemyHealthArcs.Add(arc); enemyHealthMeshes.Add(mesh);
                    enemySelectionRings.Add(MakeSelectionRing("Target outline",ring,large ? 1.2f : .60f,large ? 1.02f : .43f,Palette.Gold));
                }
                var tell=Root("Regional enemy tell",root.Find("Encounter appearance"),Vector3.zero);
                regionalTells.Add(tell);
                var state=model.Enemies[i];
                if(state.Trait==EnemyTrait.BriarGuard)
                    for(int spike=0;spike<5;spike++)
                    {
                        float angle=spike*Mathf.PI*.4f;
                        var point=new Vector3(Mathf.Cos(angle)*.8f,.9f+Mathf.Sin(angle)*.55f,-.3f);
                        var thorn=Polygon("Counter thorn",tell,point,Palette.PigmentColor(Pigment.Green),new Vector2(-.09f,-.1f),new Vector2(.09f,-.1f),new Vector2(.02f,.33f));
                        thorn.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg-90);
                    }
                else if(state.Trait==EnemyTrait.FrostArmor)
                    for(int plate=0;plate<3;plate++)
                        Ellipse("Frost plate",tell,new Vector3((plate-1)*.55f,.65f,-.35f),new Vector2(.19f,.3f),ParryColor,6);
                else if(state.Trait==EnemyTrait.BellKeeper)
                {
                    Polygon("Rally bell",tell,new Vector3(0,1.65f,-.4f),Palette.Gold,new Vector2(-.18f,0),new Vector2(.18f,0),new Vector2(.12f,.29f),new Vector2(0,.38f),new Vector2(-.12f,.29f));
                    Ellipse("Bell clapper",tell,new Vector3(0,1.6f,-.41f),new Vector2(.06f,.06f),Palette.Wine,8);
                }
            }
            SelectEnemy(model.TargetIndex);
            BuildPaintVisuals();
            ClearPaint();
        }

        void BuildPaintVisuals()
        {
            foreach(var visual in paintVisuals)
            {
                foreach(var effect in new[]{visual.Ring,visual.Burning,visual.Binding,visual.Fracture,visual.Guarding})
                    if(effect) { effect.gameObject.SetActive(false); Release(effect.gameObject); }
                foreach(var bead in visual.Beads) if(bead) { bead.gameObject.SetActive(false); Release(bead.gameObject); }
                if(visual.Material) { owned.Remove(visual.Material); Release(visual.Material); }
                foreach(var mark in visual.Marks)
                {
                    mark.Root.gameObject.SetActive(false); Release(mark.Root.gameObject);
                    owned.Remove(mark.Material); Release(mark.Material);
                }
            }
            paintVisuals.Clear();
            for(int i=0;i<enemyRoots.Count;i++)
            {
                var root=enemyRoots[i]; var visual=new PaintVisual();
                visual.Material=new Material(PaintMat(Palette.Gold)) { name="Matte stacked pigment "+i,hideFlags=HideFlags.DontSave };
                owned.Add(visual.Material);
                foreach(var child in root.GetComponentsInChildren<Transform>(true)) if(child.name=="Paint on inkbeast") visual.Spots.Add(child);
                for(int pigment=0;pigment<7;pigment++)
                {
                    var mark=new PigmentMark { Color=(Pigment)pigment };
                    mark.Root=Root("Layered pigment · "+Expeditions.ColorName(mark.Color),encounter.IsBossRound ? root : root.Find("Encounter appearance"),new Vector3(0,.76f,-.38f-pigment*.004f));
                    mark.Material=new Material(PaintMat(Palette.PigmentColor(mark.Color))) { name="Layered matte pigment "+i+" · "+mark.Color,hideFlags=HideFlags.DontSave };
                    owned.Add(mark.Material);
                    var scatter=new System.Random(1741+i*503+pigment*97);
                    float Range(float low,float high)=>Mathf.Lerp(low,high,(float)scatter.NextDouble());
                    for(int patch=0;patch<4;patch++)
                    {
                        float radius=Range(.13f,.24f);
                        var stain=PaintStamp("Scattered paint stain",mark.Root,new Vector3(Range(-1,.95f),Range(-.35f,.35f),-.001f*patch),new Vector2(radius*3.6f,radius*3.2f),Palette.PigmentColor(mark.Color),(pigment+patch)%4);
                        stain.localRotation=Quaternion.Euler(0,0,Range(-170,170));
                        stain.localScale=Vector3.Scale(stain.localScale,new Vector3(Range(.65f,1.25f),patch==3 ? Range(1.3f,1.8f) : Range(.65f,1.2f),1));
                        stain.GetComponent<MeshRenderer>().sharedMaterial=mark.Material;
                    }
                    for(int dot=0;dot<2;dot++)
                    {
                        float radius=Range(.025f,.06f);
                        var speck=PaintStamp("Scattered paint speck",mark.Root,new Vector3(Range(-1.1f,1.1f),Range(-.43f,.43f),-.006f-dot*.001f),new Vector2(radius*3,radius*Range(2.5f,4)),Palette.PigmentColor(mark.Color),8+(pigment+dot)%4);
                        speck.GetComponent<MeshRenderer>().sharedMaterial=mark.Material;
                    }
                    for(int run=0;run<2;run++)
                    {
                        var origin=new Vector3(Range(-.65f,.65f),Range(.03f,.2f),-.012f-run*.001f);
                        var drip=PaintStamp("Wet paint run",mark.Root,origin,new Vector2(.18f,.32f),Palette.PigmentColor(mark.Color),8+(pigment+run)%4);
                        drip.GetComponent<MeshRenderer>().sharedMaterial=mark.Material;drip.localRotation=Quaternion.Euler(0,0,Range(-8,8));
                        mark.Runs.Add(drip);mark.RunStarts.Add(origin);
                    }
                    mark.Root.gameObject.SetActive(false); visual.Marks.Add(mark);
                }
                visual.Ring=PaintStamp("Pigment concentration",root,new Vector3(0,.045f,0),new Vector2(1.45f,.9f),Palette.Gold,12+i%4);
                visual.Ring.localRotation=Quaternion.Euler(90,0,0);
                visual.Ring.GetComponent<MeshRenderer>().sharedMaterial=visual.Material;
                for(int bead=0;bead<6;bead++)
                {
                    var drop=PaintStamp("Dense pigment bead",root,Vector3.zero,new Vector2(.18f,.28f),Palette.Gold,8+bead%4);
                    drop.GetComponent<MeshRenderer>().sharedMaterial=visual.Material; drop.gameObject.SetActive(false); visual.Beads.Add(drop);
                }
                visual.Burning=Root("Residual pigment embers",root,new Vector3(0,.35f,-.4f));
                visual.Binding=Root("Suppression vines",root,new Vector3(0,.25f,-.4f));
                visual.Fracture=Root("Exposed ink fractures",root,new Vector3(0,1,-.45f));
                visual.Guarding=MakeHealthRing("Guard blessing",root,.87f,.83f,Color.Lerp(Palette.Muted,ParryColor,.6f),out _);
                visual.Guarding.localPosition=new Vector3(0,1,-.43f); visual.Guarding.localRotation=Quaternion.Euler(90,0,0);
                for(int f=0;f<6;f++)
                {
                    PaintStamp("Matte ember",visual.Burning,Vector3.zero,new Vector2(.18f,.36f),Color.Lerp(Palette.PigmentColor(Pigment.Orange),Palette.Paper,.18f),8+f%4);
                    var vine=PaintStamp("Binding stroke",visual.Binding,new Vector3((f%3-1)*.32f,0,-.01f*f),new Vector2(.24f,1.0f),Color.Lerp(Palette.PigmentColor(Pigment.Green),Palette.Paper,.15f),8+f%4);
                    vine.localRotation=Quaternion.Euler(0,0,(f%2==0 ? -1 : 1)*25);
                    var crack=PaintStamp("Persistent weak point",visual.Fracture,new Vector3((f%3-1)*.22f,(f/3-.5f)*.25f,-.01f*f),new Vector2(.19f,.7f),Color.Lerp(Palette.PigmentColor(Pigment.Purple),Palette.Paper,.28f),8+f%4);
                    crack.localRotation=Quaternion.Euler(0,0,-35+f*29);
                }
                visual.Burning.gameObject.SetActive(false); visual.Binding.gameObject.SetActive(false); visual.Fracture.gameObject.SetActive(false); visual.Guarding.gameObject.SetActive(false);
                paintVisuals.Add(visual);
            }
        }
        void UpdatePaintVisuals(float clock)
        {
            if(encounter==null) return;
            for(int i=0;i<paintVisuals.Count && i<encounter.Enemies.Count;i++)
            {
                var visual=paintVisuals[i]; var target=encounter.Enemies[i];
                if(target.Paint.HasValue) visual.Color=target.Paint.Value;
                else if(target.Burn>0 && visual.Density<.01f) visual.Color=Pigment.Orange;
                bool preview=TryGetStackPreview(i,out var previewReaction,out float previewFill);
                if(preview) visual.Color=previewReaction.FinishColor;
                bool hidden=IsStackHidden(i);
                float wanted=preview ? previewFill : !hidden && target.Paint.HasValue ? (float)(target.PaintPercent/100) : 0;
                float previous=visual.Density;
                visual.Density=preview ? wanted : Mathf.MoveTowards(previous,wanted,Time.unscaledDeltaTime*1.65f);
                float density=visual.Density;
                foreach(var mark in visual.Marks)
                {
                    float amount=0;
                    if(!hidden && target.Alive)
                    {
                        if(preview)
                        {
                            if(previewReaction.BaseColor==mark.Color) amount+=(float)previewReaction.BaseRatio*previewFill;
                            if(previewReaction.FinishColor==mark.Color) amount+=(float)previewReaction.FinishRatio*previewFill;
                        }
                        else
                        {
                            var layers=target.PaintLayers;
                            for(int l=0;l<layers.Count;l++) if(layers[l].Color==mark.Color) amount+=(float)(layers[l].Percent/100);
                        }
                    }
                    if(amount>mark.LastAmount+.001f)mark.WetAge=0;
                    else mark.WetAge+=Time.unscaledDeltaTime;
                    mark.LastAmount=amount;
                    mark.Amount=preview ? amount : Mathf.MoveTowards(mark.Amount,Mathf.Clamp01(amount),Time.unscaledDeltaTime*1.65f);
                    mark.Root.gameObject.SetActive(!hidden && target.Alive && mark.Amount>.001f);
                    if(mark.Amount<=.001f) continue;
                    var pigmentColor=Palette.PigmentColor(mark.Color);
                    var pale=Color.Lerp(Palette.Paper,pigmentColor,.8f);
                    var dense=Color.Lerp(pigmentColor,Palette.Ink,mark.Color==Pigment.White ? .16f : .28f);
                    mark.Material.SetColor(BaseColorId,Color.Lerp(pale,dense,Mathf.SmoothStep(0,1,mark.Amount)));
                    mark.Root.localScale=Vector3.one*(.45f+.85f*Mathf.Sqrt(mark.Amount));
                    float flow=Mathf.SmoothStep(0,1,Mathf.Clamp01(mark.WetAge/.8f));
                    for(int run=0;run<mark.Runs.Count;run++)
                    {
                        mark.Runs[run].localPosition=mark.RunStarts[run]+Vector3.down*(.18f*flow);
                        mark.Runs[run].localScale=new Vector3(.17f+.04f*mark.Amount,.3f+.24f*flow,1);
                    }
                }
                // Matte pigment gets deeper, never emissive. No bloom, screen flash, or strobing.
                var pigment=Palette.PigmentColor(visual.Color);
                Color.RGBToHSV(pigment,out float h,out float saturation,out float value);
                var rich=Color.HSVToRGB(h,Mathf.Min(.72f,saturation*1.25f),Mathf.Min(.88f,value));
                if(visual.Color==Pigment.White) rich=WhitePigmentInk;
                var ink=Color.Lerp(FadedPigmentInk,rich,.2f+.8f*density);
                visual.Material.SetColor(BaseColorId,ink);
                visual.Ring.gameObject.SetActive(density>.005f && target.Alive && !hidden);
                if(Mathf.Abs(previous-density)>.0001f)
                    visual.Ring.localScale=new Vector3(1.45f,.9f,1)*(.65f+.65f*density);
                float breathing=1+.018f*Mathf.Sin(clock*2+i);
                SmoothStatus(visual.Burning,ref visual.BurningVisibility,target.Alive && target.Burn>0 && target.BurnTurns>0,Vector3.one);
                SmoothStatus(visual.Binding,ref visual.BindingVisibility,target.Alive && (target.DamageReduction>0 || target.Stopped),new Vector3(.78f,.4f+.45f*Mathf.Clamp01(target.DamageReduction/8f),1));
                SmoothStatus(visual.Fracture,ref visual.FractureVisibility,target.Alive && target.ExposureBonus>0,Vector3.one*((.45f+.3f*Mathf.Clamp01(target.ExposureBonus/14f))*breathing));
                SmoothStatus(visual.Guarding,ref visual.GuardVisibility,target.Alive && encounter.IntentFor(i).Guard,new Vector3(.8f,.95f,1)*breathing);
                if(target.Burn>0) for(int ember=0;ember<visual.Burning.childCount;ember++)
                {
                    float rise=Mathf.Repeat(clock*.55f+ember*.17f,1);
                    var flame=visual.Burning.GetChild(ember);
                    flame.localPosition=new Vector3((ember%3-1)*.34f+Mathf.Sin(clock+ember)*.05f,rise*.8f,-.01f*ember);
                    float mass=Mathf.Clamp01(target.Burn/10f);
                    flame.localScale=Vector3.one*(Mathf.Sin(rise*Mathf.PI)*(.35f+.45f*mass));
                }
                bool swinging=attacker>=0 && i==encounter.TargetIndex || playingEnemyAction;
                if(!swinging) foreach(var spot in visual.Spots)
                    spot.gameObject.SetActive(false);
                for(int d=0;d<visual.Beads.Count;d++)
                {
                    var bead=visual.Beads[d]; bool visible=target.Alive && !hidden && (density>=(d+1)/8f || target.Burn>0 && d<3);
                    bead.gameObject.SetActive(visible); if(!visible) continue;
                    float angle=d*2.4f+clock*.2f;
                    bead.localPosition=new Vector3(Mathf.Cos(angle)*(.65f+density*.2f),.95f+Mathf.Sin(angle)*.7f,-.35f);
                    bead.localScale=Vector3.one*(.45f+.65f*density);
                    bead.localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);
                }
            }
        }
        // Reused silhouettes communicate effect identity through shape and motion, not glare.
        static void SmoothStatus(Transform effect,ref float visibility,bool active,Vector3 scale)
        {
            visibility=Mathf.MoveTowards(visibility,active ? 1 : 0,Time.unscaledDeltaTime*5);
            effect.gameObject.SetActive(visibility>.001f);
            effect.localScale=scale*Mathf.SmoothStep(0,1,visibility);
        }
        IEnumerator PlayReactionAccent(TurnResult result,Vector3 landing,string overrideKind=null,Action onImpact=null,Transform recipient=null)
        {
            var hitEnemy=recipient ? recipient : enemy;
            var home=hitEnemy==enemy ? enemyHome : hitEnemy ? hitEnemy.localPosition : Vector3.zero;
            string kind=overrideKind ?? result.Recipe?.VisualKey ?? Expeditions.ColorName(result.Actor);
            var color=result.Reaction!=null ? Palette.ReactionColor(result.Reaction) : Palette.PigmentColor(result.Actor);
            onImpact?.Invoke();
            int index=enemyRoots.IndexOf(hitEnemy);
            bool lethal=onImpact!=null && index>=0 && encounter!=null && !encounter.Enemies[index].Alive;
            if(index>=0)lastHitColors[index]=color;
            var profile=result.Reaction!=null ? new ReactionFeedbackProfile(result.Reaction) : default;
            float multiplier=(result.Critical ? 1.22f : 1)*(lethal ? 1.16f : 1)*(overrideKind!=null ? .62f : 1);
            float power=Mathf.Min(2.1f,(result.Reaction!=null ? profile.Scale : 1.25f)*multiplier);
            var shape=ReactionShape(kind);
            if(overrideKind==null && result.Recipe!=null)
            {
                if(result.Recipe.Drains || result.Reaction?.IsPure==true && result.Reaction.BaseColor==Pigment.Green)shape=ImpactShape.Drain;
                else if(kind=="초록" && result.Recipe.StopsCharge)shape=ImpactShape.Snare;
                else if((kind=="잔불" || kind=="주황") && result.Recipe.Burn>0 && !result.Recipe.Spreads)shape=ImpactShape.Scorch;
            }
            if(result.Reaction!=null)feedback?.EmitReaction(shape,landing+Vector3.back*.6f,color,result.Reaction,power,result.Critical && overrideKind==null);
            else if(result.Critical && overrideKind==null)feedback?.EmitCritical(shape,landing+Vector3.back*.6f,color,power);
            else feedback?.Emit(shape,landing+Vector3.back*.6f,color,power);
            // Chain finisher: each further mixed reaction in the turn bursts harder. Damage stops growing at the cap,
            // the spectacle keeps building: wave + gold (2), bloom + heavy recoil (3), extra blast (4+). Camera stays fixed.
            if(result.ChainStep>=2 && overrideKind==null)
            {
                int step=result.ChainStep;float chain=Mathf.Min(step-1,4);
                feedback?.Emit(ImpactShape.Wave,landing+Vector3.back*.7f,color,.9f+.4f*chain);
                feedback?.Emit(ImpactShape.Spread,landing+Vector3.back*.72f,Palette.Gold,.6f+.3f*chain);
                if(step>=3)
                {
                    feedback?.Emit(ImpactShape.Bloom,landing+Vector3.back*.74f,Color.Lerp(color,Palette.Gold,.35f),.8f+.3f*chain);
                }
                if(step>=4)feedback?.Emit(ImpactShape.Blast,landing+Vector3.back*.76f,color,1.1f+.25f*chain);
            }
            // Pure single-color stack: one heavy blast - layered burst, the strongest recoil and a short weighty hold below.
            if(result.Reaction?.IsPure==true && overrideKind==null)
            {
                feedback?.Emit(ImpactShape.Wave,landing+Vector3.back*.7f,color,1.9f);
                feedback?.Emit(ImpactShape.Bloom,landing+Vector3.back*.74f,color,1.6f);
                feedback?.Emit(ImpactShape.Blast,landing+Vector3.back*.76f,Color.Lerp(color,Palette.Ink,.15f),1.8f);
            }
            if(overrideKind==null && result.Recipe?.Vulnerability>0 && shape!=ImpactShape.Fracture)
                feedback?.Emit(ImpactShape.Fracture,landing+Vector3.back*.62f,Palette.PigmentColor(Pigment.Purple),power*.5f);
            bool heavyHit=result.Reaction!=null || result.Critical;
            float hurtPower=result.Reaction!=null ? profile.Recoil*multiplier : power;
            // The one recoil per hit carries the extra weight of a chain step (3+) or a pure blast.
            if(overrideKind==null && result.ChainStep>=3)hurtPower=Mathf.Max(hurtPower,1.1f+.25f*Mathf.Min(result.ChainStep-1,4));
            if(overrideKind==null && result.Reaction?.IsPure==true)hurtPower=Mathf.Max(hurtPower,2.2f);
            feedback?.KickAs(EnemyArt(hitEnemy),hurtPower,1,heavyHit ? ImpactMotion.Critical : ImpactMotion.Hit);
            if(onImpact!=null && result.Reaction!=null && overrideKind==null && hitEnemy)
                StampFloorPaint(hitEnemy.localPosition,color,Mathf.Min(1.35f,power*.65f));
            if(lethal && overrideKind==null)BeginEffectDefeat(hitEnemy);
            if(result.Reaction?.IsPure==true && overrideKind==null)yield return Animate(.07f,t=>{});
            yield return Animate(result.Reaction!=null ? .46f : .36f,t=>
            {
                float push=heavyHit ? .75f : .5f;
                if(result.Reaction!=null)push*=Mathf.Clamp(profile.Recoil/1.8f,.7f,1.15f);
                if(onImpact!=null && hitEnemy && !IsDefeatedBody(hitEnemy))hitEnemy.localPosition=home+SpatialHitDirection(result.ActorIndex,home)*(push*Mathf.Sin(t*Mathf.PI)*Mathf.Exp(-t*2));
            });
            if(onImpact!=null && hitEnemy && !IsDefeatedBody(hitEnemy))hitEnemy.localPosition=home;
        }
        static ImpactShape ReactionShape(string kind)
        {
            switch(kind)
            {
                case "잔불": case "주황": return ImpactShape.Flame;
                case "초록": return ImpactShape.Roots;
                case "보라": return ImpactShape.Fracture;
                case "크림": case "노랑": return ImpactShape.Ward;
                case "파랑": return ImpactShape.Wave;
                case "하늘": return ImpactShape.Pierce;
                case "분홍": case "흰색": return ImpactShape.Bloom;
                default: return ImpactShape.Blast;
            }
        }
        Transform EnemyArt(Transform root)
        { return root==enemy && bossBody ? bossBody : root ? root.Find("Encounter appearance") : null; }

        void CreateBossTell(Transform root,Transform decorations)
        {
            bossBody=root.Find("Ink silhouette"); bossDecorations=decorations;
            bossHead=bossBody.Find("Head and ears");
            bossBody.localPosition=new Vector3(0,.05f,0);
            bossBody.localScale=Vector3.one; bossBody.localRotation=Quaternion.identity;
            foreach(Transform child in bossBody)
            {
                if(child.name!="Ink paw") continue;
                var home=new Vector3(-.9f+bossPaws.Count*.6f,0,-.05f);
                child.localPosition=home; child.localRotation=Quaternion.identity;
                bossPaws.Add(child); bossPawHomes.Add(home);
            }
            bossGathering=Root("Gathering ink",decorations,new Vector3(-2.0f,1.5f,-.2f));
            Ellipse("Ink charge rim",bossGathering,Vector3.zero,new Vector2(.37f,.37f),Palette.Hex("#B499C8"),24);
            Ellipse("Ink charge core",bossGathering,new Vector3(0,0,-.02f),new Vector2(.28f,.28f),EnemyPaint,24);
            for(int i=0;i<5;i++) gatheringDrops.Add(Ellipse("Gathering droplet",bossGathering,Vector3.zero,new Vector2(.08f,.05f),Palette.Hex("#B499C8"),8));
            bossGathering.gameObject.SetActive(false);
        }

        void PoseBossTell(EnemyIntent intent,float readiness,float clock)
        {
            if(!bossBody) return;
            float pulse=Mathf.Sin(clock*3.4f);
            readiness=Mathf.Clamp01(readiness);
            Vector3 scale=Vector3.one, offset=Vector3.zero;
            float angle=0;
            if(intent.Guard) { scale=Vector3.one; offset=new Vector3(.16f,-.08f,0); angle=-4; }
            else if(intent.Charge) { scale=Vector3.one; offset=new Vector3(.34f,-.06f,0); angle=7; }
            else if(intent.Ranged) { scale=new Vector3(.97f,1.08f,1); offset=new Vector3(.08f,.05f,0); angle=-4; }
            else { scale=new Vector3(.96f,1.06f,1); offset=new Vector3(.12f,.08f,0); angle=-12; }
            bossBody.localPosition=new Vector3(0,.05f,0)+offset*readiness+Vector3.up*(pulse*.018f);
            bossBody.localScale=Vector3.Lerp(Vector3.one,scale,readiness);
            bossBody.localRotation=Quaternion.Euler(0,0,angle*readiness);
            bossDecorations.localPosition=bossBody.localPosition-new Vector3(0,.05f,0);
            bossDecorations.localScale=bossBody.localScale;
            bossDecorations.localRotation=bossBody.localRotation;
            if(bossHead) bossHead.localPosition=new Vector3(intent.Guard ? .35f*readiness : 0,intent.Guard ? -.2f*readiness : 0,-.02f);
            for(int i=0;i<bossPaws.Count;i++)
            {
                bool raised=!intent.Guard && !intent.Charge && !intent.Ranged && i<2;
                bossPaws[i].localPosition=bossPawHomes[i]+Vector3.up*(raised ? .65f*readiness : 0);
                bossPaws[i].localRotation=Quaternion.Euler(0,0,raised ? 42*readiness : 0);
            }
            bossGathering.gameObject.SetActive(intent.Ranged && readiness>.1f);
            if(intent.Ranged)
            {
                bossGathering.localScale=Vector3.one*((.8f+.12f*pulse)*readiness);
                for(int i=0;i<gatheringDrops.Count;i++)
                {
                    float a=clock*2+i*Mathf.PI*2/gatheringDrops.Count;
                    float radius=.53f+.10f*Mathf.Sin(clock*4+i);
                    gatheringDrops[i].localPosition=new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,-.025f);
                }
            }
        }

        public void SelectEnemy(int index)
        {
            if(index<0 || index>=enemyRoots.Count) return;
            enemy=enemyRoots[index]; enemyHome=enemy.localPosition;
            paintSpots.Clear();
            foreach(var child in enemy.GetComponentsInChildren<Transform>(true)) if(child.name=="Paint on inkbeast") paintSpots.Add(child);
        }

        public void SyncEnemies(CombatModel model)
        {
            for(int i=0;i<enemyRoots.Count;i++) enemyRoots[i].gameObject.SetActive(model.Enemies[i].Alive);
            for(int i=0;i<heroes.Count;i++) heroes[i].gameObject.SetActive(model.Painters[i].Alive);
        }

        static void FillRing(Mesh mesh,float fraction,float outer,float inner)
        {
            const int segments=64;
            var vertices=new Vector3[(segments+1)*2]; var triangles=new int[segments*6];
            for(int i=0;i<=segments;i++)
            {
                float angle=Mathf.PI*.5f-i/(float)segments*Mathf.PI*2*Mathf.Clamp01(fraction);
                var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                vertices[i*2]=direction*outer; vertices[i*2+1]=direction*inner;
                if(i==segments) continue;
                int v=i*2, t=i*6;
                triangles[t]=v; triangles[t+1]=v+2; triangles[t+2]=v+1;
                triangles[t+3]=v+1; triangles[t+4]=v+2; triangles[t+5]=v+3;
            }
            mesh.Clear(); mesh.vertices=vertices; mesh.triangles=triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        }
        Transform MakeHealthRing(string label,Transform parent,float outer,float inner,Color color,out Mesh mesh)
        {
            var root=Root(label,parent,Vector3.zero);
            mesh=new Mesh { name=label, hideFlags=HideFlags.DontSave }; owned.Add(mesh);
            FillRing(mesh,1,outer,inner);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Mat(color);
            return root;
        }
        Transform MakeSelectionRing(string label,Transform parent,float outer,float inner,Color color)
        {
            // The entire contrasted selection stroke fits in the health ring's empty center.
            var outline=MakeHealthRing(label,parent,outer+.025f,inner-.025f,Palette.Ink,out _);
            outline.localPosition=new Vector3(0,.008f,0);
            var keyline=MakeHealthRing("Selection keyline",outline,outer+.012f,inner-.012f,Palette.Paper,out _);
            keyline.localPosition=Vector3.up*.001f;
            var stroke=MakeHealthRing("Selection highlight",outline,outer,inner,color,out _);
            stroke.localPosition=Vector3.up*.002f;
            return outline;
        }
        DamageRing MakeDamageRing(string label,Transform parent,float outer,float inner,Color color)
        {
            var arc=MakeHealthRing(label,parent,outer,inner,Palette.HealthTrail(color),out var mesh);
            arc.localPosition=Vector3.up*.004f;
            mesh.MarkDynamic(); arc.gameObject.SetActive(false);
            return new DamageRing { Arc=arc,Mesh=mesh,Vertices=mesh.vertices };
        }
        static void DrawDamageRing(DamageRing ring,float outer,float inner)
        {
            ring.Arc.gameObject.SetActive(ring.State.HasTrail);
            if(!ring.State.HasTrail)
            { if(ring.State.CurrentFraction<=0) ring.Arc.parent.gameObject.SetActive(false); return; }
            int segments=ring.Vertices.Length/2-1;
            float start=(float)ring.State.CurrentFraction, end=(float)ring.State.TrailingFraction;
            for(int i=0;i<=segments;i++)
            {
                float angle=Mathf.PI*.5f-Mathf.PI*2*Mathf.Lerp(start,end,i/(float)segments);
                var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                ring.Vertices[i*2]=direction*outer; ring.Vertices[i*2+1]=direction*inner;
            }
            ring.Mesh.vertices=ring.Vertices; ring.Mesh.RecalculateBounds();
        }
        void UpdateHealthTrails()
        {
            foreach(var ring in painterDamageRings) if(ring.State.Advance(Time.unscaledDeltaTime)) DrawDamageRing(ring,.77f,.66f);
            foreach(var ring in enemyDamageRings) if(ring.State.Advance(Time.unscaledDeltaTime)) DrawDamageRing(ring,encounter?.IsBossRound==true ? 1.42f : .79f,encounter?.IsBossRound==true ? 1.31f : .67f);
        }
        public void ShowPainterHealth(CombatModel model,int focused)
        {
            int index=model.Phase==BattlePhase.Enemy ? model.DefenderIndex : focused;
            for(int i=0;i<heroes.Count && i<model.Painters.Count;i++)
            {
                if(i>=painterHealthRings.Count)
                {
                    var ring=MakeHealthRing("Painter health ring "+i,world,.80f,.63f,Palette.HealthEmpty,out _);
                    var arc=MakeHealthRing("Painter health arc "+i,ring,.77f,.66f,Palette.Gold,out var mesh);
                    arc.localPosition=Vector3.up*.005f;
                    painterDamageRings.Add(MakeDamageRing("Painter damage trail "+i,ring,.77f,.66f,Palette.Gold));
                    var selection=MakeSelectionRing("Painter selection "+i,ring,.58f,.41f,PainterSelectionColor);
                    painterHealthRings.Add(ring); painterHealthArcs.Add(arc); painterHealthMeshes.Add(mesh); painterSelections.Add(selection);
                }
                var painter=model.Painters[i];
                var healthRing=painterHealthRings[i];
                healthRing.SetParent(heroes[i],false); healthRing.localPosition=new Vector3(0,.035f,0);
                FillRing(painterHealthMeshes[i],painter.Health/(float)PainterState.MaxHealth,.77f,.66f);
                var healthColor=painter.Health<=PainterState.MaxHealth/3 ? Palette.PigmentColor(Pigment.Red) : Palette.PigmentColor(painter.Color);
                painterHealthArcs[i].GetComponent<MeshRenderer>().sharedMaterial=Mat(healthColor);
                var damage=painterDamageRings[i]; damage.State.SetHealth(painter.Health,PainterState.MaxHealth);
                healthRing.gameObject.SetActive(model.Phase!=BattlePhase.Setup && (painter.Alive || damage.State.HasTrail));
                damage.Arc.GetComponent<MeshRenderer>().sharedMaterial=Mat(Palette.HealthTrail(healthColor));
                DrawDamageRing(damage,.77f,.66f);
                painterSelections[i].gameObject.SetActive(i==index && painter.Alive && !model.Finished && model.Phase!=BattlePhase.RoundCleared);
            }
        }
        public void ShowEnemyHealth(CombatModel model)
        {
            for(int i=0;i<enemyHealthArcs.Count && i<model.Enemies.Count;i++)
            {
                float outer=model.IsBossRound ? 1.42f : .79f,inner=model.IsBossRound ? 1.31f : .67f;
                FillRing(enemyHealthMeshes[i],model.Enemies[i].Health/(float)model.Enemies[i].MaxHealth,outer,inner);
                var damage=enemyDamageRings[i]; damage.State.SetHealth(model.Enemies[i].Health,model.Enemies[i].MaxHealth);
                damage.Arc.parent.gameObject.SetActive(model.Enemies[i].Alive || damage.State.HasTrail);
                DrawDamageRing(damage,outer,inner);
            }
            var marked=model.Phase==BattlePhase.Enemy ? model.ActingEnemy : model.Target;
            for(int i=0;i<enemySelectionRings.Count;i++)
                enemySelectionRings[i].gameObject.SetActive(model.Enemies[i].Alive && ReferenceEquals(model.Enemies[i],marked) && !model.Finished && model.Phase!=BattlePhase.RoundCleared && model.Phase!=BattlePhase.Setup);
            for(int i=0;i<regionalTells.Count;i++)
            {
                var state=model.Enemies[i];
                regionalTells[i].gameObject.SetActive(state.Alive && !model.Finished && (state.CounterReady && !state.Stopped || state.IceArmor>0 || state.Trait==EnemyTrait.BellKeeper && !state.Stopped));
            }
        }
        public void ShowEnemyArmorBreak(int index)
        {
            if(index<0 || index>=enemyRoots.Count) return;
            feedback?.Emit(ImpactShape.Shatter,enemyRoots[index].TransformPoint(PaintCenter)+Vector3.back*.55f,ParryColor,1.05f);
        }
        public void ShowPaintWash(int index)
        {
            if(index<0 || index>=enemyRoots.Count)return;
            feedback?.Emit(ImpactShape.Coat,enemyRoots[index].TransformPoint(PaintCenter)+Vector3.back*.55f,Palette.Paper,.48f);
        }
        public void ShowBurnHit(int index,int damage)
        {
            if(damage<=0 || index<0 || index>=enemyRoots.Count) return;
            var root=enemyRoots[index];var color=Palette.PigmentColor(Pigment.Orange);
            lastHitColors[index]=color;
            feedback?.Emit(ImpactShape.Flame,root.TransformPoint(PaintCenter)+Vector3.back*.55f,color,encounter.Enemies[index].Alive ? .9f : 1.2f);
            feedback?.KickAs(EnemyArt(root),encounter.Enemies[index].Alive ? 1.35f : 1.65f,1,ImpactMotion.Critical);
        }
        void Shadow(Transform parent,float width)
        {
            var s=Ellipse("Paper shadow",parent,new Vector3(0,.01f,0),new Vector2(width,.38f*width),Palette.Forest);
            s.rotation=Quaternion.Euler(90,0,0);
        }
        public void SetParty(IReadOnlyList<Pigment> colors,IReadOnlyList<int> ids=null)
        {
            if(!world) return;
            feedback?.Clear();
            foreach(var ring in painterDamageRings) { ring.State.Clear(); ring.Arc.gameObject.SetActive(false); }
            foreach(var ring in painterHealthRings) if(ring) { ring.SetParent(world,false); ring.gameObject.SetActive(false); }
            foreach(var hero in heroes) if(hero) Release(hero.gameObject);
            heroes.Clear(); homes.Clear(); brushes.Clear();brushTrails.Clear();pressPunchPainter=-1;painterRigs.Clear(); allyEffects.Clear();painterShades.Clear();
            for(int i=0;i<colors.Count;i++)
            {
                Pigment pigment=colors[i]; Color color=Palette.PigmentColor(pigment);
                var home=FormationHome(i,colors.Count);
                var hero=Root("Painter "+pigment,world,home); homes.Add(home); heroes.Add(hero); Shadow(hero,.4f);
                var doll=Root("Paper doll",hero,Vector3.zero);
                var rig=new PainterRig {Body=doll};painterRigs.Add(rig);
                Polygon("Cloak",doll,new Vector3(0,0,.01f),color,new Vector2(-.43f,.12f),new Vector2(.43f,.12f),
                    new Vector2(.3f,1.05f),new Vector2(-.25f,1.14f));
                Polygon("Cloak fold",doll,new Vector3(0,0,-.01f),Color.Lerp(color,Palette.Ink,.25f),
                    new Vector2(-.43f,.12f),new Vector2(-.12f,.12f),new Vector2(-.05f,.95f),new Vector2(-.25f,1.14f));
                Ellipse("Face",doll,new Vector3(.02f,1.24f,-.03f),new Vector2(.24f,.26f),Palette.Skin);
                Ellipse("Hair",doll,new Vector3(-.03f,1.39f,-.04f),new Vector2(.29f,.17f),Palette.Ink);
                if(pigment==Pigment.Yellow || pigment==Pigment.White)
                    Polygon("Pointed hat",doll,new Vector3(0,0,-.06f),color,new Vector2(-.45f,1.4f),new Vector2(.37f,1.4f),new Vector2(-.15f,2.05f));
                else Ellipse("Beret",doll,new Vector3(-.03f,1.53f,-.06f),new Vector2(.35f,.15f),color);
                Ellipse("Eye",doll,new Vector3(.15f,1.26f,-.07f),new Vector2(.027f,.033f),Palette.Ink,10);
                var brush = Root("Brush grip", doll, new Vector3(.32f, .55f, -.09f));
                brushes.Add(brush); CreateBrushTrail(brush,color);
                Polygon("Brush",brush,Vector3.zero,Palette.Moon,new Vector2(0,0),new Vector2(.07f,-.02f),new Vector2(.43f,.9f),new Vector2(.35f,.92f));
                Polygon("Brush tip",brush,new Vector3(0,0,-.01f),color,new Vector2(.32f,.86f),new Vector2(.46f,.82f),new Vector2(.48f,1.15f));
                for(int leg=0;leg<2;leg++) rig.Feet[leg]=Ellipse("Boot",doll,new Vector3(-.18f+leg*.34f,.05f,-.05f),new Vector2(.14f,.1f),Palette.Ink,12);
                for(int arm=0;arm<2;arm++)
                {
                    for(int bone=0;bone<2;bone++)rig.Arms[arm*2+bone]=Polygon(arm==0 ? "Brush sleeve" : "Balance sleeve",doll,Vector3.zero,Color.Lerp(color,Palette.Ink,.12f),new Vector2(-.07f,0),new Vector2(.07f,0),new Vector2(.065f,1),new Vector2(-.065f,1));
                    rig.Hands[arm]=Ellipse(arm==0 ? "Grip hand" : "Balance hand",doll,Vector3.zero,new Vector2(.085f,.075f),Palette.Skin,12);
                }
                PosePainterLimbs(i,HeldBrush,0,0);
                int variant=ids!=null && i<ids.Count ? ids[i]%3 : 0;
                if(ids!=null && i<ids.Count) hero.name=PainterRoster.Get(ids[i]).Name;
                if(variant==1)
                {
                    Polygon("Long scarf",doll,new Vector3(0,0,-.11f),Palette.Paper,new Vector2(-.25f,1.05f),new Vector2(.3f,1.05f),new Vector2(.62f,.45f),new Vector2(.35f,.5f));
                    Ellipse("Hat flower",doll,new Vector3(-.29f,1.58f,-.12f),new Vector2(.13f,.13f),Palette.Gold,6);
                }
                if(variant==2)
                {
                    Ellipse("Moon brooch",doll,new Vector3(.05f,.83f,-.12f),new Vector2(.12f,.14f),Palette.Gold,5);
                    Polygon("Ribbon",doll,new Vector3(0,0,-.12f),Palette.Wine,new Vector2(-.25f,1.44f),new Vector2(.24f,1.44f),new Vector2(0,1.65f));
                }
                CreateAllyEffects(hero,i);
                CreateHurtExpression(doll);
                var renderers=doll.GetComponentsInChildren<Renderer>(true);
                var shade=new PainterShade {Renderers=renderers,Colors=new Color[renderers.Length]};
                for(int r=0;r<renderers.Length;r++)shade.Colors[r]=renderers[r].sharedMaterial.GetColor("_BaseColor");
                painterShades.Add(shade);
            }
        }
        void PosePainterLimbs(int index,Vector3 grip,float twoHands,float stance)
        {
            if(index<0 || index>=painterRigs.Count)return;
            var rig=painterRigs[index];var body=rig.Body;
            for(int arm=0;arm<2;arm++)
            {
                var shoulder=new Vector3(arm==0 ? .23f : -.19f,.90f,-.075f);
                var hand=arm==0 ? grip+new Vector3(.015f,0,-.035f) : Vector3.Lerp(new Vector3(-.34f,.66f+stance*.07f,-.12f),grip+new Vector3(-.13f,-.1f,-.02f),twoHands);
                var elbow=(shoulder+hand)*.5f+new Vector3(arm==0 ? .08f : -.10f,-.075f,-.025f);
                for(int bone=0;bone<2;bone++)
                {
                    var a=bone==0 ? shoulder : elbow;var b=bone==0 ? elbow : hand;var d=b-a;var sleeve=rig.Arms[arm*2+bone];
                    sleeve.localPosition=a;sleeve.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(d.x,d.y)*Mathf.Rad2Deg);
                    sleeve.localScale=new Vector3(1,new Vector2(d.x,d.y).magnitude,1);
                }
                rig.Hands[arm].localPosition=hand;
            }
            var inverse=Quaternion.Inverse(body.localRotation);
            for(int leg=0;leg<2;leg++)
            {
                var plant=new Vector3(leg==0 ? -.18f-.07f*stance : .16f+.11f*stance,.05f,-.05f);
                rig.Feet[leg].localPosition=inverse*(plant-body.localPosition);
                rig.Feet[leg].localRotation=inverse;
            }
        }
        static float AttackLean(PainterAttackMotion motion,int part)
        {
            if(motion==PainterAttackMotion.Cross)return part%2==0 ? -5 : 5;
            if(motion==PainterAttackMotion.Rapid)return part==0 ? -2.5f : part==1 ? 2 : -7;
            if(motion==PainterAttackMotion.Thrust)return part==1 ? 3 : -9;
            return motion==PainterAttackMotion.Heavy ? -7 : -5;
        }
        static Vector3 AttackGrip(PainterAttackMotion motion,int part,bool windup)
        {
            switch(motion)
            {
                case PainterAttackMotion.Heavy:return windup ? new Vector3(.02f,1.10f,-.12f) : new Vector3(.44f,.63f,-.15f);
                case PainterAttackMotion.Thrust:return windup ? new Vector3(.08f,.75f,-.12f) : new Vector3(.56f,part==1 ? .97f : .78f,-.17f);
                case PainterAttackMotion.Cross:return windup ? new Vector3(.12f,.97f,-.12f) : new Vector3(.40f,part%2==0 ? .64f : 1.02f,-.15f);
                case PainterAttackMotion.Sweep:return windup ? new Vector3(-.02f,.84f,-.12f) : new Vector3(.52f,part==0 ? .83f : .60f,-.16f);
                default:return windup ? new Vector3(.16f,.80f,-.12f) : new Vector3(.46f,part==0 ? .73f : part==1 ? .96f : .60f,-.16f);
            }
        }
        void PoseAttackBody(int index,PainterAttackMotion motion,int part,float ready,float strike)
        {
            if(index<0 || index>=painterRigs.Count)return;
            var body=painterRigs[index].Body;float punch=skillSwing ? 1.12f : 1;
            float lean=Mathf.Lerp(motion==PainterAttackMotion.Heavy ? 5 : 2,AttackLean(motion,part),strike)*ready*punch;
            float yaw=motion==PainterAttackMotion.Sweep ? Mathf.Lerp(-10,part==0 ? 12 : -8,strike) : motion==PainterAttackMotion.Cross ? (part%2==0 ? -6 : 6)*strike : 0;
            body.localRotation=Quaternion.Euler(0,yaw*ready,lean);
            float transfer=(motion==PainterAttackMotion.Thrust ? .18f : motion==PainterAttackMotion.Heavy ? .08f : .10f)*strike*ready;
            body.localPosition=new Vector3(transfer,-.025f*strike*ready,0);
            var grip=Vector3.Lerp(HeldBrush,AttackGrip(motion,part,true),ready);
            brushes[index].localPosition=Vector3.Lerp(grip,AttackGrip(motion,part,false),strike);
            PosePainterLimbs(index,brushes[index].localPosition,motion==PainterAttackMotion.Heavy ? ready : 0,ready);
        }
        void ShadePainter(int index,bool inactive,float delta)
        {
            if(index>=painterShades.Count)return;
            var shade=painterShades[index];float previous=shade.Amount;
            shade.Amount=Mathf.MoveTowards(previous,inactive ? .3f : 0,delta*2);
            if(Mathf.Approximately(previous,shade.Amount))return;
            for(int r=0;r<shade.Renderers.Length;r++)if(shade.Renderers[r])
            {
                shade.Renderers[r].GetPropertyBlock(shade.Block);
                shade.Block.SetColor(BaseColorId,Color.Lerp(shade.Colors[r],Palette.Ink,shade.Amount));
                shade.Renderers[r].SetPropertyBlock(shade.Block);
            }
        }
        void CreateAllyEffects(Transform hero,int index)
        {
            var effects=new AllyEffects();
            Color pink=Palette.MixColor(CombatModel.Recipes[3]);
            Color cream=Palette.Shield;
            effects.Healing=Root("Healing bloom "+index,hero,Vector3.zero);
            for(int i=0;i<6;i++) effects.Petals.Add(Ellipse("Healing petal",effects.Healing,Vector3.zero,new Vector2(.13f,.065f),pink,10));
            for(int i=0;i<3;i++)
            {
                var cross=Root("Healing cross",effects.Healing,Vector3.zero);
                Polygon("Cross upright",cross,Vector3.zero,pink,new Vector2(-.035f,-.13f),new Vector2(.035f,-.13f),new Vector2(.035f,.13f),new Vector2(-.035f,.13f));
                Polygon("Cross arms",cross,new Vector3(0,0,-.005f),pink,new Vector2(-.13f,-.035f),new Vector2(.13f,-.035f),new Vector2(.13f,.035f),new Vector2(-.13f,.035f));
                effects.Crosses.Add(cross);
            }
            effects.Healing.gameObject.SetActive(false);
            effects.Ward=Root("Painter ward "+index,hero,Vector3.zero);
            var outline=MakeHealthRing("Shield outline",effects.Ward,.98f,.92f,cream,out effects.WardMesh);
            outline.localPosition=new Vector3(0,1,-.24f);
            outline.localRotation=Quaternion.Euler(90,0,0);
            outline.localScale=new Vector3(.72f,1,1.04f);
            for(int i=0;i<3;i++) Ellipse("Ward sparkle",effects.Ward,new Vector3((i-1)*.65f,i==1 ? 2.03f : 1,-.26f),new Vector2(.075f,.075f),cream,4);
            effects.Ward.gameObject.SetActive(false);
            effects.Absorption=Root("Shield absorption "+index,hero,new Vector3(0,1,-.42f));
            for(int i=0;i<6;i++)
            {
                float angle=i*Mathf.PI/3;
                var shard=Ellipse("Shield impact shard",effects.Absorption,new Vector3(Mathf.Cos(angle)*.72f,Mathf.Sin(angle)*.9f,0),new Vector2(.055f,.17f),Palette.Shield,4);
                shard.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg-90);
            }
            effects.Absorption.gameObject.SetActive(false);
            effects.Charge=Root("Charge blessing "+index,hero,new Vector3(0,1.55f,-.32f));
            for(int i=0;i<3;i++)
            {
                var point=new Vector3((i-1)*.31f,i==1 ? .18f : 0,-.01f*i);
                Ellipse("Charge mote outline",effects.Charge,point,new Vector2(.068f,.095f),Palette.Ink,4);
                Ellipse("Quiet charge mote",effects.Charge,point+Vector3.back*.005f,new Vector2(.05f,.075f),Color.Lerp(Palette.SkillResource,Palette.Paper,.15f),4);
            }
            effects.Charge.gameObject.SetActive(false);
            allyEffects.Add(effects);
        }
        public void ShowShieldAbsorption(int painter,int amount)
        {
            if(amount<=0 || painter<0 || painter>=allyEffects.Count) return;
            var effect=allyEffects[painter];
            effect.AbsorptionAge=0; effect.Absorption.localScale=Vector3.one*.9f;
            foreach(Transform shard in effect.Absorption) shard.localScale=Vector3.one*.6f;
            effect.Absorption.gameObject.SetActive(true);
            bool broken=encounter!=null && encounter.Painters[painter].Shield==0;
            feedback?.Emit(broken ? ImpactShape.Shatter : ImpactShape.Ward,heroes[painter].position+new Vector3(0,1,-.55f),Palette.Shield,broken ? 1.12f : .86f);
        }
        public void ShowReceivedHit(int painter,int healthDamage,TimingGrade defense,bool ranged)
        {
            if(painter<0 || painter>=heroes.Count) return;
            var point=heroes[painter].position+new Vector3(0,1.08f,-.55f);
            if(defense!=TimingGrade.Miss)
            {
                bool perfect=defense==TimingGrade.Perfect;
                float power=(ranged ? .65f : .78f)*(perfect ? 1.12f : 1);
                var contact=point+Vector3.right*.28f;
                if(perfect)feedback?.EmitCritical(ranged ? ImpactShape.Block : ImpactShape.Parry,contact,ParryColor,power);
                else feedback?.Emit(ranged ? ImpactShape.Block : ImpactShape.Parry,contact,ParryColor,power);
                feedback?.KickAs(heroes[painter].GetChild(1),(ranged ? .68f : .88f)*(perfect ? 1.2f : 1),-1,ranged ? ImpactMotion.Block : ImpactMotion.Parry);
                if(perfect)feedback?.Emit(ImpactShape.Charge,point+Vector3.up*.12f,Palette.SkillResource,.55f);
                if(!ranged && enemy)feedback?.KickAs(EnemyArt(enemy),perfect ? .95f : .65f,1,ImpactMotion.Counter);
            }
            else if(healthDamage>0)
            {
                feedback?.Emit(ImpactShape.Hurt,point,Palette.PigmentColor(Pigment.Red),.85f);
                feedback?.Kick(heroes[painter].GetChild(1),1.1f,-1);
            }
        }
        public void ShowPassive(TurnResult result)
        {
            if(string.IsNullOrEmpty(result.PassiveTriggered) || result.ActorIndex<0 || result.ActorIndex>=heroes.Count)return;
            feedback?.EmitPassive(heroes[result.ActorIndex],Palette.PigmentColor(result.Actor));
        }
        public void ShowAllyEffect(TurnResult result,int onlyPainter=-1)
        {
            if(result.Reaction==null && result.Source!=AttackSource.Skill && string.IsNullOrEmpty(result.PassiveTriggered)) return;
            if(result.Allies==null) return;
            float fullness=(float)(result.Reaction?.Fullness ?? Math.Min(1,result.IncomingPercent/100));
            bool pure=result.Reaction?.IsPure ?? false;
            foreach(var ally in result.Allies)
            {
                if(ally.PainterIndex<0 || ally.PainterIndex>=allyEffects.Count || onlyPainter>=0 && ally.PainterIndex!=onlyPainter) continue;
                var effect=allyEffects[ally.PainterIndex];
                if(ally.Charge>0 && (result.Reaction!=null || result.Source==AttackSource.Skill))
                    feedback?.Emit(ImpactShape.Charge,heroes[ally.PainterIndex].position+new Vector3(0,1.1f,-.45f),Palette.SkillResource,.68f);
                if(ally.Healing>0)
                {
                    feedback?.Emit(ImpactShape.Bloom,heroes[ally.PainterIndex].position+new Vector3(0,1,-.45f),Palette.MixColor(CombatModel.Recipes[3]),ReactionFeedbackProfile.SupportScale(ally.Healing,pure));
                    effect.HealingPower=pure ? 1.3f : .45f+.7f*fullness;
                    for(int i=0;i<effect.Petals.Count;i++) effect.Petals[i].gameObject.SetActive(i<Mathf.Clamp(Mathf.CeilToInt(ally.Healing/2f),2,6));
                    for(int i=0;i<effect.Crosses.Count;i++) effect.Crosses[i].gameObject.SetActive(i<Mathf.Clamp(Mathf.CeilToInt(ally.Healing/4f),1,3));
                    effect.HealingAge=0; effect.Healing.gameObject.SetActive(true);
                }
                if(ally.Shield>0)
                {
                    feedback?.Emit(ImpactShape.Ward,heroes[ally.PainterIndex].position+new Vector3(0,1,-.45f),Palette.Shield,ReactionFeedbackProfile.SupportScale(ally.Shield,pure));
                    effect.WardPower=pure ? 1.3f : .45f+.7f*fullness;
                    FillRing(effect.WardMesh,1,.98f,.965f-.13f*Mathf.Clamp01(ally.Shield/20f));
                    effect.WardAge=0; effect.Ward.gameObject.SetActive(true);
                }
            }
        }
        IEnumerator PlaySupportTrails(TurnResult result,Vector3 landing,Action<int> onAllyImpact=null)
        {
            if(result.Allies==null) yield break;
            bool drain=result.Recipe?.Drains==true || result.Reaction?.IsPure==true && result.Actor==Pigment.Green;
            var delivered=new bool[result.Allies.Count];
            void Deliver(int index)
            {
                if(delivered[index]) return; delivered[index]=true;
                int recipient=result.Allies[index].PainterIndex;
                if(onAllyImpact!=null) onAllyImpact(recipient); else ShowAllyEffect(result,recipient);
            }
            for(int i=0;i<result.Allies.Count;i++)
                if(result.Allies[i].Charge<=0 && !(drain && result.Allies[i].Healing>0)) Deliver(i);
            bool any=false;
            foreach(var ally in result.Allies) if(ally.Charge>0 || drain && ally.Healing>0) any=true;
            if(!any) yield break;
            foreach(var drop in droplets) drop.gameObject.SetActive(false);
            for(int a=0;a<result.Allies.Count;a++)
            {
                var ally=result.Allies[a]; if(ally.Charge<=0 && !(drain && ally.Healing>0)) continue;
                for(int d=0;d<3 && a*3+d<droplets.Count;d++)
                    ColorEffect(droplets[a*3+d],PaintMat(ally.Charge>0 ? Palette.SkillResource : Palette.PigmentColor(Pigment.Green)));
            }
            yield return Animate(.32f,t=>
            {
                for(int a=0;a<result.Allies.Count;a++)
                {
                    var ally=result.Allies[a]; if(ally.Charge<=0 && !(drain && ally.Healing>0)) continue;
                    var destination=heroes[ally.PainterIndex].position+new Vector3(0,1.3f,-.4f);
                    for(int d=0;d<3 && a*3+d<droplets.Count;d++)
                    {
                        var drop=droplets[a*3+d]; float u=Mathf.Clamp01(t*1.35f-d*.12f);
                        drop.position=Vector3.Lerp(landing,destination,u)+Vector3.up*(Mathf.Sin(u*Mathf.PI)*(.4f+d*.12f));
                        drop.localScale=Vector3.one*(Mathf.Sin(u*Mathf.PI)*(.5f+.4f*Mathf.Clamp01((ally.Charge+ally.Healing)/30f)));
                    }
                    if(t*1.35f>=1) Deliver(a);
                }
            });
            foreach(var drop in droplets) drop.gameObject.SetActive(false);
            for(int i=0;i<result.Allies.Count;i++) Deliver(i);
        }
        void UpdateAllyEffects(float clock)
        {
            for(int i=0;i<allyEffects.Count;i++)
            {
                var effect=allyEffects[i];
                if(effect.AbsorptionAge<.45f)
                {
                    effect.AbsorptionAge+=Time.unscaledDeltaTime;
                    float t=Mathf.Clamp01(effect.AbsorptionAge/.45f);
                    effect.Absorption.localScale=Vector3.one*(.9f+.22f*t);
                    foreach(Transform shard in effect.Absorption) shard.localScale=Vector3.one*Mathf.Sin((.2f+.8f*t)*Mathf.PI);
                    if(t>=1) effect.Absorption.gameObject.SetActive(false);
                }
                if(effect.HealingAge<.8f)
                {
                    effect.HealingAge+=Time.unscaledDeltaTime;
                    float progress=Mathf.Clamp01(effect.HealingAge/.8f);
                    float size=Mathf.Sin(progress*Mathf.PI)*effect.HealingPower;
                    for(int p=0;p<effect.Petals.Count;p++)
                    {
                        float angle=p*2.4f+progress*1.3f;
                        effect.Petals[p].localPosition=new Vector3(Mathf.Cos(angle)*(.4f+progress*.25f),.35f+progress*1.5f+Mathf.Sin(angle)*.3f,-.26f);
                        effect.Petals[p].localScale=Vector3.one*size;
                        effect.Petals[p].localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
                    }
                    for(int p=0;p<effect.Crosses.Count;p++)
                    {
                        effect.Crosses[p].localPosition=new Vector3((p-1)*.4f,.55f+p*.3f+progress*.9f,-.3f);
                        effect.Crosses[p].localScale=Vector3.one*size;
                    }
                    if(progress>=1) effect.Healing.gameObject.SetActive(false);
                }
                bool shielded=encounter!=null && i<encounter.Painters.Count && encounter.Painters[i].Alive && encounter.Painters[i].Shield>0 && !encounter.Finished;
                effect.WardAge+=Time.unscaledDeltaTime;
                float flare=Mathf.Max(0,1-effect.WardAge/.65f);
                SmoothStatus(effect.Ward,ref effect.WardVisibility,shielded,Vector3.one*(1+flare*.05f*effect.WardPower+Mathf.Sin(clock*2.2f)*.015f));
                bool living=encounter!=null && i<encounter.Painters.Count && encounter.Painters[i].Alive && !encounter.Finished;
                if(living)
                {
                    int charge=encounter.Painters[i].Charge;
                    if(effect.LastCharge>=0 && charge>effect.LastCharge) effect.ChargeAge=0;
                    effect.LastCharge=charge;
                }
                effect.ChargeAge+=Time.unscaledDeltaTime;
                bool charged=living && effect.ChargeAge<.65f;
                SmoothStatus(effect.Charge,ref effect.ChargeVisibility,charged,Vector3.one*(1+.025f*Mathf.Sin(clock*2+i)));
                effect.Charge.localPosition=new Vector3(0,1.55f+.025f*Mathf.Sin(clock*1.5f+i),-.32f);
            }
        }
        void Update()
        {
            if(paused) return;
            TickPressPunch(Time.unscaledDeltaTime);
            TickSpatialStage(Time.unscaledDeltaTime);
            if(Application.isPlaying) tellTime+=Time.unscaledDeltaTime;
            float t=Application.isPlaying?Time.unscaledTime:Time.realtimeSinceStartup;
            if(Application.isPlaying) { UpdateAllyEffects(t); UpdatePaintVisuals(t); UpdateHealthTrails(); }
            for(int i=0;i<heroes.Count;i++)
            {
                var hero=heroes[i]; if(!hero || hero.childCount<2 || i == attacker || playingEnemyAction) continue;
                bool rest=encounter!=null && !encounter.Finished && encounter.Phase!=BattlePhase.Enemy && encounter.HasActed(i);
                // Everyone who can still act breathes on the same beat, so no painter reads as "next in line";
                // painters who already acted settle into a slow, quiet sway of their own.
                float beat=rest ? Mathf.Sin(t*1.1f+i) : Mathf.Sin(t*2.6f);
                hero.GetChild(1).localPosition=new Vector3(0,(rest ? .012f : .04f)*beat,0);
                hero.GetChild(1).localRotation=Quaternion.Euler(0,0,(rest ? .6f : 1.4f)*(rest ? Mathf.Sin(t*.9f+i) : Mathf.Sin(t*1.3f)));
                float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*18);
                brushes[i].localPosition=Vector3.Lerp(brushes[i].localPosition,rest ? RestingBrush : HeldBrush,blend);
                brushes[i].localRotation=Quaternion.Slerp(brushes[i].localRotation,rest ? RestingBrushRotation : Quaternion.identity,blend);
            }
            if(enemy && attacker < 0 && !playingEnemyAction && !IsDefeatedBody(enemy)) enemy.localScale=new Vector3(1,1+.015f*Mathf.Sin(t*1.8f),1);
            if(bossBody && !playingEnemyAction && attacker<0 && !IsDefeatedBody(enemy))
            {
                bool preparing=encounter!=null && encounter.IsBossRound && encounter.Phase==BattlePhase.Choose;
                PoseBossTell(encounter?.Intent ?? default,preparing ? .92f+.06f*Mathf.Sin(tellTime*2) : 0,tellTime);
            }
            if(encounter!=null && !playingEnemyAction && attacker<0)
                for(int i=0;i<enemyRoots.Count;i++) if(encounter.Enemies[i].Alive && !encounter.Enemies[i].IsBoss)
                {
                    var art=EnemyArt(enemyRoots[i]);if(!art)continue;
                    var kind=encounter.Enemies[i].Species;
                    float bob=kind==EnemySpecies.SnowMote ? .08f : kind==EnemySpecies.ThornHopper ? .035f : .012f;
                    float sway=kind==EnemySpecies.RoofRunner ? 2 : kind==EnemySpecies.RootStump ? .4f : 1;
                    art.localPosition=Vector3.up*(bob*Mathf.Sin(t*2+i));art.localRotation=Quaternion.Euler(0,0,sway*Mathf.Sin(t*1.7f+i));
                    art.localScale=new Vector3(1,1+.016f*Mathf.Sin(t*2.1f+i),1);
                }
            for(int i=0;i<motes.Count;i++) if(motes[i]) motes[i].localPosition+=Vector3.up*(Mathf.Sin(t+i)*.04f*Time.unscaledDeltaTime);
            if(encounter!=null) for(int i=0;i<enemyRoots.Count;i++)
                if(!encounter.Enemies[i].Alive && !presentedDefeats.Contains(encounter.Enemies[i]))
                {
                    var art=EnemyArt(enemyRoots[i]);
                    if(art) {art.localScale=Vector3.one;art.localRotation=Quaternion.Euler(0,0,-9);}
                }
            if(Application.isPlaying && feedback!=null)
            {
                for(int i=0;i<heroes.Count;i++)
                {
                    bool playing=encounter!=null && !encounter.Finished && encounter.Phase!=BattlePhase.RoundCleared;
                    if(i!=attacker)PosePainterLimbs(i,brushes[i].localPosition,0,0);
                    feedback.SetReady(i,heroes[i],playing && encounter.Painters[i].SkillReady);
                    feedback.SetSpent(i,heroes[i],playing && encounter.Painters[i].Alive && encounter.Phase!=BattlePhase.Enemy && encounter.HasActed(i) && (attacker!=i || feedback.IsSpent(i)));
                    ShadePainter(i,playing && encounter.Painters[i].Alive && encounter.Phase!=BattlePhase.Enemy && encounter.HasActed(i) && !encounter.Painters[i].SkillReady && attacker!=i,Time.unscaledDeltaTime);
                }
                feedback.Tick(Time.unscaledDeltaTime);
            }
        }
        // A two-row diamond in card order: back pair 0,1 and front pair 2,3, the front pair standing in the gaps, so the party
        // reads as one group instead of a left-to-right queue. The 2x2 cards (0,1 / 2,3) match it.
        // Position is presentation only; no rule depends on it.
        static readonly Vector3[] DiamondSlots={new Vector3(-5.60f,0,1.05f),new Vector3(-3.20f,0,1.05f),new Vector3(-4.05f,0,-1.65f),new Vector3(-1.65f,0,-1.65f)};
        static Vector3 FormationHome(int index,int count)
            => count<=DiamondSlots.Length && index>=0 && index<DiamondSlots.Length ? DiamondSlots[index] : new Vector3(-5.7f+index*1.28f,0,index%2==0 ? .65f : -1.45f);
        Transform cueCore, approachRing;
        readonly List<TrailRenderer> brushTrails=new List<TrailRenderer>();
        const float ApproachLead=.45f;
        // A ring that closes onto the contact point and lands exactly at the beat; the diamond core still marks the window.
        Transform ApproachRing(Transform parent)
        {
            var root=Root("Approach ring",parent,new Vector3(0,0,.01f));
            const int segments=40;const float outer=.17f,inner=.14f;
            var vertices=new Vector3[(segments+1)*2];var indices=new int[segments*6];
            for(int i=0;i<=segments;i++)
            {
                float a=i/(float)segments*Mathf.PI*2;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                vertices[i*2]=d*outer;vertices[i*2+1]=d*inner;
                if(i<segments){int v=i*2,k=i*6;indices[k]=v;indices[k+1]=v+2;indices[k+2]=v+1;indices[k+3]=v+1;indices[k+4]=v+2;indices[k+5]=v+3;}
            }
            var mesh=new Mesh{name="Approach ring",hideFlags=HideFlags.DontSave,vertices=vertices,triangles=indices};mesh.RecalculateBounds();owned.Add(mesh);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=root.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=Mat(Palette.Gold);
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            return root;
        }
        void PoseCue(Vector3 position,bool awaiting,double elapsed,double target)
        {
            if(!impactCue) return;
            impactCue.position=position;
            bool ring=awaiting && elapsed>=target-ApproachLead;
            impactCue.gameObject.SetActive(ring);
            if(!ring) return;
            if(cueCore) cueCore.gameObject.SetActive(elapsed>=target-CombatModel.GoodWindow);
            if(approachRing)
            {
                float remaining=Mathf.Clamp01((float)((target-elapsed)/ApproachLead));
                approachRing.localScale=Vector3.one*(1+2.6f*remaining);
            }
        }
        void CreateBrushTrail(Transform brush,Color color)
        {
            var tip=Root("Brush trail",brush,new Vector3(.42f,1.0f,-.03f));
            var trail=tip.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial=Mat(Color.Lerp(color,Palette.Paper,.12f));
            trail.time=.13f;trail.minVertexDistance=.03f;trail.widthMultiplier=.16f;
            trail.widthCurve=AnimationCurve.Linear(0,1,1,0);trail.numCapVertices=4;
            trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;trail.receiveShadows=false;
            trail.emitting=false;
            brushTrails.Add(trail);
        }
        void SetBrushTrail(int painterIndex,bool on,int comboLevel)
        {
            if(painterIndex<0 || painterIndex>=brushTrails.Count || !brushTrails[painterIndex]) return;
            var trail=brushTrails[painterIndex];
            if(on) trail.widthMultiplier=.16f*(1+.22f*Mathf.Min(comboLevel,4));
            trail.emitting=on;
        }
        bool skillSwing;
        int pressPunchPainter=-1;
        float pressPunchAge=1,pressPunchPower;
        const float PressPunchSeconds=.14f;
        // Instant answer to the attack press: a flick of paint from the brush tip and a short brush pop.
        // It only decorates; timing, grade and the contact moment are unchanged.
        public void ConfirmSwingInput(int painterIndex,TimingGrade grade)
        {
            if(painterIndex<0 || painterIndex>=brushes.Count || !brushes[painterIndex]) return;
            pressPunchPainter=painterIndex;pressPunchAge=0;
            pressPunchPower=grade==TimingGrade.Perfect ? 1 : grade==TimingGrade.Good ? .65f : .3f;
            if(grade==TimingGrade.Miss || feedback==null || encounter==null || painterIndex>=encounter.Painters.Count) return;
            var tip=brushes[painterIndex].TransformPoint(new Vector3(.42f,1.0f,-.03f));
            feedback.Emit(ImpactShape.Spread,tip,Palette.PigmentColor(encounter.Painters[painterIndex].Color),grade==TimingGrade.Perfect ? .55f : .35f);
        }
        void TickPressPunch(float delta)
        {
            if(pressPunchPainter<0) return;
            pressPunchAge+=delta;
            var brush=pressPunchPainter<brushes.Count ? brushes[pressPunchPainter] : null;
            if(!brush) {pressPunchPainter=-1;return;}
            float t=Mathf.Clamp01(pressPunchAge/PressPunchSeconds);
            brush.localScale=Vector3.one*(1+.22f*pressPunchPower*Mathf.Sin(t*Mathf.PI));
            if(t>=1) {brush.localScale=Vector3.one;pressPunchPainter=-1;}
        }
        public void BeginPlayerSwing(Pigment leadColor, EnemyIntent intent,int painterIndex=-1,bool skill=false)
        {
            skillSwing=skill;
            attacker = painterIndex>=0 ? painterIndex : encounter?.DefenderIndex ?? 0;
            if(attacker>=0 && attacker<brushes.Count)brushes[attacker].localPosition=HeldBrush;
            if (cueSpark) cueSpark.sharedMaterial = Mat(Palette.Gold);
            if (enemy && intent.Guard) enemy.localScale = Vector3.one;
            PosePlayerSwing(0, false);
        }

        static Quaternion ComboWindup(PainterAttackMotion motion,int part)
        {
            switch(motion)
            {
                case PainterAttackMotion.Cross:return Quaternion.Euler(0,part==0 ? -28 : -40,part==0 ? 52 : -85);
                case PainterAttackMotion.Rapid:return part==0 ? Quaternion.Euler(6,-18,18) : part==1 ? Quaternion.Euler(-10,-18,-16) : Quaternion.Euler(0,8,55);
                case PainterAttackMotion.Sweep:return Quaternion.Euler(0,part==0 ? -52 : 30,part==0 ? 26 : 5);
                case PainterAttackMotion.Thrust:return part==0 ? Quaternion.Euler(-5,10,35) : part==1 ? Quaternion.Euler(-18,-12,-22) : Quaternion.Euler(0,8,48);
                default:return Quaternion.Euler(0,-8,86);
            }
        }
        static Quaternion ComboContact(PainterAttackMotion motion,int part)
        {
            switch(motion)
            {
                case PainterAttackMotion.Cross:return Quaternion.Euler(0,part==0 ? -32 : 32,part==0 ? -72 : 48);
                case PainterAttackMotion.Rapid:return part==0 ? Quaternion.Euler(-18,-12,-25) : part==1 ? Quaternion.Euler(10,18,22) : Quaternion.Euler(-8,0,-108);
                case PainterAttackMotion.Sweep:return Quaternion.Euler(0,part==0 ? 52 : -22,part==0 ? -38 : -105);
                case PainterAttackMotion.Thrust:return part==0 ? Quaternion.Euler(-28,-8,-12) : part==1 ? Quaternion.Euler(8,20,38) : Quaternion.Euler(-35,0,-62);
                default:return Quaternion.Euler(0,-8,-92);
            }
        }
        static Vector3 ComboReach(PainterAttackMotion motion,int part)
        {
            float reach=motion==PainterAttackMotion.Thrust || motion==PainterAttackMotion.Rapid ? .18f*part : .1f*part;
            float side=motion==PainterAttackMotion.Cross ? .24f : motion==PainterAttackMotion.Sweep ? .18f : .06f;
            return new Vector3(-1.55f+reach,0,-.60f+(part%2==0 ? -side : side));
        }
        Vector3 AttackContactPoint(PainterAttackMotion motion,int part)
        {
            float height=motion==PainterAttackMotion.Heavy ? -.15f : motion==PainterAttackMotion.Cross ? (part==0 ? -.08f : .22f) : motion==PainterAttackMotion.Rapid ? (part==0 ? .10f : part==1 ? -.10f : -.18f) : motion==PainterAttackMotion.Thrust ? (part==1 ? .22f : .05f) : part==0 ? .05f : -.12f;
            return enemy.TransformPoint(PaintCenter+Vector3.up*height);
        }
        Quaternion ContactBrushRotation(int index,PainterAttackMotion motion,int part)
        {
            if(!enemy || index<0 || index>=painterRigs.Count)return ComboContact(motion,part);
            var local=painterRigs[index].Body.InverseTransformPoint(AttackContactPoint(motion,part))-brushes[index].localPosition;
            var blade=new Vector3(.45f,1.1f,0).normalized;
            float twist=motion==PainterAttackMotion.Cross ? (part==0 ? -18 : 18) : motion==PainterAttackMotion.Rapid ? (part==0 ? -12 : part==1 ? 12 : -22) : motion==PainterAttackMotion.Thrust ? (part==0 ? 0 : part==1 ? 24 : -12) : motion==PainterAttackMotion.Sweep ? (part==0 ? -25 : 20) : 0;
            return Quaternion.FromToRotation(blade,local.normalized)*Quaternion.AngleAxis(twist,blade);
        }
        static float StrikeFollowThrough(PainterAttackMotion motion,int part,bool finishing)
            => motion==PainterAttackMotion.Cross && part>0 ? 38 : motion==PainterAttackMotion.Rapid && part==1 ? 26 : motion==PainterAttackMotion.Thrust ? -8 : finishing ? -32 : -12;
        public void PosePlayerSwing(double elapsed, bool awaitingInput)
        {
            if (!enemy || attacker < 0 || !heroes[attacker] || !brushes[attacker]) return;
            var hero = heroes[attacker];
            var brush = brushes[attacker];
            float approach = Mathf.SmoothStep(0, 1, Mathf.Clamp01((float)(elapsed / .56)));
            float windup = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, .68f, (float)elapsed));
            double target=encounter!=null && encounter.Phase==BattlePhase.Timing ? encounter.Painters[attacker].Definition.AttackContactSeconds : CombatModel.TargetSeconds;
            float swing = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, (float)target, (float)elapsed));
            if(awaitingInput)swing=Mathf.Min(swing,.90f);
            var motion=encounter!=null && attacker>=0 ? encounter.Painters[attacker].Definition.AttackMotion : PainterAttackMotion.Heavy;
            hero.localPosition = Vector3.Lerp(homes[attacker], enemyHome + new Vector3(-1.55f, 0, -.60f), approach);
            hero.localPosition += Vector3.forward*(Mathf.Sin(approach*Mathf.PI)*.50f);
            hero.localPosition += Vector3.up * (Mathf.Sin(approach * Mathf.PI) * .16f);
            if(motion==PainterAttackMotion.Heavy)hero.localPosition+=Vector3.up*(.15f*windup*(1-swing));
            if(motion==PainterAttackMotion.Cross || motion==PainterAttackMotion.Sweep)hero.localPosition+=Vector3.forward*(Mathf.Sin(swing*Mathf.PI)*.18f);
            var coil=Quaternion.Slerp(Quaternion.identity,ComboWindup(motion,0),windup);
            PoseAttackBody(attacker,motion,0,windup,swing);
            brush.localRotation=Quaternion.Slerp(coil,ContactBrushRotation(attacker,motion,0),swing);
            SetBrushTrail(attacker,swing>.12f,0);
            PoseCue(brush.TransformPoint(new Vector3(.45f, 1.10f, -.28f)),awaitingInput,elapsed,target);
        }

        public IEnumerator FinishPlayerSwing(TurnResult result,Action onContact=null,Func<int,int,bool> onStrikePart=null,Func<TurnResult> currentStrike=null,AttackBeatTiming beat=null)
        {
            if (!world || !enemy) yield break;
            if (impactCue) impactCue.gameObject.SetActive(false);
            var brush = attacker >= 0 ? brushes[attacker] : null;
            var brushTip = brush ? brush.TransformPoint(new Vector3(.45f, 1.1f, 0)) : world.TransformPoint(enemyHome + Vector3.left * 2);
            ClearStroke();
            int hits=onStrikePart!=null && result.Source!=AttackSource.Counter && result.ActorIndex>=0 ? encounter.Painters[result.ActorIndex].Definition.AttackHits : 1;
            var motion=result.ActorIndex>=0 ? encounter.Painters[result.ActorIndex].Definition.AttackMotion : PainterAttackMotion.Heavy;
            bool InvokeSingleContact(){onContact?.Invoke();return encounter==null || encounter.Enemies[result.TargetIndex].Alive;}
            // Consecutive Perfect hits in one swing raise the impact step by step (presentation only).
            int comboLevel=0;double lastContact=ActiveClock;
            for(int part=0;part<hits;part++)
            {
                if(part>0)
                {
                    var grip=brush ? brush.localRotation : Quaternion.identity;
                    var start=attacker>=0 ? heroes[attacker].localPosition : Vector3.zero;
                    var reach=enemyHome+ComboReach(motion,part);
                    var body=painterRigs[attacker].Body;var bodyRotation=body.localRotation;var bodyPosition=body.localPosition;var hand=brush.localPosition;
                    void Pose(float t,bool waiting)
                    {
                        float prepare=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.28f));
                        float strike=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,1,t));if(waiting)strike=Mathf.Min(strike,.90f);
                        var coil=Quaternion.Slerp(grip,ComboWindup(motion,part),prepare);
                        if(attacker>=0)
                        {
                            heroes[attacker].localPosition=Vector3.Lerp(start,reach,Mathf.SmoothStep(0,1,t))+Vector3.up*(part==hits-1 ? .055f*Mathf.Sin(t*Mathf.PI) : 0);
                            PoseAttackBody(attacker,motion,part,1,strike);
                            var desiredRotation=body.localRotation;var desiredPosition=body.localPosition;var desiredHand=brush.localPosition;
                            body.localRotation=Quaternion.Slerp(bodyRotation,desiredRotation,Mathf.SmoothStep(0,1,t));body.localPosition=Vector3.Lerp(bodyPosition,desiredPosition,Mathf.SmoothStep(0,1,t));
                            brush.localPosition=Vector3.Lerp(hand,desiredHand,Mathf.SmoothStep(0,1,t));
                            brush.localRotation=Quaternion.Slerp(coil,ContactBrushRotation(attacker,motion,part),strike);PosePainterLimbs(attacker,brush.localPosition,motion==PainterAttackMotion.Heavy ? 1 : 0,1);
                        }
                        if(beat!=null)PoseCue(brush.TransformPoint(new Vector3(.45f,1.1f,-.28f)),beat.Awaiting,beat.Elapsed,beat.Target);
                        SetBrushTrail(attacker,strike>.1f,comboLevel);
                    }
                    if(beat!=null)
                    {
                        while(paused)yield return null;
                        // The beat counts from the previous contact, so hit-stop and follow-through sit inside one steady interval.
                        beat.Begin(part,encounter.Painters[result.ActorIndex].Definition.FollowupContactSeconds(part),Time.unscaledTimeAsDouble-(ActiveClock-lastContact));
                        double openedAt=beat.Elapsed;
                        float PoseTime()=>Mathf.Clamp01((float)((beat.Elapsed-openedAt)/Math.Max(.05,beat.Target-openedAt)));
                        while(!beat.Ready){if(paused){yield return null;continue;}Pose(PoseTime(),beat.Awaiting);yield return null;}
                        Pose(1,false);beat.Finish();
                    }
                    else
                    {
                        float duration=motion==PainterAttackMotion.Rapid && part==1 ? .085f : part==hits-1 ? .15f : .12f;
                        yield return Animate(duration,t=>Pose(t,false));
                    }
                }
                bool alive=onStrikePart!=null ? onStrikePart(part,hits) : InvokeSingleContact();
                var hit=currentStrike!=null ? currentStrike() : result;
                lastContact=ActiveClock;
                comboLevel=hit.Grade==TimingGrade.Perfect ? comboLevel+1 : 0;
                if(impactCue)impactCue.gameObject.SetActive(false);
                float floorPower=hit.Source==AttackSource.Counter ? .16f : hit.Source==AttackSource.Skill ? .70f : hit.Strength==PaintStrength.Weak ? .28f : .42f;
                if(hit.IncomingPercent>0)StampFloorPaint(enemyHome,Palette.PigmentColor(hit.Actor),floorPower*(hit.Critical ? 1.18f : 1)*(part==hits-1 || !alive ? 1 : .55f));
                bool skill=hit.Source==AttackSource.Skill;
                bool counter=hit.Source==AttackSource.Counter;
                var shape=skill ? ImpactShape.Skill : counter ? ImpactShape.Counter : ImpactShape.Strike;
                float impact=(skill ? 1.22f : .85f)*(hit.Critical ? 1.32f : 1)*(hits==1 ? 1.15f : part==hits-1 || !alive ? 1 : .68f);
                if(counter && hit.Grade==TimingGrade.Perfect)impact*=1.35f;
                lastHitColors[result.TargetIndex]=Palette.PigmentColor(hit.Actor);
                if(encounter!=null && !encounter.Enemies[result.TargetIndex].Alive) impact*=1.16f;
                if(hits>1 && comboLevel>=2)
                {
                    impact*=1+.16f*Mathf.Min(comboLevel-1,3);
                    feedback?.Emit(ImpactShape.Spread,AttackContactPoint(motion,part)+Vector3.back*.62f,Palette.PigmentColor(hit.Actor),.35f+.15f*Mathf.Min(comboLevel,4));
                }
                if(hit.Critical && (part==hits-1 || !alive))feedback?.EmitCritical(shape,AttackContactPoint(motion,part)+Vector3.back*.55f,Palette.PigmentColor(hit.Actor),impact);
                else feedback?.Emit(shape,AttackContactPoint(motion,part)+Vector3.back*.55f,Palette.PigmentColor(hit.Actor),impact);
                feedback?.KickAs(EnemyArt(enemy),impact,1,hit.Critical ? ImpactMotion.Critical : counter ? ImpactMotion.Counter : ImpactMotion.Hit);
                if((hit.Stopped || hit.BrokeGuard) && (part==hits-1 || !alive))feedback?.Emit(ImpactShape.Snare,enemy.TransformPoint(PaintCenter)+Vector3.back*.6f,Palette.PigmentColor(hit.Actor),.65f);
                BeginEffectDefeat(enemy);
                // A short local contact hold gives a successful brush strike weight without freezing the game.
                bool finishing=part==hits-1 || !alive;
                float hold=hit.Critical ? finishing ? (motion==PainterAttackMotion.Heavy ? .085f : motion==PainterAttackMotion.Thrust ? .045f : .065f) : .018f : counter ? (hit.Grade==TimingGrade.Perfect ? .065f : .04f) : hit.Grade==TimingGrade.Good ? .025f : 0;
                if(hold>0)yield return Animate(hold,t=>{});
                var contactRotation=brush ? brush.localRotation : Quaternion.identity;
                yield return Animate(part<hits-1 && alive ? .055f : hit.Critical ? .19f : .16f, t =>
                {
                    if (brush) brush.localRotation = contactRotation*Quaternion.Euler(0,0,StrikeFollowThrough(motion,part,finishing)*Mathf.SmoothStep(0,1,t));
                    if(!IsDefeatedBody(enemy))
                    {
                        enemy.localPosition = enemyHome + SpatialHitDirection(attacker,enemyHome) * ((skill ? .38f : .26f)*(hit.Critical ? 1.45f : 1) * Mathf.Sin(t * Mathf.PI));
                        bool lift=motion==PainterAttackMotion.Cross && part>0 || motion==PainterAttackMotion.Rapid && finishing;
                        float vertical=counter ? .12f : lift ? .16f : motion==PainterAttackMotion.Heavy ? -.03f : .02f;
                        enemy.localPosition+=Vector3.up*(vertical*Mathf.Sin(t*Mathf.PI));
                    }
                });
                if(!alive)break;
            }
            ClearStroke();
            SetBrushTrail(attacker,false,0);
            if (attacker >= 0 && heroes[attacker] && brush)
            {
                var hero = heroes[attacker];
                var start = hero.localPosition;
                var startRotation = brush.localRotation;
                var startGrip=brush.localPosition;
                var body=painterRigs[attacker].Body;var bodyRotation=body.localRotation;var bodyPosition=body.localPosition;
                bool rest=encounter!=null && !encounter.Finished && encounter.Phase!=BattlePhase.Enemy && encounter.HasActed(attacker);
                yield return Animate(.29f, t =>
                {
                    hero.localPosition = Vector3.Lerp(start, homes[attacker], Mathf.SmoothStep(0, 1, t));
                    brush.localRotation = Quaternion.Slerp(startRotation,rest ? RestingBrushRotation : Quaternion.identity,t);
                    brush.localPosition=Vector3.Lerp(startGrip,rest ? RestingBrush : HeldBrush,t);
                    body.localRotation=Quaternion.Slerp(bodyRotation,Quaternion.identity,t);body.localPosition=Vector3.Lerp(bodyPosition,Vector3.zero,t);
                    PosePainterLimbs(attacker,brush.localPosition,motion==PainterAttackMotion.Heavy ? 1-t : 0,1-t);
                });
            }
            if(!IsDefeatedBody(enemy))
            {enemy.localPosition = enemyHome;enemy.localScale = Vector3.one;}
            attacker = -1;
        }

        public void ShowSkillContactPaint(TurnResult result,Action<int> onSplashImpact)
        {
            if(result.Splashes.Count>0 && enemy)ShowSplashCoats(result,enemy.TransformPoint(PaintCenter),Palette.PigmentColor(result.Actor),onSplashImpact);
        }
        void ShowSplashCoats(TurnResult result,Vector3 landing,Color paint,Action<int> onSplashImpact)
        {
            float amount=result.Reaction!=null ? (float)result.Reaction.Fullness : Mathf.Clamp01((float)result.IncomingPercent/100);
            var tint=result.Reaction!=null ? new ReactionFeedbackProfile(result.Reaction).Tint(paint) : paint;
            float coatPower=(.38f+.22f*amount)*(result.Critical ? 1.1f : 1);
            feedback?.Emit(ImpactShape.Spread,landing+Vector3.back*.55f,tint,.45f+.3f*amount);
            ClearStroke();foreach(var drop in droplets)drop.gameObject.SetActive(false);
            var coated=new HashSet<int>();
            for(int index=0;index<result.Splashes.Count;index++)
            {
                var splash=result.Splashes[index];
                if(splash.TargetIndex<0 || splash.TargetIndex>=enemyRoots.Count || !coated.Add(splash.TargetIndex))continue;
                var target=enemyRoots[splash.TargetIndex];
                if(splash.Reaction==null)onSplashImpact?.Invoke(index);
                feedback?.Kick(EnemyArt(target),.55f+.3f*amount,1);
                lastHitColors[splash.TargetIndex]=tint;
                feedback?.Emit(ImpactShape.Coat,target.TransformPoint(PaintCenter)+Vector3.back*.55f,tint,coatPower);
                if(encounter!=null && !encounter.Enemies[splash.TargetIndex].Alive)BeginEffectDefeat(target);
            }
        }
        IEnumerator PlaySplashReactions(TurnResult result,Action<int> onSplashImpact,Func<int,bool> shouldPreviewStack)
        {
            for(int index=0;index<result.Splashes.Count;index++)
            {
                var splash=result.Splashes[index];
                if(splash.Reaction==null || splash.TargetIndex<0 || splash.TargetIndex>=enemyRoots.Count)continue;
                var secondary=enemyRoots[splash.TargetIndex];
                if(shouldPreviewStack?.Invoke(splash.TargetIndex) ?? true)yield return ShowFullStackBeforeBurst(splash.TargetIndex,splash.Reaction);
                var burst=new TurnResult(splash.Reaction.Recipe,result.Grade,splash.Damage,0,0,false,false,result.Actor,splash.TargetIndex,
                    splash.Reaction.TotalPercent,source:result.Source,reaction:splash.Reaction);
                yield return PlayReactionAccent(burst,secondary.TransformPoint(PaintCenter),null,()=>onSplashImpact?.Invoke(index),secondary);
            }
        }
        public IEnumerator PlayPlayerEffect(TurnResult result, bool applyPaint = true, double paintPercent = 0,
            Action onTargetImpact=null,Action<int> onSplashImpact=null,Action<int> onAllyImpact=null,Func<int,bool> shouldPreviewStack=null,bool primaryDelivered=false)
        {
            if (!world || !enemy) yield break;
            if (impactCue) impactCue.gameObject.SetActive(false);
            float density=Mathf.Clamp01((float)(paintPercent/100));
            var settledColor=Color.Lerp(Palette.Paper,Palette.PigmentColor(result.Actor),.2f+.8f*density);
            var color = result.Reaction!=null ? Palette.ReactionColor(result.Reaction) : result.Recipe != null ? Palette.MixColor(result.Recipe) : settledColor;
            var freshColor = Palette.PigmentColor(result.Actor);
            if(result.Strength==PaintStrength.Weak) freshColor=Color.Lerp(freshColor,Palette.Paper,.28f);
            var paintMaterial = PaintMat(color);
            if(result.Source==AttackSource.Skill && primaryDelivered)
            {
                if(result.Splashes.Count>0)yield return PlaySplashReactions(result,onSplashImpact,shouldPreviewStack);
                yield return PlaySupportTrails(result,enemy.TransformPoint(PaintCenter),onAllyImpact);
                yield break;
            }
            if(result.Reaction==null && result.Source!=AttackSource.Skill)
            {
                onTargetImpact?.Invoke();
                yield break;
            }
            var landing = enemy.TransformPoint(PaintCenter);
            if(result.Reaction!=null)
            {
                if(shouldPreviewStack?.Invoke(result.TargetIndex) ?? true)
                    yield return ShowFullStackBeforeBurst(result.TargetIndex,result.Reaction);
            }
            else
            {
                float fullness=(float)Math.Min(1,result.IncomingPercent/100);
                Color startingColor=color;
                if(result.Recipe!=null && !wetPaintMaterial)
                {
                    wetPaintMaterial=new Material(PaintMat(color)) { name="Wet paint blend", hideFlags=HideFlags.DontSave };
                    owned.Add(wetPaintMaterial);
                }
                if(wetPaintMaterial && result.Recipe!=null) wetPaintMaterial.SetColor(BaseColorId,startingColor);
                if(applyPaint) foreach (var spot in paintSpots) { ColorEffect(spot, result.Recipe!=null ? wetPaintMaterial : paintMaterial); spot.localScale=Vector3.one*.25f; }
                foreach (var drop in droplets) ColorEffect(drop, paintMaterial);
                yield return Animate(result.Recipe != null ? .43f : .32f, t =>
                {
                    if(result.Recipe!=null) wetPaintMaterial.SetColor(BaseColorId,Color.Lerp(startingColor,color,Mathf.Clamp01(t*3)));
                    // A wet dab spreads across the silhouette, then settles into the new pigment.
                    if(applyPaint) foreach(var spot in paintSpots)
                    {
                        float spread=Mathf.SmoothStep(.25f,result.Recipe != null ? 1.1f+fullness : .55f+.95f*density,Mathf.Clamp01(t*2));
                        spot.localScale=new Vector3(spread*(1+.2f*Mathf.Sin(t*Mathf.PI)),spread,1);
                        spot.localRotation=Quaternion.Euler(0,0,-18+36*t);
                    }
                    for (int i = 0; i < droplets.Count; i++)
                    {
                        var drop = droplets[i];
                        float angle = i * 2.4f;
                        var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                        drop.position = landing + direction * (t * (.95f + i * .04f) * (result.Recipe != null ? .45f+1.55f*fullness : .45f+.9f*density)) + new Vector3(0, -.35f * t * t, -.20f);
                        drop.localScale = Vector3.one * ((1 - t) * (1 + .35f * (int)result.Grade));
                    }
                });
                ClearStroke();
                foreach (var drop in droplets) drop.gameObject.SetActive(false);
                if(applyPaint) foreach(var spot in paintSpots)
                {
                    spot.localRotation=Quaternion.identity;
                    if(result.Recipe != null) spot.gameObject.SetActive(false);
                    else spot.GetComponent<MeshRenderer>().sharedMaterial=paintMaterial;
                }
            }
            Action contact=onTargetImpact;
            if(result.Splashes!=null && result.Splashes.Count>0)
                contact=()=>{onTargetImpact?.Invoke();ShowSplashCoats(result,landing,freshColor,onSplashImpact);};
            if(result.Reaction!=null || result.Source==AttackSource.Skill)yield return PlayReactionAccent(result,landing,null,contact);
            if(result.Recipe?.Pierces==true && result.Recipe.VisualKey!="하늘") yield return PlayReactionAccent(result,landing,"하늘");
            if(result.Splashes!=null && result.Splashes.Count>0)yield return PlaySplashReactions(result,onSplashImpact,shouldPreviewStack);
            if(result.Reaction!=null && result.Reaction.Echoes.Count>0)
            {
                for(int i=0;i<droplets.Count;i++)
                {
                    int baseCount=Mathf.RoundToInt(droplets.Count*(float)result.Reaction.BaseRatio);
                    var echo=result.Reaction.Echoes[i<baseCount ? 0 : 1];
                    ColorEffect(droplets[i],PaintMat(new ReactionFeedbackProfile(result.Reaction).Tint(Palette.PigmentColor(echo.Color))));
                }
                yield return Animate(.18f,t=>
                {
                    for(int i=0;i<droplets.Count;i++)
                    {
                        int baseCount=Mathf.RoundToInt(droplets.Count*(float)result.Reaction.BaseRatio);
                        var echo=result.Reaction.Echoes[i<baseCount ? 0 : 1];
                        float power=(float)(echo.Power/CombatModel.BlendEchoStrength);
                        float a=i*2.4f;
                        droplets[i].position=landing+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(.2f+t*(.35f+.3f*power))+new Vector3(0,0,-.25f);
                        droplets[i].localScale=Vector3.one*((.45f+.3f*power)*(1-t));
                    }
                });
                foreach(var drop in droplets) drop.gameObject.SetActive(false);
            }
            yield return PlaySupportTrails(result,landing,onAllyImpact);
            if(!IsDefeatedBody(enemy))
            {enemy.localPosition = enemyHome;enemy.localScale = Vector3.one;}
        }

        public IEnumerator PlayEnemyAction(EnemyIntent intent, TurnResult result, Func<double> elapsedTime,
            Func<bool> awaitingInput, Func<TimingGrade> onImpact)
        {
            if (!world || !enemy || heroes.Count == 0) yield break;
            playingEnemyAction = true;
            int defender=Mathf.Clamp(defenderIndex,0,heroes.Count-1);
            if(defender<brushes.Count){brushes[defender].localPosition=HeldBrush;brushes[defender].localRotation=Quaternion.identity;}
            var partyFront = homes[defender];
            bool inkShot = intent.Ranged;
            var strikePosition = partyFront + new Vector3(1.4f, 0, .40f);
            if (intent.Guard || inkShot) strikePosition = enemyHome;
            if (result.Stopped) strikePosition = Vector3.Lerp(enemyHome, strikePosition, .38f);
            var anticipationEnd = enemyHome + Vector3.right * .30f;
            bool boss=encounter!=null && encounter.IsBossRound && bossBody;
            if(boss && intent.Charge) anticipationEnd=enemyHome+Vector3.right*.75f;
            var partyContact = world.TransformPoint(partyFront + new Vector3(0, 1.05f, -.28f));
            double contact = intent.Guard || result.Stopped ? .58 : CombatModel.EnemyContactSeconds;
            float windupEnd = (float)contact * .58f;
            if (cueSpark) cueSpark.sharedMaterial = Mat(ParryColor);
            while (true)
            {
                double elapsed = elapsedTime();
                float windup = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, windupEnd, (float)elapsed));
                float strike = Mathf.InverseLerp(windupEnd, (float)contact, (float)elapsed);
                var anticipation = Vector3.Lerp(enemyHome, anticipationEnd, windup);
                enemy.localPosition = Vector3.Lerp(anticipation, strikePosition, strike * strike);
                if(encounter?.ActingEnemy.Species==EnemySpecies.ThornHopper && !intent.Guard)enemy.localPosition+=Vector3.up*(.25f*Mathf.Sin(strike*Mathf.PI));
                if(encounter?.ActingEnemy.Species==EnemySpecies.RoofRunner && !inkShot)enemy.localRotation=Quaternion.Euler(0,0,-9*strike);
                enemy.localScale = Vector3.one;
                enemy.localPosition+=Vector3.down*(.07f*windup*(1-strike));
                if(boss)
                {
                    PoseBossTell(intent,intent.Guard ? 1 : Mathf.Lerp(1,0,Mathf.SmoothStep(0,1,strike)),tellTime);
                    if(!intent.Guard && !intent.Charge && !intent.Ranged)
                    {
                        // The lifted forepaws sweep down through contact instead of sliding in a fixed pose.
                        for(int p=0;p<Mathf.Min(2,bossPaws.Count);p++)
                        {
                            bossPaws[p].localPosition=bossPawHomes[p]+Vector3.up*(.65f*(1-strike));
                            bossPaws[p].localRotation=Quaternion.Euler(0,0,Mathf.Lerp(42,-38,strike));
                        }
                    }
                }
                if (inkShot)
                {
                    var origin=boss ? new Vector3(-1.5f,1.52f,-.32f) : encounter?.ActingEnemy.Species==EnemySpecies.FrostTurret ? new Vector3(-.85f,1.33f,-.32f) : encounter?.ActingEnemy.Species==EnemySpecies.AlleySlinger ? new Vector3(-.84f,.84f,-.32f) : encounter?.ActingEnemy.Species==EnemySpecies.BellKeeper ? new Vector3(0,1.4f,-.32f) : new Vector3(-.6f,.9f,-.32f);
                    var from = enemy.TransformPoint(origin);
                    DrawArc(from, Vector3.Lerp(from, partyContact, strike), EnemyPaint, .33f * strike, .19f);
                }
                bool canStillPress = awaitingInput();
                if (impactCue)
                {
                    PoseCue(partyContact + new Vector3(.24f, .15f, -.16f),canStillPress,elapsed,contact);
                }
                if (elapsed >= contact && (!canStillPress || elapsed >= contact + CombatModel.GoodWindow)) break;
                yield return null;
            }
            if (impactCue) impactCue.gameObject.SetActive(false);
            var defense = onImpact();
            if(bossGathering) bossGathering.gameObject.SetActive(false);
            var defenderBrush = brushes.Count > defender ? brushes[defender] : null;
            if (result.Stopped)
                DrawArc(enemy.position + new Vector3(-1.4f, .3f, -.23f), enemy.position + new Vector3(-1.6f, 1.8f, -.23f), Palette.MixColor(result.Recipe), .22f, .21f);
            else if (defense != TimingGrade.Miss)
                DrawArc(partyContact + new Vector3(.35f, -.57f, -.07f), partyContact + new Vector3(.30f, .72f, -.07f), ParryColor, .34f, .30f);
            else if (!intent.Guard && !inkShot)
                DrawArc(enemy.position + new Vector3(-.7f, 1.95f, -.25f), world.TransformPoint(partyFront + new Vector3(-.28f, .6f, -.28f)), EnemyPaint, .48f, intent.Charge ? .35f : .20f);
            yield return Animate(.26f, t =>
            {
                if (defense != TimingGrade.Miss)
                {
                    if (defenderBrush) defenderBrush.localRotation = Quaternion.Euler(0, 0, inkShot ? -68*(1-t) : Mathf.Lerp(-68,24,Mathf.Sin(t*Mathf.PI*.5f)));
                    if(!inkShot)enemy.localPosition=strikePosition+SpatialHitDirection(defender,enemyHome)*((defense==TimingGrade.Perfect ? .38f : .24f)*Mathf.Sin(t*Mathf.PI*.5f));
                    return;
                }
                if (result.Incoming <= 0) return;
                if (heroes[defender]) heroes[defender].localPosition = homes[defender] + Vector3.left * (.27f * Mathf.Sin(t * Mathf.PI));
            });
            ClearStroke();
            var returnPosition=enemy.localPosition;
            yield return Animate(.29f, t =>
            {
                enemy.localPosition = Vector3.Lerp(returnPosition, enemyHome, Mathf.SmoothStep(0, 1, t));
                enemy.localScale = Vector3.Lerp(enemy.localScale, Vector3.one, t);
                enemy.localRotation=Quaternion.Euler(0,0,encounter?.ActingEnemy.Species==EnemySpecies.RoofRunner ? -9*(1-t) : 0);
                if(boss) PoseBossTell(intent,intent.Guard ? 1-t : 0,tellTime);
            });
            enemy.localPosition = enemyHome;
            enemy.localScale = Vector3.one;
            enemy.localRotation=Quaternion.identity;
            playingEnemyAction = false;
        }

        public IEnumerator PlayCounter(TurnResult result, Func<TurnResult> onImpact,
            Action<TurnResult> onContact=null,Func<TurnResult,IEnumerator> onEffects=null)
        {
            if (enemy && heroes.Count > 0)
            {
                BeginPlayerSwing(result.Actor, default,defenderIndex);
                yield return Animate(.34f, t => PosePlayerSwing(t * CombatModel.TargetSeconds, false));
            }
            var counter=onImpact();
            double percent=encounter!=null && counter.TargetIndex<encounter.Enemies.Count ? encounter.Enemies[counter.TargetIndex].PaintPercent : 0;
            yield return FinishPlayerSwing(counter,()=>onContact?.Invoke(counter));
            if(onEffects!=null) yield return onEffects(counter);
            else yield return PlayPlayerEffect(counter, true, percent);
        }

        public IEnumerator PlayEnemyRiposte(int enemyIndex,int painterIndex,Func<bool> onContact)
        {
            if(enemyIndex<0 || enemyIndex>=enemyRoots.Count || painterIndex<0 || painterIndex>=heroes.Count) yield break;
            playingEnemyAction=true;
            var source=enemyRoots[enemyIndex]; var home=source.localPosition;
            var point=heroes[painterIndex].position+new Vector3(0,1.05f,-.5f);
            yield return Animate(.18f,t=>source.localPosition=home+Vector3.right*(.18f*Mathf.Sin(t*Mathf.PI*.5f)));
            DrawArc(source.TransformPoint(PaintCenter),point,Palette.PigmentColor(Pigment.Green),.5f,.22f);
            if(onContact()) feedback?.Emit(ImpactShape.Counter,point,Palette.PigmentColor(Pigment.Green),.65f);
            yield return Animate(.22f,t=>source.localPosition=home+Vector3.left*(.3f*Mathf.Sin(t*Mathf.PI)));
            ClearStroke();source.localPosition=home;playingEnemyAction=false;
        }

        public IEnumerator PlayDefeats(CombatModel model)
        {
            for(int i=0;i<enemyRoots.Count;i++)BeginDefeat(model,i);
            while(activeDefeatAnimations>0)yield return null;
        }

        public void ClearPaint()
        {
            foreach (var spot in paintSpots) if (spot) spot.gameObject.SetActive(false);
            foreach (var drop in droplets) if (drop) drop.gameObject.SetActive(false);
        }

        void ColorEffect(Transform effect, Material material)
        {
            if(effect.name=="Paint on inkbeast")
            {
                if(!paintMeshes.TryGetValue(0,out var mesh)){mesh=CombatFeedback.CreateStampMesh(0,"Wet contact paint");paintMeshes[0]=mesh;owned.Add(mesh);}
                effect.GetComponent<MeshFilter>().sharedMesh=mesh;
            }
            effect.GetComponent<MeshRenderer>().sharedMaterial = material;
            effect.gameObject.SetActive(true);
        }

        void DrawArc(Vector3 from, Vector3 to, Color color, float rise, float width)
        {
            if (!stroke) return;
            stroke.sharedMaterial = Mat(color);
            stroke.startWidth = width;
            stroke.endWidth = width * .21f;
            stroke.positionCount = 24;
            for (int i = 0; i < stroke.positionCount; i++)
            {
                float u = i / (float)(stroke.positionCount - 1);
                stroke.SetPosition(i, Vector3.Lerp(from, to, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * rise));
            }
        }

        void ClearStroke() { if (stroke) stroke.positionCount = 0; }

        IEnumerator Animate(float duration, Action<float> pose)
        {
            float elapsed = 0;
            pose(0);
            while (elapsed < duration)
            {
                yield return null;
                if (paused) continue;
                elapsed += Time.unscaledDeltaTime;
                pose(Mathf.Clamp01(elapsed / duration));
            }
        }
    }
}
