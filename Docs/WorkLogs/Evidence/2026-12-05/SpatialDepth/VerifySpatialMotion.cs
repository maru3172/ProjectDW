using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
using Unity.Cinemachine;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();var h=UnityEngine.Object.FindAnyObjectByType<BattleHud>();var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
void Field(object o,string n,object v)=>o.GetType().GetField(n,flags).SetValue(o,v);
object[] Items(object o,string n)=>((IEnumerable)Read(o,n)).Cast<object>().ToArray();
int checks=0;void Check(bool b,string text){if(!b)throw new Exception(text);checks++;}
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
async Task Until(Func<bool> test,string text){double end=UnityEditor.EditorApplication.timeSinceStartup+14;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception(text);await Task.Delay(8);}}
async Task Photo(string name)
{
 c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/"+name+".png");await Task.Delay(140);c.SetPaused(false);
}
var camera=c.Stage.StageCamera;var rig=(CinemachineCamera)Read(c,"cameraRig");var position=rig.transform.position;var rotation=rig.transform.rotation;float fov=rig.Lens.FieldOfView;
var rows=new List<string>{"phase,frame,cameraMovement,cameraRotation,fov"};
void CameraCheck(string phase)
{
 c.Stage.UpdateSpatialCamera(rig,c.Model);
 float movement=Vector3.Distance(position,rig.transform.position),turn=Quaternion.Angle(rotation,rig.transform.rotation);
 Check(movement<.0001f && turn<.001f && Mathf.Abs(rig.Lens.FieldOfView-fov)<.001f,"camera pose/FOV remains stable during "+phase);
 Check(!camera.orthographic,"real perspective stays active");rows.Add($"{phase},{Time.frameCount},{movement:R},{turn:R},{rig.Lens.FieldOfView:R}");
}
bool enabled=c.enabled;
try
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;Field(c,"specialAction",null);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.MistForest);c.Model.SetParty(new[]{0,3,6,9});c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.Choose);c.Model.SelectPainter(1);Set(c,"FocusedColor",1);Set(c,"ActivePainterIndex",-1);Set(c.Model.Target,"Health",500);
 c.Stage.SetMap(MapId.MistForest);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(100);
 CameraCheck("Choose");var pools=Items(c.Stage,"floorPaint");Check(pools.Length==6,"floor paint is a fixed six-slot pool");
 Check(pools.All(p=>((Renderer[])Read(p,"Renderers")).Length==19),"each floor slot reuses10 floor stains and9 world-space beads");
 var heroes=Items(c.Stage,"heroes").Cast<Transform>().ToArray();var homes=Items(c.Stage,"homes").Cast<Vector3>().ToArray();var enemies=Items(c.Stage,"enemyRoots").Cast<Transform>().ToArray();
 Check(Mathf.Abs(homes[0].z-homes[1].z)>2,"the party has a visible front/back separation");
 c.Proceed();Check(c.Model.Phase==BattlePhase.Timing,"actual attack begins");c.Stage.PosePlayerSwing(.28,true);await Task.Delay(50);
 Check(Mathf.Abs(heroes[1].localPosition.z-homes[1].z)>.4f,"approach crosses depth rather than a screen-only translation");
 Check(Mathf.Abs(heroes[1].Find("Paper shadow").position.y-.012f)<.002f,"shadow stays on the ground during attack hop");CameraCheck("Approach");await Photo("Action-DepthApproach");
 c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);float distance=Vector2.Distance(new Vector2(heroes[1].localPosition.x,heroes[1].localPosition.z),new Vector2(enemies[0].localPosition.x,enemies[0].localPosition.z));
 Check(distance<1.8f,"brush reaches a nearby real target instead of stopping three units short");
 Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Good});
 Check(c.Model.Target.Health==491 && c.Model.Target.PaintPercent==30,"spatial attack preserves same-contact damage and paint");CameraCheck("Contact");
 c.SetPaused(true);c.Stage.GetType().GetMethod("TickSpatialStage",flags).Invoke(c.Stage,new object[]{.12f});
 var active=pools.First(p=>((Transform)Read(p,"Root")).gameObject.activeSelf);var blot=(Transform)Read(active,"Root");
 Check(Mathf.Abs(blot.localPosition.y-.018f)<.001f,"stain is drawn on the floor below health ring");
 var beads=(Transform[])Read(active,"Beads");Check(beads.Any(b=>b.position.y>.05f) && beads.Max(b=>b.position.z)-beads.Min(b=>b.position.z)>.05f,"paint sprays through height and depth");
 await Photo("Action-SpatialContact");await Until(()=>c.Model.Phase==BattlePhase.Choose,"attack completes");CameraCheck("Return");
 Check(Vector3.Distance(heroes[1].localPosition,homes[1])<.001f,"attacker returns to original 3D home");
 Check(((MaterialPropertyBlock)Read(active,"Block")).GetColor("_BaseColor").a>0,"wet stain starts visible");
 Check(((Transform[])Read(active,"Stains")).Skip(1).Count(s=>s.gameObject.activeSelf)==7,"a normal good hit leaves7 visible landed stains");await Photo("Ground-Settled");
 await Until(()=>(float)Read(active,"Age")>=1.3f,"hold then fade");var fading=((MaterialPropertyBlock)Read(active,"Block")).GetColor("_BaseColor").a;
 Check(blot.gameObject.activeSelf && fading>0 && fading<.88f,"floor paint visibly fades while still active");await Photo("Ground-Fading");
 await Until(()=>pools.All(p=>!((Transform)Read(p,"Root")).gameObject.activeSelf),"paint disappears after the short lifetime");Check((float)Read(active,"Age")>=1.9f,"paint finishes its short timed lifetime");await Photo("Ground-Cleared");
 var stamp=c.Stage.GetType().GetMethod("StampFloorPaint",flags);int hp=c.Model.Target.Health;
 for(int i=0;i<30;i++)stamp.Invoke(c.Stage,new object[]{new Vector3(2+i%2,0,.7f),ProjectDW.Presentation.Palette.PigmentColor(Pigment.Blue),.7f});
 Check(Items(c.Stage,"floorPaint").Length==6 && c.Model.Target.Health==hp,"repeated visual splats reuse the pool without damage or growth");
 var ranges=new List<string>{"power,maxLandingDistance,landedStains"};float weak=0,strong=0;
 foreach(float power in new[]{.16f,.28f,1.25f})
 {
  c.SetPaused(true);foreach(var item in pools)((Transform)Read(item,"Root")).gameObject.SetActive(false);
  stamp.Invoke(c.Stage,new object[]{Vector3.zero,ProjectDW.Presentation.Palette.PigmentColor(Pigment.Red),power});
  var probe=pools.OrderBy(p=>(int)Read(p,"Seed")).Last();Field(probe,"Seed",1);
  c.Stage.GetType().GetMethod("TickSpatialStage",flags).Invoke(c.Stage,new object[]{.65f});
  var stains=((Transform[])Read(probe,"Stains")).Skip(1).Where(s=>s.gameObject.activeSelf).ToArray();float radius=stains.Max(s=>new Vector2(s.localPosition.x,s.localPosition.z).magnitude);
  Check(stains.Length==(power<=.2f ? 3 : power<.4f ? 5 : 9),"counter is restrained while stronger bursts throw more wet paint");ranges.Add($"{power:R},{radius:R},{stains.Length}");
  if(power>.2f && power<1)weak=radius;else if(power>=1)strong=radius;await Photo(power<=.2f ? "Ground-Counter" : power<1 ? "Ground-Weak" : "Ground-Strong");
 }
 Check(strong>weak*1.7f && strong>1.5f,"more powerful bursts leave paint substantially farther away");
 System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/PaintRanges.csv",ranges);
 var states=new[]{BattlePhase.Choose,BattlePhase.Timing,BattlePhase.Resolving,BattlePhase.Enemy,BattlePhase.RoundCleared,BattlePhase.Won};var original=c.Model.Phase;
 foreach(var state in states){Set(c.Model,"Phase",state);CameraCheck(state.ToString());}Set(c.Model,"Phase",original);
 return $"PASS: {checks} spatial assertions; stable camera/FOV, real perspective/depth approach, grounded shadows, close contact, same-frame rules, world spray, timed fading/cleanup and fixed pool.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/CameraTrace.csv",rows);c.SetPaused(false);c.enabled=enabled;}
