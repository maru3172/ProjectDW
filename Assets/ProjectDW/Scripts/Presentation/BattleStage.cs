// File: Assets/ProjectDW/Scripts/Presentation/BattleStage.cs
// Target: Unity 6000.6.10f1 / Windows x64 / URP 17.6.0.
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
        static readonly Color[] Pigments = { Hex("#DD8276"), Hex("#ECC365"), Hex("#8BAECB"), Hex("#FDF9ED"), Hex("#D9935F"), Hex("#91AA79"), Hex("#AC91BB") };
        static readonly Color[] Mixes = { Hex("#E9A061"), Hex("#A7B875"), Hex("#B499C8"),
            Hex("#E6A5B2"), Hex("#F4D997"), Hex("#ABD3D9"),
            Hex("#D97863"), Hex("#DDB65D"), Hex("#A68976"), Hex("#E3BA9C"), Hex("#D69486"),
            Hex("#B4C577"), Hex("#71AAA1"), Hex("#BAD1B4"), Hex("#BC789E"), Hex("#AD9867"),
            Hex("#777FAD"), Hex("#C8B2D1"), Hex("#A5AC6B"), Hex("#A07468"), Hex("#687963") };
        public static Color PigmentColor(Pigment color) => Pigments[Mathf.Clamp((int)color, 0, Pigments.Length-1)];
        public static Color MixColor(MixRecipe recipe)
        { if(recipe!=null && recipe.First==recipe.Second) return PigmentColor(recipe.First); for (int i=0;i<CombatModel.Recipes.Count;i++) if (CombatModel.Recipes[i] == recipe) return i<Mixes.Length ? Mixes[i] : Color.Lerp(PigmentColor(recipe.First),PigmentColor(recipe.Second),.5f); return Gold; }
        public static Color ReactionColor(MixReaction reaction)
        {
            if(reaction.IsPure) return PigmentColor(reaction.BaseColor);
            var dominant=reaction.BaseRatio>.5 ? reaction.BaseColor : reaction.FinishColor;
            return Color.Lerp(MixColor(reaction.Recipe),PigmentColor(dominant),(float)Math.Abs(reaction.BaseRatio-.5)*2);
        }
        public static Color Alpha(Color c, float a) { c.a = a; return c; }
    }

    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class BattleStage : MonoBehaviour
    {
        [SerializeField] Camera stageCamera;
        [SerializeField] Material paperMaterial;
        [SerializeField] MapId map;
        public MapId Map => map;
        readonly List<Transform> enemyRoots = new List<Transform>();
        readonly List<Transform> enemyHealthArcs = new List<Transform>();
        readonly List<Mesh> enemyHealthMeshes = new List<Mesh>();
        readonly List<Transform> enemySelectionRings = new List<Transform>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly Dictionary<Color,Material> materials = new Dictionary<Color,Material>();
        readonly List<Transform> heroes = new List<Transform>();
        readonly List<Vector3> homes = new List<Vector3>();
        readonly List<Transform> brushes = new List<Transform>();
        sealed class AllyEffects
        {
            public Transform Healing, Ward;
            public readonly List<Transform> Petals = new List<Transform>();
            public readonly List<Transform> Crosses = new List<Transform>();
            public float HealingAge=1, WardAge=1;
            public float HealingPower=1, WardPower=1;
            public Mesh WardMesh;
        }
        readonly List<AllyEffects> allyEffects = new List<AllyEffects>();
        readonly List<Transform> motes = new List<Transform>();
        readonly List<Transform> paintSpots = new List<Transform>();
        readonly List<Transform> droplets = new List<Transform>();
        sealed class PaintVisual
        {
            public readonly List<Transform> Spots=new List<Transform>();
            public readonly List<Transform> Beads=new List<Transform>();
            public Transform Ring, Burning, Binding, Fracture;
            public Mesh RingMesh;
            public Material Material;
            public float Density;
            public Pigment Color;
        }
        readonly List<PaintVisual> paintVisuals=new List<PaintVisual>();
        readonly Dictionary<string,Transform> reactionAccents=new Dictionary<string,Transform>();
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
        public Vector3 PainterLabelPosition(int index) => index >= 0 && index < heroes.Count ? heroes[index].position + new Vector3(0,-.04f,-.70f) : Vector3.zero;
        public Vector3 PainterClickPosition(int index) => index >= 0 && index < heroes.Count ? heroes[index].position + Vector3.up * .9f : Vector3.zero;
        public Vector3 PainterEffectPosition(int index) => index >= 0 && index < heroes.Count ? heroes[index].position + Vector3.up*2.35f : Vector3.zero;
        public void SetDefender(int index) { defenderIndex = index; }
        public Vector3 EnemyLabelPosition(int index) => index >= 0 && index < enemyRoots.Count ? enemyRoots[index].position + Vector3.up * 2.55f : Vector3.zero;
        public Vector3 EnemyFootPosition(int index) => index >= 0 && index < enemyRoots.Count ? enemyRoots[index].position + new Vector3(0,-.04f,-.85f) : Vector3.zero;
        public Vector3 EnemyImpactPosition(int index) => index >= 0 && index < enemyRoots.Count ? enemyRoots[index].position + Vector3.up*(encounter!=null && encounter.IsBossRound ? 1.65f : 2.9f) : Vector3.zero;
        public Vector3 EnemyStackPosition(int index) => index >= 0 && index < enemyRoots.Count ? enemyRoots[index].position + Vector3.up*(encounter!=null && encounter.IsBossRound ? 3.1f : 1.95f) : Vector3.zero;
        static readonly Color EnemyPaint = Palette.Hex("#35263F");
        static readonly Color ParryColor = Palette.Hex("#B9E3EE");
        static readonly Vector3 PaintCenter = new Vector3(.34f, 1.03f, -.18f);
        public Camera StageCamera => stageCamera;
        public int HeroCount => heroes.Count;
        public int EnemyCount => enemyRoots.Count;
        public void SetPaused(bool value) { paused=value; }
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
            if (world) Release(world.gameObject);
            foreach (var obj in owned) if (obj) Release(obj);
            owned.Clear(); materials.Clear(); heroes.Clear(); homes.Clear(); brushes.Clear(); motes.Clear();
            allyEffects.Clear(); paintVisuals.Clear(); reactionAccents.Clear();
            wetPaintMaterial=null;
            paintSpots.Clear(); droplets.Clear(); enemyRoots.Clear(); world = null; attacker = -1; playingEnemyAction = false;
            painterHealthRings.Clear(); painterHealthArcs.Clear(); painterSelections.Clear(); painterHealthMeshes.Clear();
            enemyHealthArcs.Clear(); enemyHealthMeshes.Clear(); enemySelectionRings.Clear();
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
            var cue = Ellipse("Cue outline", impactCue, Vector3.zero, new Vector2(.23f, .23f), Palette.Ink);
            cue.localRotation = Quaternion.Euler(0, 0, 45);
            cueSpark = Ellipse("Cue spark", impactCue, new Vector3(0, 0, -.02f), new Vector2(.18f, .18f), Palette.Gold, 4).GetComponent<MeshRenderer>();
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
                droplets.Add(Ellipse("Paint droplet", world, Vector3.zero, new Vector2(.10f, .064f), Palette.Gold, 8));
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

        public void SetEncounter(CombatModel model)
        {
            if(!world || enemyRoots.Count == 0) return;
            encounter=model; tellTime=0;
            bossBody=bossDecorations=bossHead=bossGathering=null;
            bossPaws.Clear(); bossPawHomes.Clear(); gatheringDrops.Clear();
            for(int i=1;i<enemyRoots.Count;i++) if(enemyRoots[i]) { enemyRoots[i].gameObject.SetActive(false); Release(enemyRoots[i].gameObject); }
            var first=enemyRoots[0]; enemyRoots.Clear(); enemyRoots.Add(first);
            first.gameObject.SetActive(true);
            for(int i=first.childCount-1;i>=0;i--)
            {
                var child=first.GetChild(i);
                if(child.name!="Minion health ring" && child.name!="Encounter appearance") continue;
                child.name="Retired encounter decoration";
                child.gameObject.SetActive(false); Release(child.gameObject);
            }
            enemyHealthArcs.Clear(); enemyHealthMeshes.Clear(); enemySelectionRings.Clear();
            first.Find("Ink silhouette").gameObject.SetActive(model.IsBossRound);
            var art=Root("Encounter appearance",first,Vector3.zero);
            Color baseColor=Palette.Hex(map==MapId.Snowfield ? "#506980" : map==MapId.Village ? "#685063" : "#4E4963");
            if(!model.IsBossRound)
            {
                Ellipse("Ink minion body",art,new Vector3(0,.65f,0),new Vector2(.75f,.65f),baseColor,15);
                Polygon("Ink tuft",art,new Vector3(0,0,-.02f),baseColor,new Vector2(-.45f,1),new Vector2(.15f,1.05f),new Vector2(.48f,1.7f),new Vector2(.38f,.8f));
                for(int e=0;e<2;e++) Ellipse("Minion eye",art,new Vector3(-.32f+e*.5f,.85f,-.05f),new Vector2(.075f,.10f),map==MapId.Snowfield ? Palette.Moon : Palette.Gold,12);
                if(map==MapId.Snowfield) Polygon("Ice crest",art,new Vector3(0,0,-.07f),Palette.Hex("#B3DAE4"),new Vector2(-.4f,1.1f),new Vector2(0,1.8f),new Vector2(.4f,1.1f));
                if(map==MapId.Village) Polygon("Imp cap",art,new Vector3(0,0,-.06f),Palette.Wine,new Vector2(-.7f,1.15f),new Vector2(.6f,1.15f),new Vector2(.15f,1.65f));
            }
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
                root.localPosition=model.IsBossRound ? new Vector3(3.7f,0,.2f) : new Vector3(2.2f+i*1.9f,0,.7f+(i%2)*.45f);
                root.localScale=Vector3.one;
                foreach(var child in root.GetComponentsInChildren<Transform>(true)) if(child.name=="Paint on inkbeast") child.gameObject.SetActive(false);
                if(!model.IsBossRound)
                {
                    var ring=MakeHealthRing("Minion health ring",root,.82f,.64f,Palette.HealthEmpty,out _);
                    ring.localPosition=new Vector3(0,.035f,0);
                    var arc=MakeHealthRing("Minion health arc",ring,.79f,.67f,Palette.PigmentColor(Pigment.Red),out var mesh);
                    arc.localPosition=Vector3.up*.005f;
                    enemyHealthArcs.Add(arc); enemyHealthMeshes.Add(mesh);
                    var selection=MakeHealthRing("Target outline",ring,.87f,.84f,Palette.Gold,out _);
                    selection.localPosition=Vector3.up*.006f;
                    enemySelectionRings.Add(selection);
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
                if(visual.Material) { owned.Remove(visual.Material); Release(visual.Material); }
            }
            paintVisuals.Clear();
            for(int i=0;i<enemyRoots.Count;i++)
            {
                var root=enemyRoots[i]; var visual=new PaintVisual();
                visual.Material=new Material(paperMaterial) { name="Matte stacked pigment "+i,hideFlags=HideFlags.DontSave };
                visual.Material.SetFloat("_Cull",0); owned.Add(visual.Material);
                foreach(var child in root.GetComponentsInChildren<Transform>(true)) if(child.name=="Paint on inkbeast") visual.Spots.Add(child);
                visual.Ring=MakeHealthRing("Pigment concentration",root,1.05f,.98f,Palette.Gold,out visual.RingMesh);
                visual.Ring.localPosition=new Vector3(0,.055f,0);
                visual.Ring.GetComponent<MeshRenderer>().sharedMaterial=visual.Material;
                for(int bead=0;bead<6;bead++)
                {
                    var drop=Ellipse("Dense pigment bead",root,Vector3.zero,new Vector2(.075f,.12f),Palette.Gold,10);
                    drop.GetComponent<MeshRenderer>().sharedMaterial=visual.Material; drop.gameObject.SetActive(false); visual.Beads.Add(drop);
                }
                visual.Burning=Root("Residual pigment embers",root,new Vector3(0,.35f,-.4f));
                visual.Binding=Root("Suppression vines",root,new Vector3(0,.25f,-.4f));
                visual.Fracture=Root("Exposed ink fractures",root,new Vector3(0,1,-.45f));
                for(int f=0;f<6;f++)
                {
                    Polygon("Matte ember",visual.Burning,Vector3.zero,Palette.PigmentColor(Pigment.Orange),new Vector2(-.055f,-.1f),new Vector2(.08f,-.05f),new Vector2(.03f,.22f),new Vector2(-.04f,.08f));
                    var vine=Polygon("Binding stroke",visual.Binding,new Vector3((f%3-1)*.32f,0,-.01f*f),Palette.PigmentColor(Pigment.Green),new Vector2(-.04f,-.35f),new Vector2(.05f,-.35f),new Vector2(.14f,.05f),new Vector2(.03f,.5f),new Vector2(-.1f,.7f),new Vector2(-.07f,.15f));
                    vine.localRotation=Quaternion.Euler(0,0,(f%2==0 ? -1 : 1)*25);
                    var crack=Polygon("Persistent weak point",visual.Fracture,new Vector3((f%3-1)*.22f,(f/3-.5f)*.25f,-.01f*f),Palette.PigmentColor(Pigment.Purple),new Vector2(-.025f,-.3f),new Vector2(.04f,-.06f),new Vector2(-.08f,.1f),new Vector2(.04f,.38f),new Vector2(.01f,.1f),new Vector2(.1f,-.05f),new Vector2(.02f,-.3f));
                    crack.localRotation=Quaternion.Euler(0,0,-35+f*29);
                }
                visual.Burning.gameObject.SetActive(false); visual.Binding.gameObject.SetActive(false); visual.Fracture.gameObject.SetActive(false);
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
                float wanted=target.Paint.HasValue ? (float)(target.PaintPercent/100) : 0;
                float previous=visual.Density;
                visual.Density=Mathf.MoveTowards(previous,wanted,Time.unscaledDeltaTime*1.65f);
                float density=visual.Density;
                // Matte pigment gets deeper, never emissive. No bloom, screen flash, or strobing.
                var pigment=Palette.PigmentColor(visual.Color);
                Color.RGBToHSV(pigment,out float h,out float saturation,out float value);
                var rich=Color.HSVToRGB(h,Mathf.Min(.72f,saturation*1.25f),Mathf.Min(.88f,value));
                if(visual.Color==Pigment.White) rich=Palette.Hex("#D8C9B3");
                var ink=Color.Lerp(Palette.Hex("#A39AA6"),rich,.2f+.8f*density);
                visual.Material.SetColor("_BaseColor",ink);
                visual.Ring.gameObject.SetActive(density>.005f && target.Alive);
                if(Mathf.Abs(previous-density)>.0001f)
                    FillRing(visual.RingMesh,density,1.05f,.99f-.12f*density);
                visual.Burning.gameObject.SetActive(target.Alive && target.Burn>0);
                visual.Binding.gameObject.SetActive(target.Alive && target.DamageReduction>0);
                visual.Fracture.gameObject.SetActive(target.Alive && target.ExposureBonus>0);
                if(target.Burn>0) for(int ember=0;ember<visual.Burning.childCount;ember++)
                {
                    float rise=Mathf.Repeat(clock*.55f+ember*.17f,1);
                    var flame=visual.Burning.GetChild(ember);
                    flame.localPosition=new Vector3((ember%3-1)*.34f+Mathf.Sin(clock+ember)*.05f,rise*.8f,-.01f*ember);
                    float mass=Mathf.Clamp01(target.Burn/10f);
                    flame.localScale=Vector3.one*(Mathf.Sin(rise*Mathf.PI)*(.5f+.8f*mass));
                }
                visual.Binding.localScale=new Vector3(.9f, .5f+Mathf.Clamp01(target.DamageReduction/8f),1);
                visual.Fracture.localScale=Vector3.one*(.55f+.65f*Mathf.Clamp01(target.ExposureBonus/14f));
                bool swinging=attacker>=0 && i==encounter.TargetIndex || playingEnemyAction;
                if(!swinging) foreach(var spot in visual.Spots)
                {
                    spot.gameObject.SetActive(density>.005f && target.Alive);
                    if(density>.005f)
                    {
                        spot.GetComponent<MeshRenderer>().sharedMaterial=visual.Material;
                        spot.localScale=Vector3.one*(.35f+1.5f*density); spot.localRotation=Quaternion.identity;
                    }
                }
                for(int d=0;d<visual.Beads.Count;d++)
                {
                    var bead=visual.Beads[d]; bool visible=target.Alive && (density>=(d+1)/8f || target.Burn>0 && d<3);
                    bead.gameObject.SetActive(visible); if(!visible) continue;
                    float angle=d*2.4f+clock*.2f;
                    bead.localPosition=new Vector3(Mathf.Cos(angle)*(.65f+density*.2f),.95f+Mathf.Sin(angle)*.7f,-.35f);
                    bead.localScale=Vector3.one*(.45f+.65f*density);
                    bead.localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);
                }
            }
        }
        // Reused silhouettes communicate effect identity through shape and motion, not glare.
        IEnumerator PlayReactionAccent(TurnResult result,Vector3 landing,string overrideKind=null)
        {
            string kind=overrideKind ?? result.Recipe?.VisualKey ?? (result.Actor==Pigment.Green ? "분홍" : result.Actor==Pigment.Orange ? "잔불" : Expeditions.ColorName(result.Actor));
            float dose=Mathf.Clamp01((float)(result.ConsumedPercent/100));
            if(result.Reaction==null) dose=Mathf.Clamp01((float)(result.IncomingPercent/100));
            bool burst=result.Reaction?.IsPure==true;
            float size=Mathf.Lerp(.40f,1.35f,dose)+(burst ? .25f : 0);
            int amount=Mathf.Clamp(Mathf.RoundToInt(3+9*dose),3,12);
            var color=result.Reaction!=null ? Palette.ReactionColor(result.Reaction) : Palette.PigmentColor(result.Actor);
            color=Color.Lerp(Palette.Muted,color,.35f+.65f*dose);
            if(!reactionAccents.TryGetValue(kind,out var accent) || !accent)
            {
                accent=Root("Pigment effect · "+kind,world,Vector3.zero); reactionAccents[kind]=accent;
                for(int i=0;i<12;i++)
                {
                    if(kind=="초록") Polygon("Vine stroke",accent,Vector3.zero,color,new Vector2(-.09f,-.6f),new Vector2(.09f,-.6f),new Vector2(.21f,-.1f),new Vector2(.05f,.3f),new Vector2(.17f,.7f),new Vector2(-.06f,.7f),new Vector2(-.19f,.12f));
                    else if(kind=="보라") Polygon("Fracture",accent,Vector3.zero,color,new Vector2(-.04f,-.7f),new Vector2(.09f,-.12f),new Vector2(-.1f,.1f),new Vector2(.08f,.75f),new Vector2(.03f,.12f),new Vector2(.21f,-.1f),new Vector2(.02f,-.7f));
                    else if(kind=="크림" || kind=="노랑") Polygon("Ward tile",accent,Vector3.zero,color,new Vector2(-.18f,-.27f),new Vector2(.18f,-.27f),new Vector2(.22f,.2f),new Vector2(0,.34f),new Vector2(-.22f,.2f));
                    else if(kind=="하늘") Polygon("Piercing stroke",accent,Vector3.zero,color,new Vector2(-.7f,-.045f),new Vector2(.55f,-.045f),new Vector2(.9f,0),new Vector2(.55f,.045f),new Vector2(-.7f,.045f));
                    else if(kind=="파랑") Ellipse("Water ripple",accent,Vector3.zero,new Vector2(.25f,.055f),color,16);
                    else if(kind=="분홍" || kind=="흰색") Ellipse("Flower petal",accent,Vector3.zero,new Vector2(.13f,.29f),color,12);
                    else Polygon("Paint splash",accent,Vector3.zero,color,new Vector2(-.13f,-.1f),new Vector2(.12f,-.1f),new Vector2(.08f,.23f),new Vector2(0,.48f),new Vector2(-.12f,.16f));
                }
            }
            accent.position=landing+new Vector3(0,.1f,-.35f); accent.localScale=Vector3.one*size; accent.gameObject.SetActive(true);
            for(int i=0;i<accent.childCount;i++) { accent.GetChild(i).gameObject.SetActive(i<amount); accent.GetChild(i).GetComponent<MeshRenderer>().sharedMaterial=Mat(color); }
            yield return Animate(.22f+.26f*dose,t=>
            {
                for(int i=0;i<amount;i++)
                {
                    var glyph=accent.GetChild(i); float angle=i*Mathf.PI*2/amount;
                    float envelope=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t));
                    if(kind=="잔불")
                    {
                        glyph.localPosition=new Vector3((i%4-1.5f)*.3f,-.4f+t*(.8f+i*.08f),-.02f*i);
                        glyph.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*3+i)*15); glyph.localScale=new Vector3(.65f,envelope,1);
                    }
                    else if(kind=="초록")
                    {
                        glyph.localPosition=new Vector3((i%3-1)*.38f,-.3f+t*.3f,-.03f*i); glyph.localRotation=Quaternion.Euler(0,0,(i%2==0 ? 1 : -1)*18);
                        glyph.localScale=new Vector3(.8f,Mathf.Min(1,t*5)*(1-t*.3f),1);
                    }
                    else if(kind=="보라")
                    {
                        glyph.localPosition=new Vector3((i%3-1)*.4f,(i/3-1)*.25f,-.02f*i); glyph.localRotation=Quaternion.Euler(0,0,-25+i*39);
                        glyph.localScale=Vector3.one*envelope;
                    }
                    else if(kind=="크림" || kind=="노랑")
                    {
                        glyph.localPosition=new Vector3(Mathf.Cos(angle)*(.55f+.2f*t),Mathf.Sin(angle)*(.7f+.15f*t),-.02f*i);
                        glyph.localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg+90); glyph.localScale=Vector3.one*envelope;
                    }
                    else if(kind=="하늘")
                    {
                        glyph.localPosition=new Vector3(-1.3f+3*t,(i%5-2)*.19f,-.02f*i); glyph.localRotation=Quaternion.Euler(0,0,8);
                        glyph.localScale=new Vector3(.6f+envelope,.6f,1)*envelope;
                    }
                    else if(kind=="파랑")
                    {
                        glyph.localPosition=new Vector3(0,(i-amount*.5f)*.16f,-.02f*i); glyph.localRotation=Quaternion.identity;
                        glyph.localScale=new Vector3(.8f+2*t,envelope,1);
                    }
                    else
                    {
                        float radius=.15f+t*(kind=="분홍" || kind=="흰색" ? .9f : 1.55f);
                        glyph.localPosition=new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius+(kind=="분홍" || kind=="흰색" ? t*.5f : -.3f*t*t),-.02f*i);
                        glyph.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg-90); glyph.localScale=Vector3.one*envelope;
                    }
                }
            });
            accent.gameObject.SetActive(false);
        }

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
            if(intent.Guard) { scale=new Vector3(1.13f,.64f,1); offset=new Vector3(.16f,-.02f,0); }
            else if(intent.Charge) { scale=new Vector3(1.1f,.72f,1); offset=new Vector3(.34f,0,0); angle=7; }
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
        public void ShowPainterHealth(CombatModel model,int focused)
        {
            int index=model.Phase==BattlePhase.Enemy ? model.DefenderIndex : focused;
            for(int i=0;i<heroes.Count && i<model.Painters.Count;i++)
            {
                if(i>=painterHealthRings.Count)
                {
                    var ring=MakeHealthRing("Painter health ring "+i,world,.71f,.55f,Palette.HealthEmpty,out _);
                    var arc=MakeHealthRing("Painter health arc "+i,ring,.68f,.58f,Palette.Gold,out var mesh);
                    arc.localPosition=Vector3.up*.005f;
                    var selection=MakeHealthRing("Painter selection "+i,ring,.77f,.74f,Palette.Gold,out _);
                    selection.localPosition=Vector3.up*.006f;
                    painterHealthRings.Add(ring); painterHealthArcs.Add(arc); painterHealthMeshes.Add(mesh); painterSelections.Add(selection);
                }
                var painter=model.Painters[i];
                var healthRing=painterHealthRings[i];
                healthRing.SetParent(heroes[i],false); healthRing.localPosition=new Vector3(0,.035f,0);
                healthRing.gameObject.SetActive(model.Phase!=BattlePhase.Setup && painter.Alive);
                FillRing(painterHealthMeshes[i],painter.Health/(float)PainterState.MaxHealth,.68f,.58f);
                painterHealthArcs[i].GetComponent<MeshRenderer>().sharedMaterial=Mat(painter.Health<=PainterState.MaxHealth/3 ? Palette.PigmentColor(Pigment.Red) : Palette.PigmentColor(painter.Color));
                painterSelections[i].gameObject.SetActive(i==index && !model.Finished && model.Phase!=BattlePhase.RoundCleared);
            }
        }
        public void ShowEnemyHealth(CombatModel model)
        {
            for(int i=0;i<enemyHealthArcs.Count && i<model.Enemies.Count;i++)
            {
                FillRing(enemyHealthMeshes[i],model.Enemies[i].Health/(float)model.Enemies[i].MaxHealth,.79f,.67f);
                enemySelectionRings[i].gameObject.SetActive(i==model.TargetIndex);
            }
        }
        void Shadow(Transform parent,float width)
        {
            var s=Ellipse("Paper shadow",parent,new Vector3(0,.01f,0),new Vector2(width,.38f*width),Palette.Forest);
            s.rotation=Quaternion.Euler(90,0,0);
        }
        public void SetParty(IReadOnlyList<Pigment> colors,IReadOnlyList<int> ids=null)
        {
            if(!world) return;
            foreach(var ring in painterHealthRings) if(ring) { ring.SetParent(world,false); ring.gameObject.SetActive(false); }
            foreach(var hero in heroes) if(hero) Release(hero.gameObject);
            heroes.Clear(); homes.Clear(); brushes.Clear(); allyEffects.Clear();
            for(int i=0;i<colors.Count;i++)
            {
                Pigment pigment=colors[i]; Color color=Palette.PigmentColor(pigment);
                var home=new Vector3(-5.7f+i*1.22f,0,i%2==0?.1f:-1.1f);
                var hero=Root("Painter "+pigment,world,home); homes.Add(home); heroes.Add(hero); Shadow(hero,.4f);
                var doll=Root("Paper doll",hero,Vector3.zero);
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
                brushes.Add(brush);
                Polygon("Brush",brush,Vector3.zero,Palette.Moon,new Vector2(0,0),new Vector2(.07f,-.02f),new Vector2(.43f,.9f),new Vector2(.35f,.92f));
                Polygon("Brush tip",brush,new Vector3(0,0,-.01f),color,new Vector2(.32f,.86f),new Vector2(.46f,.82f),new Vector2(.48f,1.15f));
                for(int leg=0;leg<2;leg++) Ellipse("Boot",doll,new Vector3(-.18f+leg*.34f,.05f,-.05f),new Vector2(.14f,.1f),Palette.Ink,12);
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
            }
        }
        void CreateAllyEffects(Transform hero,int index)
        {
            var effects=new AllyEffects();
            Color pink=Palette.MixColor(CombatModel.Recipes[3]);
            Color cream=Palette.MixColor(CombatModel.Recipes[4]);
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
            var outline=MakeHealthRing("Shield outline",effects.Ward,.98f,.93f,cream,out effects.WardMesh);
            outline.localPosition=new Vector3(0,1,-.24f);
            outline.localRotation=Quaternion.Euler(90,0,0);
            outline.localScale=new Vector3(.72f,1,1.04f);
            for(int i=0;i<3;i++) Ellipse("Ward sparkle",effects.Ward,new Vector3((i-1)*.65f,i==1 ? 2.03f : 1,-.26f),new Vector2(.075f,.075f),cream,4);
            effects.Ward.gameObject.SetActive(false);
            allyEffects.Add(effects);
        }
        public void ShowAllyEffect(TurnResult result)
        {
            if(result.Reaction==null && result.Source!=AttackSource.Skill) return;
            if(result.Allies==null) return;
            float fullness=(float)(result.Reaction?.Fullness ?? Math.Min(1,result.IncomingPercent/100));
            bool pure=result.Reaction?.IsPure ?? false;
            foreach(var ally in result.Allies)
            {
                if(ally.PainterIndex<0 || ally.PainterIndex>=allyEffects.Count) continue;
                var effect=allyEffects[ally.PainterIndex];
                if(ally.Healing>0)
                {
                    effect.HealingPower=pure ? 1.3f : .45f+.7f*fullness;
                    for(int i=0;i<effect.Petals.Count;i++) effect.Petals[i].gameObject.SetActive(i<Mathf.Clamp(Mathf.CeilToInt(ally.Healing/2f),2,6));
                    for(int i=0;i<effect.Crosses.Count;i++) effect.Crosses[i].gameObject.SetActive(i<Mathf.Clamp(Mathf.CeilToInt(ally.Healing/4f),1,3));
                    effect.HealingAge=0; effect.Healing.gameObject.SetActive(true);
                }
                if(ally.Shield>0)
                {
                    effect.WardPower=pure ? 1.3f : .45f+.7f*fullness;
                    FillRing(effect.WardMesh,1,.98f,.965f-.13f*Mathf.Clamp01(ally.Shield/20f));
                    effect.WardAge=0; effect.Ward.gameObject.SetActive(true);
                }
            }
        }
        IEnumerator PlaySupportTrails(TurnResult result,Vector3 landing)
        {
            if(result.Allies==null) yield break;
            bool drain=result.Recipe?.Drains==true || result.Reaction?.IsPure==true && result.Actor==Pigment.Green;
            bool any=false;
            foreach(var ally in result.Allies) if(ally.Charge>0 || drain && ally.Healing>0) any=true;
            if(!any) yield break;
            foreach(var drop in droplets) drop.gameObject.SetActive(false);
            for(int a=0;a<result.Allies.Count;a++)
            {
                var ally=result.Allies[a]; if(ally.Charge<=0 && !(drain && ally.Healing>0)) continue;
                for(int d=0;d<3 && a*3+d<droplets.Count;d++)
                    ColorEffect(droplets[a*3+d],Mat(ally.Charge>0 ? Palette.PigmentColor(encounter.Painters[ally.PainterIndex].Color) : Palette.PigmentColor(Pigment.Green)));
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
                }
            });
            foreach(var drop in droplets) drop.gameObject.SetActive(false);
            ShowAllyEffect(result);
        }
        void UpdateAllyEffects(float clock)
        {
            for(int i=0;i<allyEffects.Count;i++)
            {
                var effect=allyEffects[i];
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
                effect.Ward.gameObject.SetActive(shielded);
                if(shielded)
                {
                    effect.WardAge+=Time.unscaledDeltaTime;
                    float flare=Mathf.Max(0,1-effect.WardAge/.65f);
                    effect.Ward.localScale=Vector3.one*(1+flare*.12f*effect.WardPower+Mathf.Sin(clock*3.2f)*.02f);
                }
            }
        }
        void Update()
        {
            if(paused) return;
            if(Application.isPlaying) tellTime+=Time.unscaledDeltaTime;
            float t=Application.isPlaying?Time.unscaledTime:Time.realtimeSinceStartup;
            if(Application.isPlaying) { UpdateAllyEffects(t); UpdatePaintVisuals(t); }
            for(int i=0;i<heroes.Count;i++)
            {
                var hero=heroes[i]; if(!hero || hero.childCount<2 || i == attacker || playingEnemyAction) continue;
                hero.GetChild(1).localPosition=new Vector3(0,.025f*Mathf.Sin(t*2+i),0);
                hero.GetChild(1).localRotation=Quaternion.Euler(0,0,1.1f*Mathf.Sin(t*1.4f+i));
            }
            if(enemy && attacker < 0 && !playingEnemyAction) enemy.localScale=new Vector3(1,1+.015f*Mathf.Sin(t*1.8f),1);
            if(bossBody && !playingEnemyAction && attacker<0)
            {
                bool preparing=encounter!=null && encounter.IsBossRound && encounter.Phase==BattlePhase.Choose;
                PoseBossTell(encounter?.Intent ?? default,preparing ? .92f+.06f*Mathf.Sin(tellTime*2) : 0,tellTime);
            }
            for(int i=0;i<motes.Count;i++) if(motes[i]) motes[i].localPosition+=Vector3.up*(Mathf.Sin(t+i)*.04f*Time.unscaledDeltaTime);
        }
        public void BeginPlayerSwing(Pigment leadColor, EnemyIntent intent,int painterIndex=-1)
        {
            attacker = painterIndex>=0 ? painterIndex : encounter?.DefenderIndex ?? 0;
            if (cueSpark) cueSpark.sharedMaterial = Mat(Palette.Gold);
            if (enemy && intent.Guard) enemy.localScale = new Vector3(1.08f, .76f, 1);
            PosePlayerSwing(0, false);
        }

        public void PosePlayerSwing(double elapsed, bool awaitingInput)
        {
            if (!enemy || attacker < 0 || !heroes[attacker] || !brushes[attacker]) return;
            var hero = heroes[attacker];
            var brush = brushes[attacker];
            float approach = Mathf.SmoothStep(0, 1, Mathf.Clamp01((float)(elapsed / .56)));
            float windup = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, .68f, (float)elapsed));
            float swing = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, (float)CombatModel.TargetSeconds, (float)elapsed));
            hero.localPosition = Vector3.Lerp(homes[attacker], enemyHome + new Vector3(-3.1f, 0, -.48f), approach);
            hero.localPosition += Vector3.up * (Mathf.Sin(approach * Mathf.PI) * .16f);
            brush.localRotation = Quaternion.Euler(0, 0, 48 * windup - 93 * swing);
            if (!impactCue) return;
            impactCue.position = brush.TransformPoint(new Vector3(.45f, 1.10f, -.28f));
            impactCue.gameObject.SetActive(awaitingInput && elapsed >= CombatModel.TargetSeconds - CombatModel.GoodWindow);
        }

        public IEnumerator FinishPlayerSwing(TurnResult result)
        {
            if (!world || !enemy) yield break;
            if (impactCue) impactCue.gameObject.SetActive(false);
            var brush = attacker >= 0 ? brushes[attacker] : null;
            var brushTip = brush ? brush.TransformPoint(new Vector3(.45f, 1.1f, 0)) : world.TransformPoint(enemyHome + Vector3.left * 2);
            DrawArc(brushTip, enemy.TransformPoint(PaintCenter), Palette.PigmentColor(result.Actor), .7f, .16f);
            yield return Animate(.16f, t =>
            {
                if (brush) brush.localRotation = Quaternion.Euler(0, 0, -45 - 19 * Mathf.SmoothStep(0, 1, t));
                enemy.localPosition = enemyHome + Vector3.right * (.22f * Mathf.Sin(t * Mathf.PI));
            });
            ClearStroke();
            if (attacker >= 0 && heroes[attacker] && brush)
            {
                var hero = heroes[attacker];
                var start = hero.localPosition;
                var startRotation = brush.localRotation;
                yield return Animate(.29f, t =>
                {
                    hero.localPosition = Vector3.Lerp(start, homes[attacker], Mathf.SmoothStep(0, 1, t));
                    brush.localRotation = Quaternion.Slerp(startRotation, Quaternion.identity, t);
                });
            }
            enemy.localPosition = enemyHome;
            enemy.localScale = Vector3.one;
            attacker = -1;
        }

        public IEnumerator PlayPlayerEffect(TurnResult result, bool applyPaint = true, double paintPercent = 0)
        {
            if (!world || !enemy) yield break;
            if (impactCue) impactCue.gameObject.SetActive(false);
            float density=Mathf.Clamp01((float)(paintPercent/100));
            var settledColor=Color.Lerp(Palette.Paper,Palette.PigmentColor(result.Actor),.2f+.8f*density);
            var color = result.Reaction!=null ? Palette.ReactionColor(result.Reaction) : result.Recipe != null ? Palette.MixColor(result.Recipe) : settledColor;
            var freshColor = Palette.PigmentColor(result.Actor);
            if(result.Strength==PaintStrength.Weak) freshColor=Color.Lerp(freshColor,Palette.Paper,.28f);
            var paintMaterial = Mat(color);
            if(result.Reaction==null && result.Source!=AttackSource.Skill)
            {
                if(applyPaint) foreach(var spot in paintSpots)
                {
                    ColorEffect(spot,paintMaterial);
                    spot.localScale=new Vector3(.55f+.95f*density,.55f+.95f*density,1);
                    spot.localRotation=Quaternion.identity;
                }
                yield break;
            }
            float fullness=(float)(result.Reaction?.Fullness ?? Math.Min(1,result.IncomingPercent/100));
            Color startingColor=result.Reaction!=null ? Palette.PigmentColor(result.Reaction.BaseColor) : color;
            if(result.Recipe!=null && !wetPaintMaterial)
            {
                wetPaintMaterial=new Material(paperMaterial) { name="Wet paint blend", hideFlags=HideFlags.DontSave };
                wetPaintMaterial.SetFloat("_Cull",0); owned.Add(wetPaintMaterial);
            }
            if(wetPaintMaterial && result.Recipe!=null) wetPaintMaterial.SetColor("_BaseColor",startingColor);
            if(applyPaint) foreach (var spot in paintSpots) { ColorEffect(spot, result.Recipe!=null ? wetPaintMaterial : paintMaterial); spot.localScale=Vector3.one*.25f; }
            foreach (var drop in droplets) ColorEffect(drop, paintMaterial);
            var landing = enemy.TransformPoint(PaintCenter);
            yield return Animate(result.Recipe != null ? .43f : .32f, t =>
            {
                enemy.localPosition = enemyHome + Vector3.right * (.33f * Mathf.Sin(t * Mathf.PI));
                if(result.Recipe!=null) wetPaintMaterial.SetColor("_BaseColor",Color.Lerp(startingColor,color,Mathf.Clamp01(t*3)));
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
            if(result.Reaction!=null || result.Source==AttackSource.Skill) yield return PlayReactionAccent(result,landing);
            if(result.Recipe?.Pierces==true && result.Recipe.VisualKey!="하늘") yield return PlayReactionAccent(result,landing,"하늘");
            yield return PlaySupportTrails(result,landing);
            if(result.Reaction!=null && result.Reaction.Echoes.Count>0)
            {
                for(int i=0;i<droplets.Count;i++)
                {
                    var echo=result.Reaction.Echoes[i%result.Reaction.Echoes.Count];
                    ColorEffect(droplets[i],Mat(Color.Lerp(Palette.Paper,Palette.PigmentColor(echo.Color),.45f)));
                }
                yield return Animate(.18f,t=>
                {
                    for(int i=0;i<droplets.Count;i++)
                    {
                        var echo=result.Reaction.Echoes[i%result.Reaction.Echoes.Count];
                        float power=(float)(echo.Power/CombatModel.BlendEchoStrength);
                        float a=i*2.4f;
                        droplets[i].position=landing+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(.2f+t*(.35f+.3f*power))+new Vector3(0,0,-.25f);
                        droplets[i].localScale=Vector3.one*((.45f+.3f*power)*(1-t));
                    }
                });
                foreach(var drop in droplets) drop.gameObject.SetActive(false);
            }
            if(result.Splashes!=null && result.Splashes.Count>0)
            {
                foreach(var splash in result.Splashes)
                {
                    if(splash.TargetIndex>=enemyRoots.Count) continue;
                    var secondary=enemyRoots[splash.TargetIndex]; var home=secondary.localPosition;
                    var destination=secondary.TransformPoint(PaintCenter);
                    var spreadColor=splash.Reaction!=null ? Palette.ReactionColor(splash.Reaction) : freshColor;
                    DrawArc(landing,destination,spreadColor,.95f,.22f);
                    yield return Animate(.16f,t=>
                    {
                        secondary.localPosition=home+Vector3.right*(.18f*Mathf.Sin(t*Mathf.PI));
                        for(int d=0;d<droplets.Count;d++)
                        {
                            ColorEffect(droplets[d],Mat(spreadColor));
                            float angle=d*2.4f;
                            droplets[d].position=Vector3.Lerp(landing,destination,t)+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),-.2f)*(.2f+.4f*t);
                            droplets[d].localScale=Vector3.one*(.7f*(1-t));
                        }
                    });
                    secondary.localPosition=home;
                    foreach(var child in secondary.GetComponentsInChildren<Transform>(true)) if(child.name=="Paint on inkbeast")
                    {
                        bool painted=encounter!=null && encounter.Enemies[splash.TargetIndex].Paint.HasValue;
                        child.gameObject.SetActive(painted);
                        if(painted) { ColorEffect(child,Mat(freshColor)); child.localScale=Vector3.one*.85f; }
                    }
                    ClearStroke(); foreach(var drop in droplets) drop.gameObject.SetActive(false);
                }
            }
            enemy.localPosition = enemyHome;
            enemy.localScale = Vector3.one;
        }

        public IEnumerator PlayEnemyAction(EnemyIntent intent, TurnResult result, Func<double> elapsedTime,
            Func<bool> awaitingInput, Func<TimingGrade> onImpact)
        {
            if (!world || !enemy || heroes.Count == 0) yield break;
            playingEnemyAction = true;
            int defender=Mathf.Clamp(defenderIndex,0,heroes.Count-1);
            var partyFront = homes[defender];
            bool inkShot = intent.Ranged;
            var strikePosition = partyFront + new Vector3(2.1f, 0, .12f);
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
                var crouch = Vector3.Lerp(Vector3.one, new Vector3(1.11f, .7f, 1), windup);
                enemy.localScale = Vector3.Lerp(crouch, Vector3.one, intent.Guard ? 0 : strike);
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
                    var from = enemy.TransformPoint(new Vector3(-1.5f, 1.52f, -.32f));
                    DrawArc(from, Vector3.Lerp(from, partyContact, strike), EnemyPaint, .33f * strike, .19f);
                }
                bool canStillPress = awaitingInput();
                if (impactCue)
                {
                    impactCue.position = partyContact + new Vector3(.24f, .15f, -.16f);
                    impactCue.gameObject.SetActive(canStillPress && elapsed >= contact - CombatModel.GoodWindow);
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
                    if (defenderBrush) defenderBrush.localRotation = Quaternion.Euler(0, 0, -68 * (1 - t));
                    return;
                }
                if (result.Incoming <= 0) return;
                if (heroes[defender]) heroes[defender].localPosition = homes[defender] + Vector3.left * (.27f * Mathf.Sin(t * Mathf.PI));
            });
            ClearStroke();
            yield return Animate(.29f, t =>
            {
                enemy.localPosition = Vector3.Lerp(strikePosition, enemyHome, Mathf.SmoothStep(0, 1, t));
                enemy.localScale = Vector3.Lerp(enemy.localScale, Vector3.one, t);
                if(boss) PoseBossTell(intent,intent.Guard ? 1-t : 0,tellTime);
            });
            enemy.localPosition = enemyHome;
            enemy.localScale = Vector3.one;
            playingEnemyAction = false;
        }

        public IEnumerator PlayCounter(TurnResult result, Func<TurnResult> onImpact)
        {
            if (enemy && heroes.Count > 0)
            {
                BeginPlayerSwing(result.Actor, default,defenderIndex);
                yield return Animate(.34f, t => PosePlayerSwing(t * CombatModel.TargetSeconds, false));
            }
            var counter=onImpact();
            double percent=encounter!=null && counter.TargetIndex<encounter.Enemies.Count ? encounter.Enemies[counter.TargetIndex].PaintPercent : 0;
            yield return FinishPlayerSwing(counter);
            yield return PlayPlayerEffect(counter, true, percent);
        }

        public void ClearPaint()
        {
            foreach (var spot in paintSpots) if (spot) spot.gameObject.SetActive(false);
            foreach (var drop in droplets) if (drop) drop.gameObject.SetActive(false);
        }

        static void ColorEffect(Transform effect, Material material)
        {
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
