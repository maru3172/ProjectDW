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
            Forest = Hex("#33394E"), Sky = Hex("#66617F"), Moon = Hex("#EAC9AE"), Skin = Hex("#E1B79F");
        static readonly Color[] Pigments = { Hex("#DD8276"), Hex("#ECC365"), Hex("#8BAECB"), Hex("#FDF9ED") };
        static readonly Color[] Mixes = { Hex("#E9A061"), Hex("#A7B875"), Hex("#B499C8"),
            Hex("#E6A5B2"), Hex("#F4D997"), Hex("#ABD3D9") };
        public static Color PigmentColor(Pigment color) => Pigments[Mathf.Clamp((int)color, 0, 3)];
        public static Color MixColor(MixRecipe recipe)
        { for (int i=0;i<CombatModel.Recipes.Count;i++) if (CombatModel.Recipes[i] == recipe) return Mixes[i]; return Gold; }
        public static Color Alpha(Color c, float a) { c.a = a; return c; }
    }

    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class BattleStage : MonoBehaviour
    {
        [SerializeField] Camera stageCamera;
        [SerializeField] Material paperMaterial;
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly Dictionary<Color,Material> materials = new Dictionary<Color,Material>();
        readonly List<Transform> heroes = new List<Transform>();
        readonly List<Vector3> homes = new List<Vector3>();
        readonly List<Transform> brushes = new List<Transform>();
        readonly List<Transform> motes = new List<Transform>();
        readonly List<Transform> paintSpots = new List<Transform>();
        readonly List<Transform> droplets = new List<Transform>();
        Transform world, enemy;
        Transform impactCue;
        MeshRenderer cueSpark;
        Vector3 enemyHome;
        LineRenderer stroke;
        bool paused;
        bool playingEnemyAction;
        int attacker = -1;
        static readonly Color EnemyPaint = Palette.Hex("#35263F");
        static readonly Color ParryColor = Palette.Hex("#B9E3EE");
        static readonly Vector3 PaintCenter = new Vector3(.34f, 1.03f, -.18f);
        public Camera StageCamera => stageCamera;
        public int HeroCount => heroes.Count;
        public void SetPaused(bool value) { paused=value; }
        public void Configure(Camera camera, Material material) { stageCamera = camera; paperMaterial = material; }
        void OnEnable() { if (stageCamera && paperMaterial) Build(); }
        void OnDisable()
        {
            StopAllCoroutines();
            if (world) Release(world.gameObject);
            foreach (var obj in owned) if (obj) Release(obj);
            owned.Clear(); materials.Clear(); heroes.Clear(); homes.Clear(); brushes.Clear(); motes.Clear();
            paintSpots.Clear(); droplets.Clear(); world = null; attacker = -1; playingEnemyAction = false;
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
            world=Root("Paper forest (generated preview)",transform,Vector3.zero);
            world.gameObject.hideFlags=HideFlags.DontSave;
            var random=new System.Random(47);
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
            SetParty(new[]{Pigment.Red,Pigment.Yellow,Pigment.Blue});
            enemyHome=new Vector3(3.7f,0,.2f); enemy=Root("Inkbeast",world,enemyHome);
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
        void Shadow(Transform parent,float width)
        {
            var s=Ellipse("Paper shadow",parent,new Vector3(0,.01f,0),new Vector2(width,.38f*width),Palette.Forest);
            s.rotation=Quaternion.Euler(90,0,0);
        }
        public void SetParty(IReadOnlyList<Pigment> colors)
        {
            if(!world) return;
            foreach(var hero in heroes) if(hero) Release(hero.gameObject);
            heroes.Clear(); homes.Clear(); brushes.Clear();
            for(int i=0;i<colors.Count;i++)
            {
                Pigment pigment=colors[i]; Color color=Palette.PigmentColor(pigment);
                var home=new Vector3(-5.4f+i*1.3f,0,i%2==0?.1f:-1.1f);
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
            }
        }
        void Update()
        {
            if(paused) return;
            float t=Application.isPlaying?Time.unscaledTime:Time.realtimeSinceStartup;
            for(int i=0;i<heroes.Count;i++)
            {
                var hero=heroes[i]; if(!hero || hero.childCount<2 || i == attacker || playingEnemyAction) continue;
                hero.GetChild(1).localPosition=new Vector3(0,.025f*Mathf.Sin(t*2+i),0);
                hero.GetChild(1).localRotation=Quaternion.Euler(0,0,1.1f*Mathf.Sin(t*1.4f+i));
            }
            if(enemy && attacker < 0 && !playingEnemyAction) enemy.localScale=new Vector3(1,1+.015f*Mathf.Sin(t*1.8f),1);
            for(int i=0;i<motes.Count;i++) if(motes[i]) motes[i].localPosition+=Vector3.up*(Mathf.Sin(t+i)*.04f*Time.unscaledDeltaTime);
        }
        public void BeginPlayerSwing(Pigment leadColor, EnemyIntent intent)
        {
            attacker = heroes.FindIndex(hero => hero && hero.name == "Painter " + leadColor);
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
            var color = Palette.MixColor(result.Recipe);
            var paintMaterial = Mat(color);
            foreach (var spot in paintSpots) ColorEffect(spot, paintMaterial);
            foreach (var drop in droplets) ColorEffect(drop, paintMaterial);
            var brush = attacker >= 0 ? brushes[attacker] : null;
            var brushTip = brush ? brush.TransformPoint(new Vector3(.45f, 1.1f, 0)) : world.TransformPoint(enemyHome + Vector3.left * 2);
            var landing = enemy.TransformPoint(PaintCenter);
            DrawArc(brushTip, landing, color, .7f, .17f);
            yield return Animate(.32f, t =>
            {
                if (brush) brush.localRotation = Quaternion.Euler(0, 0, -45 - 19 * Mathf.SmoothStep(0, 1, t));
                enemy.localPosition = enemyHome + Vector3.right * (.33f * Mathf.Sin(t * Mathf.PI));
                for (int i = 0; i < droplets.Count; i++)
                {
                    var drop = droplets[i];
                    float angle = i * 2.4f;
                    var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    drop.position = landing + direction * (t * (.95f + i * .04f)) + new Vector3(0, -.35f * t * t, -.20f);
                    drop.localScale = Vector3.one * ((1 - t) * (1 + .35f * (int)result.Grade));
                }
            });
            ClearStroke();
            foreach (var drop in droplets) drop.gameObject.SetActive(false);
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

        public IEnumerator PlayEnemyAction(EnemyIntent intent, TurnResult result, Func<double> elapsedTime,
            Func<bool> awaitingInput, Func<TimingGrade> onImpact)
        {
            if (!world || !enemy || heroes.Count == 0) yield break;
            playingEnemyAction = true;
            var partyFront = homes[heroes.Count - 1];
            bool inkShot = !intent.Guard && !intent.Charge && intent.Damage == 4;
            var strikePosition = partyFront + new Vector3(2.1f, 0, .12f);
            if (intent.Guard || inkShot) strikePosition = enemyHome;
            if (result.Stopped) strikePosition = Vector3.Lerp(enemyHome, strikePosition, .38f);
            var anticipationEnd = enemyHome + Vector3.right * .30f;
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
            var defenderBrush = brushes.Count > 0 ? brushes[brushes.Count - 1] : null;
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
                for (int i = 0; i < heroes.Count; i++)
                    if (heroes[i]) heroes[i].localPosition = homes[i] + Vector3.left * (.27f * Mathf.Sin(t * Mathf.PI));
            });
            ClearStroke();
            yield return Animate(.29f, t =>
            {
                enemy.localPosition = Vector3.Lerp(strikePosition, enemyHome, Mathf.SmoothStep(0, 1, t));
                enemy.localScale = Vector3.Lerp(enemy.localScale, Vector3.one, t);
            });
            enemy.localPosition = enemyHome;
            enemy.localScale = Vector3.one;
            playingEnemyAction = false;
        }

        public IEnumerator PlayCounter(TurnResult result, Action onImpact)
        {
            if (enemy && heroes.Count > 0)
            {
                BeginPlayerSwing(result.Recipe.First, default);
                yield return Animate(.34f, t => PosePlayerSwing(t * CombatModel.TargetSeconds, false));
            }
            onImpact();
            yield return FinishPlayerSwing(result);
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
