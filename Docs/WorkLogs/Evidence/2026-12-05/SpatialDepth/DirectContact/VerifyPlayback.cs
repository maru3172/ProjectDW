using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
using TMPro;
CombatController c=null;BattleHud h=null;
double start=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
 var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(f && !c)f.EnterBattle();
 if(UnityEditor.EditorApplication.timeSinceStartup>start)throw new Exception("Battle startup timeout");await Task.Delay(12);
}
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Read(object owner,string name)=>owner.GetType().GetField(name,flags).GetValue(owner);
void Field(object owner,string name,object value)=>owner.GetType().GetField(name,flags).SetValue(owner,value);
void Set(object owner,string name,object value)=>owner.GetType().GetProperty(name).SetValue(owner,value);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
Transform[] Enemies()=>((IEnumerable)Read(c.Stage,"enemyRoots")).Cast<Transform>().ToArray();
object[] Slots()=>((Array)Read(Read(c.Stage,"feedback"),"bursts")).Cast<object>().ToArray();
string Shape(object s)=>Read(s,"Shape").ToString();
bool Active(object s)=>((Transform)Read(s,"Root")).gameObject.activeSelf;
bool GlintOnly(object slot){var uv=new System.Collections.Generic.List<Vector3>();((Mesh)Read(slot,"Mesh")).GetUVs(0,uv);return uv.Count>0 && uv.All(v=>v.z==0);}
bool Has(string shape)=>Slots().Any(s=>Active(s) && Shape(s)==shape);
bool Died(EnemyState target)=>((IEnumerable)Read(c.Stage,"presentedDefeats")).Cast<EnemyState>().Contains(target);
int checks=0;var cases=new System.Collections.Generic.List<string>();
int warmFrame=Time.frameCount;await Task.Delay(80);if(Time.frameCount==warmFrame)throw new Exception("Camera warmup frames did not advance");
var stableCamera=c.Stage.StageCamera;var stablePosition=stableCamera.transform.position;var stableRotation=stableCamera.transform.rotation;float stableFov=stableCamera.fieldOfView;int cameraChecks=0;
var cameraRows=new System.Collections.Generic.List<string>{"frame,phase,movement,rotation,fov"};
void ObserveCamera()
{
 c.Stage.UpdateSpatialCamera((Unity.Cinemachine.CinemachineCamera)Read(c,"cameraRig"),c.Model);
 float moved=Vector3.Distance(stablePosition,stableCamera.transform.position),rotated=Quaternion.Angle(stableRotation,stableCamera.transform.rotation);
 if(moved>.0001f || rotated>.001f || Mathf.Abs(stableCamera.fieldOfView-stableFov)>.001f)throw new Exception("Camera moved during actual combat playback");
 cameraChecks++;cameraRows.Add($"{Time.frameCount},{c.Model.Phase},{moved:R},{rotated:R},{stableCamera.fieldOfView:R}");
}
void Check(bool ok,string reason){if(!ok)throw new Exception(reason);checks++;}
async Task Until(Func<bool> test,string text,double timeout=12)
{double limit=UnityEditor.EditorApplication.timeSinceStartup+timeout;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception(text);await Task.Delay(8);}}
async Task Photo(string name)
{
 c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);
 Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/DirectContact/Regression-"+name+".png");await Task.Delay(90);
}
async Task Fresh(MapId map,int round=1)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;
 Field(c,"specialAction",null);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(map);c.Model.SetParty(new[]{0,3,6,9});
 c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
 for(int n=1;n<round;n++){Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();}
 Set(c.Model,"Phase",BattlePhase.Choose);c.Model.SelectPainter(0);Set(c,"FocusedColor",0);Set(c,"ActivePainterIndex",-1);
 c.Stage.SetMap(map);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(120);
}
void Resolve()
{
 c.Proceed();Check(c.Model.Phase==BattlePhase.Timing,"actual attack begins timing");
 Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
 c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});
}
bool wasEnabled=c.enabled;
try
{
 foreach(bool burst in new[]{false,true})
 {
  await Fresh(MapId.MistForest);var target=c.Model.Enemies[0];Set(target,"Health",burst ? 13 : 1);
  if(burst) target.GetType().GetMethod("SetPaintLayers",flags).Invoke(target,new object[]{new[]{new PaintLayer(Pigment.Blue,40),new PaintLayer(Pigment.Red,10),new PaintLayer(Pigment.White,40)}});
  c.ChooseTarget(0);c.ChoosePainter(0);int preview=c.Model.PreviewReactions().Count;Refresh();Resolve();
  Check(target.Health==(burst ? 1 : 0),"base contact is delivered immediately before any color burst");
  bool full=false;double limit=UnityEditor.EditorApplication.timeSinceStartup+12;
  while(target.Alive)
  {
   if(c.Stage.TryGetStackPreview(0,out _,out float fill) && fill>=.999f)full=true;
   if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception("Lethal contact timeout");await Task.Delay(6);
  }
  if(burst)Check(preview==3 && full,"a lethal multi-reaction plan still displays 100 percent before its first delivered burst");
  await Until(()=>Slots().Any(s=>Active(s) && (float)Read(s,"Age")>.065f),"Last-impact VFX missing");
  Check(Enemies()[0].gameObject.activeSelf,"the last hit is visible while the body collapses"); if(burst)Check(Died(target) && Has("Defeat"),"lethal color burst starts death at impact instead of waiting for the effect");else Check(Died(target) && Has("Defeat"),"direct basic hit starts death in the impact frame");
  if(burst)Check(Has("Passive") && h.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.gameObject.activeInHierarchy && t.text=="패시브"),"passive seal and short word appear without long name text");
  await Photo(burst ? "LethalBurst" : "LethalNormal");c.SetPaused(false);
  await Until(()=>Died(target) && Enemies()[0].localScale.y<.55f && Enemies()[0].gameObject.activeSelf,"Enemy collapse pose missing");
  Check(Has("Defeat"),"collapse must include colored paper fragments");await Photo(burst ? "BurstCollapse" : "NormalCollapse");c.SetPaused(false);
  await Until(()=>c.Model.Phase==BattlePhase.Choose,"Lethal action did not complete");
  Check(!Enemies()[0].gameObject.activeSelf && c.Model.Enemies[1].Health==c.Model.Enemies[1].MaxHealth,"dead target hides after its effect and other targets do not receive cancelled reactions");
  Check(((IEnumerable)Read(c.Stage,"presentedDefeats")).Cast<object>().Count()==1,"one enemy gets exactly one death presentation");
  cases.Add(burst ? "100 percent -> lethal first reaction -> passive text -> collapse, remaining chain cancelled" : "normal contact -> recoil -> paper collapse -> hidden");
 }
 await Fresh(MapId.MistForest,3);Set(c.Model.Enemies[0],"Health",1);c.ChoosePainter(0);Resolve();
 await Until(()=>Died(c.Model.Enemies[0]) && Enemies()[0].localScale.y<.6f && Enemies()[0].gameObject.activeSelf,"Boss collapse missing");
 await Photo("BossCollapse");c.SetPaused(false);await Until(()=>c.Model.Phase==BattlePhase.Won,"Victory should follow boss death motion");Check(!Enemies()[0].gameObject.activeSelf,"boss is hidden before victory UI");cases.Add("boss finishing contact and collapse before victory");

 await Fresh(MapId.MistForest);c.ChooseTarget(1);c.ChoosePainter(0);Set(c.Model.Painters[0],"Shield",3);Refresh();
 Check(((TMP_Text[])Read(h,"statusLabels"))[1].text.Contains("가시 반격 준비"),"the forest counter is telegraphed before attacking");await Photo("CounterWarning");c.SetPaused(false);Resolve();
 await Until(()=>c.CurrentActionText.StartsWith("가시 반격"),"counter windup not announced");
 Check(c.Model.Painters[0].Health==24 && c.Model.Painters[0].Shield==3,"riposte damage waits for its own contact");
 await Until(()=>c.Model.Painters[0].Health==22 && c.Model.Painters[0].Shield==0,"counter shield/HP contact missing");await Photo("EnemyRiposte");c.SetPaused(false);
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"riposte action failed to finish");
 Check(!c.Model.Enemies[1].CounterReady && c.Model.BattleTurn==0 && c.Model.ActionsRemaining==3,"riposte is one-shot and does not spend another player turn/action");
 Check(c.Model.Painters.Skip(1).All(p=>p.Health==24),"riposte hits only the attacking painter");cases.Add("live pre-telegraph -> attack -> separate riposte contact, shield 3 plus HP 2");

 foreach(string scenario in new[]{"Defense","DefenseGood","ShieldBreak","ShieldAbsorb","BurnDeath"})
 {
  await Fresh(MapId.MistForest);
  if(scenario=="ShieldBreak")Set(c.Model.Painters[0],"Shield",3);
  if(scenario=="ShieldAbsorb")Set(c.Model.Painters[0],"Shield",8);
  if(scenario=="BurnDeath"){Set(c.Model.Enemies[1],"Health",1);Set(c.Model.Enemies[1],"Burn",2);Set(c.Model.Enemies[1],"BurnTurns",1);}
  for(int i=0;i<4;i++){Check(c.Model.SelectPainter(i) && c.Model.Wait() && c.Model.CompletePlayerAction(),"prepare actual enemy turn");}
  Refresh();int floorSerialAtEnemyTurn=(int)Read(c.Stage,"nextFloorPaint");bool done=false;IEnumerator Run(){yield return (IEnumerator)c.GetType().GetMethod("Present",flags).Invoke(c,new object[]{default(TurnResult),false,null});done=true;}
  c.StartCoroutine(Run());bool block=false,parry=false,counter=false,shield=false,burn=false;double end=UnityEditor.EditorApplication.timeSinceStartup+20;
  while(!done)
  {
   ObserveCamera();
   if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception("Enemy playback timeout "+scenario);
   if(c.AwaitingDefenseInput)
   {
    bool miss=(scenario=="ShieldBreak" || scenario=="ShieldAbsorb") && object.ReferenceEquals(c.Model.ActingEnemy,c.Model.Enemies[0]);
    Field(c,"defenseGrade",(TimingGrade?)(miss ? TimingGrade.Miss : scenario=="DefenseGood" ? TimingGrade.Good : TimingGrade.Perfect));
   }
   if(scenario.StartsWith("Defense") && !block && Has("Block")){block=true;System.IO.File.AppendAllText("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/DirectContact/DefenseFloorTrace.txt",scenario+": before="+floorSerialAtEnemyTurn+", block="+Read(c.Stage,"nextFloorPaint")+", active="+string.Join(";",((IEnumerable)Read(c.Stage,"floorPaint")).Cast<object>().Where(p=>((Transform)Read(p,"Root")).gameObject.activeSelf).Select(p=>"seed="+Read(p,"Seed")+" age="+Read(p,"Age")+" power="+Read(p,"Power")))+"\n");Check(Slots().Any(s=>Active(s) && Shape(s)=="Block" && (bool)Read(s,"Critical")==(scenario!="DefenseGood")),"Perfect deflection has stronger pigment accent than Good");Check(Slots().Any(s=>Active(s) && Shape(s)=="Block" && (float)Read(s,"Power")<1),"block paint stays smaller than an offensive burst");Check((int)Read(c.Stage,"nextFloorPaint")==floorSerialAtEnemyTurn,"blocking does not spray the party floor");Check(Slots().Where(s=>Active(s) && Shape(s)=="Block").All(GlintOnly),"blocking uses glint geometry without wet paint stamps");await Photo(scenario+"-BlockContact");c.SetPaused(false);}
   if(scenario.StartsWith("Defense") && !parry && Has("Parry")){parry=true;Check(Slots().Any(s=>Active(s) && Shape(s)=="Parry" && (bool)Read(s,"Critical")==(scenario!="DefenseGood")),"Perfect parry has stronger pigment accent than Good");Check(Slots().Any(s=>Active(s) && Shape(s)=="Parry" && (float)Read(s,"Power")<1),"parry paint keeps the defender readable");Check((int)Read(c.Stage,"nextFloorPaint")==floorSerialAtEnemyTurn,"parry has no large ground spray");Check(Slots().Where(s=>Active(s) && Shape(s)=="Parry").All(GlintOnly),"parry uses a glint without paint; counter spray waits for contact");Check(!Has("Counter"),"counter paint does not precede its outgoing hit");await Photo(scenario+"-ParryContact");c.SetPaused(false);}
   if(scenario.StartsWith("Defense") && !counter && c.Model.Enemies[1].Health<c.Model.Enemies[1].MaxHealth){counter=true;Check(Has("Counter"),"player counter uses its own forward wet impact");Check(Slots().Any(s=>Active(s) && Shape(s)=="Counter" && (float)Read(s,"Power")<=.9f),"counter paint is restrained");Check(((IEnumerable)Read(c.Stage,"floorPaint")).Cast<object>().Where(p=>((Transform)Read(p,"Root")).gameObject.activeSelf).All(p=>(float)Read(p,"Power")<=.2f),"counter ground paint is a small short-lived dab");await Photo(scenario+"-PlayerCounter");c.SetPaused(false);}
   if((scenario=="ShieldBreak" || scenario=="ShieldAbsorb") && !shield && c.Model.Painters[0].Shield<(scenario=="ShieldBreak" ? 3 : 8))
   {
    shield=true;Check(scenario=="ShieldBreak" ? c.Model.Painters[0].Health==23 && Has("Shatter") : c.Model.Painters[0].Health==24 && c.Model.Painters[0].Shield==4 && Has("Ward"),"shield absorption and shatter are distinct at contact");
    Check(((UnityEngine.UI.Image[])Read(h,"shieldFills"))[0].color==ProjectDW.Presentation.Palette.Shield,"shield UI remains sky blue");await Photo(scenario);c.SetPaused(false);
   }
   if(scenario=="BurnDeath" && !c.Model.Enemies[1].Alive)
   {
    Check((int)Read(c.Stage,"attacker")==-1,"a dead enemy must not cause an extra player counter swing");
    if(!burn && Has("Flame")){burn=true;await Photo("BurnFinisher");c.SetPaused(false);}
   }
   await Task.Delay(8);
  }
  Check(c.Model.Phase==BattlePhase.Choose && c.Model.Turn==1,"enemy playback must return to the next actual player turn");
  if(scenario.StartsWith("Defense"))Check(block && parry && counter && c.Model.Painters.All(p=>p.Health==24),"block, parry and player counter must all play without HP loss");
  else if(scenario=="BurnDeath")Check(burn && Died(c.Model.Enemies[1]) && !Enemies()[1].gameObject.activeSelf,"burn finishing hit plays fire then death without phantom counter");
  else Check(shield,"shield contact must have been observed");
  cases.Add(scenario+" actual Controller enemy playback");
 }
 foreach(var map in Expeditions.Maps)
 {
  await Fresh(map.Id,2);await Photo("Region-"+map.Id);
  var labels=(TMP_Text[])Read(h,"statusLabels");
  foreach(var text in labels)if(text.gameObject.activeInHierarchy){text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Regional telegraph clips: "+map.Name);}
  var shown=labels.Where(t=>t.gameObject.activeInHierarchy && !string.IsNullOrEmpty(t.text)).ToArray();
  for(int i=0;i<shown.Length;i++)for(int j=i+1;j<shown.Length;j++)
  {
   Rect Bounds(TMP_Text text){var b=text.textBounds;var min=text.rectTransform.TransformPoint(b.min);var max=text.rectTransform.TransformPoint(b.max);return Rect.MinMaxRect(min.x,min.y,max.x,max.y);}
   Check(!Bounds(shown[i]).Overlaps(Bounds(shown[j])),"Adjacent regional telegraphs must not overlap");
  }
  c.SetPaused(false);cases.Add(map.Name+" three-enemy telegraph layout");
 }
 return new{result="PASS: delivered hits, lethal bursts/deaths, riposte, defense and regional HUD",checks,cameraChecks,cases};
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/DirectContact/CameraPlaybackTrace.csv",cameraRows);c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=wasEnabled;c.SetPaused(true);}

