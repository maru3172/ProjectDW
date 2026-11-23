// File: Assets/ProjectDW/Editor/PrototypeBuilder.cs
// Target: Unity Editor 6000.6.10f1 / Windows x64. Editor-only.
using System.IO;
using System.Linq;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Cinemachine;

namespace ProjectDW.Editor
{
    public static class PrototypeBuilder
    {
        public const string ScenePath="Assets/ProjectDW/Scenes/PastelPrototype.unity";
        public const string FormationPath="Assets/ProjectDW/Scenes/PastelFormation.unity";
        [MenuItem("ProjectDW/Set Up Three Maps")]
        public static string EnsureExpeditionScenes()
        {
            if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
            if(EditorSceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Save the current scene first.");
            foreach(var map in Expeditions.Maps)
            {
                string destination="Assets/ProjectDW/Scenes/"+map.Scene+".unity";
                bool exists=File.Exists(destination);
                var scene=EditorSceneManager.OpenScene(exists ? destination : ScenePath);
                var stage=Object.FindAnyObjectByType<BattleStage>();
                stage.SetMap(map.Id);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene,destination)) throw new System.InvalidOperationException("Could not save "+destination);
            }
            var scenes=new[]{new EditorBuildSettingsScene(FormationPath,true)}.Concat(Expeditions.Maps.Select(map=>new EditorBuildSettingsScene("Assets/ProjectDW/Scenes/"+map.Scene+".unity",true))).ToArray();
            EditorBuildSettings.scenes=scenes.Concat(EditorBuildSettings.scenes.Where(existing=>!scenes.Any(scene=>scene.path==existing.path))).ToArray();
            EditorSceneManager.OpenScene(FormationPath);
            AssetDatabase.SaveAssets();
            return "Independent maps ready: MistForest, Snowfield, Village; three rounds per map.";
        }
        [MenuItem("ProjectDW/Create or Open Prototype")]
        public static string Create()
        {
            if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
            if(EditorSceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Save the current scene first.");
            if(File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); return ScenePath; }
            Directory.CreateDirectory("Assets/ProjectDW/Scenes"); Directory.CreateDirectory("Assets/ProjectDW/Art");
            AssetDatabase.Refresh();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var stage = CreateStage();
            EditorSceneManager.SaveScene(scene,ScenePath); AssetDatabase.SaveAssets(); Selection.activeGameObject=stage.gameObject;
            return ScenePath;
        }

        static BattleStage CreateStage()
        {
            const string materialPath = "Assets/ProjectDW/Art/Paper.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (!shader) throw new System.InvalidOperationException("URP Unlit shader is unavailable.");
                material = new Material(shader) { name = "ProjectDW Paper" };
                material.SetFloat("_Cull", 0);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            RenderSettings.skybox=null; RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Palette.Sky; RenderSettings.ambientEquatorColor=Palette.Muted;
            RenderSettings.ambientGroundColor=Palette.Wine;
            var cameraGo=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(CinemachineBrain));
            cameraGo.tag="MainCamera";
            var camera=cameraGo.GetComponent<Camera>(); camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Palette.Sky; camera.orthographic=true; camera.orthographicSize=5.1f;
            camera.transform.position=new Vector3(0,4.3f,-13); camera.transform.LookAt(new Vector3(0,1.2f,0));
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            var rigGo=new GameObject("Battle Camera",typeof(CinemachineCamera));
            rigGo.transform.SetPositionAndRotation(camera.transform.position,camera.transform.rotation);
            var rig=rigGo.GetComponent<CinemachineCamera>(); var lens=rig.Lens;
            lens.OrthographicSize=5.1f; lens.ModeOverride=LensSettings.OverrideModes.Orthographic; rig.Lens=lens;
            var sun=new GameObject("Warm moon key",typeof(Light)).GetComponent<Light>(); sun.type=LightType.Directional;
            sun.color=Palette.Moon; sun.intensity=1.15f; sun.shadows=LightShadows.Soft; sun.transform.rotation=Quaternion.Euler(42,-35,0);
            var stage=new GameObject("Battle Stage").AddComponent<BattleStage>(); stage.Configure(camera,material);
            stage.enabled=false; stage.enabled=true;
            return stage;
        }

        [MenuItem("ProjectDW/Finish Prototype Setup")]
        public static string Complete()
        {
            if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
            if(EditorSceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Save the current scene first.");
            if(EditorSceneManager.GetActiveScene().path!=ScenePath) EditorSceneManager.OpenScene(ScenePath);
            // Import only TMP Essentials; no modal importer window.
            if(!AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                TMP_PackageResourceImporter.ImportResources(true,false,false);
                return "TMP Essentials importing. Run Finish Prototype Setup again after the import completes.";
            }
            const string fontPath="Assets/ProjectDW/Fonts/NanumGothic SDF.asset";
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            if(!font)
            {
                AssetDatabase.Refresh();
                var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectDW/Fonts/NanumGothic-Regular.ttf");
                if(!source) throw new System.InvalidOperationException("Nanum Gothic font is missing.");
                font=TMP_FontAsset.CreateFontAsset(source,42,5,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
                font.name="Nanum Gothic ProjectDW";
                var text=string.Concat(Directory.GetFiles("Assets/ProjectDW","*.cs",SearchOption.AllDirectories).Select(File.ReadAllText));
                var characters=new string(text.Where(c=>!char.IsControl(c)).Distinct().ToArray());
                font.TryAddCharacters(characters,out string missing);
                AssetDatabase.CreateAsset(font,fontPath);
                AssetDatabase.AddObjectToAsset(font.material,font);
                foreach(var atlas in font.atlasTextures) if(atlas) AssetDatabase.AddObjectToAsset(atlas,font);
            }
            const string spritePath="Assets/ProjectDW/Art/UI Paper.asset";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if(!sprite)
            {
                var texture=new Texture2D(4,4,TextureFormat.RGBA32,false) {name="UI paper pixel"};
                texture.SetPixels(Enumerable.Repeat(Color.white,16).ToArray()); texture.Apply();
                sprite=Sprite.Create(texture,new Rect(0,0,4,4),new Vector2(.5f,.5f),4);
                sprite.name="UI Paper"; AssetDatabase.CreateAsset(sprite,spritePath); AssetDatabase.AddObjectToAsset(texture,sprite);
            }
            var stage=Object.FindAnyObjectByType<BattleStage>();
            if(!stage) throw new System.InvalidOperationException("BattleStage is missing.");
            var rig=Object.FindAnyObjectByType<CinemachineCamera>();
            var root=GameObject.Find("Prototype Combat"); if(!root) root=new GameObject("Prototype Combat");
            var controller=root.GetComponent<CombatController>(); if(!controller) controller=root.AddComponent<CombatController>();
            var hud=root.GetComponent<BattleHud>(); if(!hud) hud=root.AddComponent<BattleHud>();
            hud.Configure(font,sprite); controller.Configure(stage,hud,rig);
            EnsureEventSystem();
            if(!Object.FindAnyObjectByType<Volume>())
            {
                const string profilePath="Assets/ProjectDW/Art/Forest Volume.asset";
                var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
                if(!profile)
                {
                    profile=ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile,profilePath);
                    var tone=profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.Neutral);
                    var bloom=profile.Add<Bloom>(true); bloom.intensity.Override(.25f); bloom.threshold.Override(1.1f);
                    var vignette=profile.Add<Vignette>(true); vignette.intensity.Override(.18f);
                    var grading=profile.Add<ColorAdjustments>(true); grading.saturation.Override(5); grading.contrast.Override(4);
                    foreach(var component in profile.components) AssetDatabase.AddObjectToAsset(component,profile);
                }
                var volume=new GameObject("Forest atmosphere").AddComponent<Volume>(); volume.isGlobal=true; volume.sharedProfile=profile;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
            CreateOrOpenFormation(font, sprite);
            return "Prototype ready: PastelFormation → PastelPrototype.";
        }

        static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>()) return;
            var system = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        static void CreateOrOpenFormation(TMP_FontAsset font, Sprite sprite)
        {
            if (File.Exists(FormationPath))
            {
                EditorSceneManager.OpenScene(FormationPath);
            }
            else
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var stage = CreateStage();
                var formation = new GameObject("Party Formation").AddComponent<FormationScreen>();
                formation.Configure(stage, font, sprite);
                EnsureEventSystem();
                if (!EditorSceneManager.SaveScene(scene, FormationPath))
                    throw new System.InvalidOperationException("Could not save formation scene.");
            }
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(FormationPath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            }.Concat(EditorBuildSettings.scenes.Where(scene => scene.path != FormationPath && scene.path != ScenePath)).ToArray();
        }

        public static string BuildWindows()
        {
            if(EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode before building.");
            Directory.CreateDirectory("Builds/Windows");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            { scenes=new[]{FormationPath}.Concat(Expeditions.Maps.Select(map=>"Assets/ProjectDW/Scenes/"+map.Scene+".unity")).ToArray(),locationPathName="Builds/Windows/ProjectDW.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development });
            if(report.summary.result!=BuildResult.Succeeded) throw new System.InvalidOperationException($"Build failed: {report.summary.result}, {report.summary.totalErrors} errors.");
            return $"Succeeded | errors={report.summary.totalErrors} | bytes={report.summary.totalSize} | Builds/Windows/ProjectDW.exe";
        }
    }
}
