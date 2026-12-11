using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
using TMPro;
CombatController c=null;BattleHud hud=null;double startup=UnityEditor.EditorApplication.timeSinceStartup+18;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>())){var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(formation && !c)formation.EnterBattle();if(UnityEditor.EditorApplication.timeSinceStartup>startup)throw new Exception("battle startup timeout");await Task.Delay(20);}
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Field(object o,string n,object value)=>o.GetType().GetField(n,flags).SetValue(o,value);
void Set(object o,string n,object value)=>o.GetType().GetProperty(n).SetValue(o,value);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
int checks=0;void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
var trace=new List<string>{"case,frame,phase,actions,selected,health,paint"};
void Sample(string name)=>trace.Add($"{name},{Time.frameCount},{c.Model.Phase},{c.Model.ActionsRemaining},{c.Model.SelectedPainterIndex},{c.Model.Target.Health},{c.Model.Target.PaintPercent}");
async Task Until(Func<bool> test,string reason,int seconds=18){double limit=UnityEditor.EditorApplication.timeSinceStartup+seconds;while(!test()){AutoInput();if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception(reason);if(c.AwaitingDefenseInput)Field(c,"defenseGrade",(TimingGrade?)TimingGrade.Perfect);await Task.Delay(8);}}
async Task Fresh(int id=0)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();((AttackBeatTiming)Read(c,"attackBeat")).Cancel();c.SetPaused(true);c.enabled=false;Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.MistForest);c.Model.SetParty(new[]{id,(id+1)%18,(id+2)%18,(id+3)%18});c.Model.GetType().GetField("<EncounterSeed>k__BackingField",flags).SetValue(c.Model,0);c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.Choose);Set(c,"FocusedColor",-1);Set(c,"ActivePainterIndex",-1);Field(c,"specialAction",null);
 foreach(var enemy in c.Model.Enemies)Set(enemy,"Health",500);
 Field(hud,"impactAge",2f);((TMP_Text)Read(hud,"impactLabel")).gameObject.SetActive(false);c.Stage.SetMap(MapId.MistForest);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(160);
}
var inputRows=new List<string>{"frame,part,elapsed,target,grade"};
void AutoInput(){if(c.Model.Phase==BattlePhase.Resolving && c.AwaitingAttackInput && c.AttackElapsed>=c.AttackTargetSeconds-.050){double elapsed=c.AttackElapsed,target=c.AttackTargetSeconds;int part=c.AttackPart;c.Proceed();inputRows.Add($"{Time.frameCount},{part},{elapsed:R},{target:R},{((AttackBeatTiming)Read(c,"attackBeat")).Grade}");}}
void Resolve(){Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});}
async Task Photo(string name){c.Stage.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();hud.GetType().GetMethod("LateUpdate",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/HitTiming/Body-"+name+".png");await Task.Delay(140);c.Stage.SetPaused(false);}


bool originalEnabled=c.enabled;var rows=new List<string>{"id,skill,hit,frame,hp,paint,qx,qy,qz,qw"};var poses=new HashSet<string>();
try
{
 for(int id=0;id<18;id++)foreach(bool skill in new[]{false,true})
 {
  await Fresh(id);var model=c.Model;if(skill)Set(model.Painters[0],"Charge",100);Refresh();
  var camera=(Camera)Read(c.Stage,"stageCamera");var cameraPosition=camera.transform.position;var cameraRotation=camera.transform.rotation;float fieldOfView=camera.fieldOfView;
  var expected=model.PreviewAction(0,skill);int hits=PainterRoster.Get(id).AttackHits;var contact=new List<(int hp,double paint,int frame,Quaternion rotation)>();
  ((UnityEngine.UI.Button[])Read(hud,"partyCards"))[0].onClick.Invoke();
  ((UnityEngine.UI.Button)Read(hud,skill ? "skill" : "attack")).onClick.Invoke();Check(model.Phase==BattlePhase.Timing,"common action begins timing");
  c.Stage.PosePlayerSwing(.78,false);var brush=(Transform)((IList)Read(c.Stage,"brushes"))[0];if(!skill)poses.Add(brush.localRotation.ToString("F3"));
  if(!skill && id<3)await Photo("Windup-"+id);
  c.Stage.PosePlayerSwing(c.AttackTargetSeconds,false);
  var rig=((IList)Read(c.Stage,"painterRigs"))[0];var body=(Transform)Read(rig,"Body");var feet=(Transform[])Read(rig,"Feet");var hands=(Transform[])Read(rig,"Hands");var hero=(Transform)((IList)Read(c.Stage,"heroes"))[0];
  Check(Quaternion.Angle(body.localRotation,Quaternion.identity)>1.5f && body.localScale==Vector3.one,"body commits to the attack without squash or stretch");
  Check(Vector3.Distance(brush.localPosition,new Vector3(.32f,.55f,-.09f))>.1f,"grip travels with the attack instead of rotating in place");
  Check(Vector3.Distance(hands[0].position,brush.position)<.05f,"visible hand follows the held brush");
  Check(feet.All(f=>Mathf.Abs(hero.InverseTransformPoint(f.position).y-.05f)<.001f),"feet remain planted despite body lean and twist");
  Check(Mathf.Abs(hero.InverseTransformPoint(feet[1].position).x-hero.InverseTransformPoint(feet[0].position).x)>.50f,"stance opens to support impact");
  Resolve();contact.Add((model.Target.Health,model.Target.PaintPercent,Time.frameCount,brush.localRotation));
  double limit=UnityEditor.EditorApplication.timeSinceStartup+12;
  while(model.Phase==BattlePhase.Timing || model.Phase==BattlePhase.Resolving)
  {
   AutoInput();
   if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception("attack stalled "+id+"/"+skill);
   if(model.Target.Health!=contact[contact.Count-1].hp)contact.Add((model.Target.Health,model.Target.PaintPercent,Time.frameCount,brush.localRotation));
   await Task.Delay(5);
  }
  Check(contact.Count==hits,"actual contact count matches character profile "+id+"/"+skill+" actual="+contact.Count+" expected="+hits);
  int lastHp=500;double lastPaint=0;
  for(int hit=0;hit<contact.Count;hit++)
  {
   var value=contact[hit];Check(value.hp<lastHp && value.paint>lastPaint,"each real hit applies both HP and paint "+id+"/"+skill+" hit"+hit);
   if(hit>0){Check(value.frame>contact[hit-1].frame,"separate contacts have separate frames");Check(Quaternion.Angle(value.rotation,contact[hit-1].rotation)>15,"successive strikes finish in different directions, not the same repeated pose");}
   rows.Add($"{id},{skill},{hit+1},{value.frame},{value.hp},{value.paint:R},{value.rotation.x:R},{value.rotation.y:R},{value.rotation.z:R},{value.rotation.w:R}");lastHp=value.hp;lastPaint=value.paint;
  }
  Check(model.Enemies.Select(e=>(e.Health,e.PaintPercent,e.Stopped,e.ExposureBonus,e.DamageReduction)).SequenceEqual(expected.Enemies.Select(e=>(e.Health,e.PaintPercent,e.Stopped,e.ExposureBonus,e.DamageReduction))),"live attack preserves complete planned enemy state "+id+"/"+skill);
  Check(model.Painters.Select(p=>(p.Health,p.Shield,p.Charge)).SequenceEqual(expected.Painters.Select(p=>(p.Health,p.Shield,p.Charge))) && model.ActionsRemaining==2,"live support and skill cost apply once "+id+"/"+skill);
  Check(Mathf.Abs(body.localPosition.x)<.01f && Quaternion.Angle(body.localRotation,Quaternion.identity)<2 && body.localScale==Vector3.one,"body recovers to a normal stance after each combo");
  Check(Vector3.Distance(camera.transform.position,cameraPosition)<.00001f && Quaternion.Angle(camera.transform.rotation,cameraRotation)<.0001f && Mathf.Abs(camera.fieldOfView-fieldOfView)<.0001f,"action does not move,rotate or zoom the camera");
  var root=(Transform)((IList)Read(c.Stage,"enemyRoots"))[0];Check(Mathf.Abs(root.localScale.x-1)<.001f && Mathf.Abs(root.localScale.z-1)<.001f && Mathf.Abs(root.localScale.y-1)<.016f,"survivor is not deformed after multi-hit");
 }
 Check(poses.Count>=5,"at least five visible windup poses exist, actual="+poses.Count);
 foreach(int health in new[]{1,5,9})
 {
  await Fresh(2);var victim=c.Model.Target;Set(victim,"Health",health);c.QuickAttack(0);Resolve();int contacts=1,last=victim.Health;bool deathChecked=false;
  while(c.Model.Phase==BattlePhase.Resolving)
  {
   AutoInput();
   if(victim.Health!=last){contacts++;last=victim.Health;}
   if(last==0 && !deathChecked){Check(((IEnumerable)Read(c.Stage,"presentedDefeats")).Cast<EnemyState>().Contains(victim),"death starts in the same observed zero-HP frame");deathChecked=true;}
   await Task.Delay(5);
  }
  Check(contacts==(health+3)/4 && !victim.Alive,"remaining hits are skipped after early death");
 }
 await Fresh(2);c.Model.Target.GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.Target,new object[]{new[]{new PaintLayer(Pigment.Blue,90)}});c.QuickAttack(0);Resolve();
 Check(c.Model.Target.Health==496 && c.Model.Target.PaintPercent==100 && c.Stage.TryGetStackPreview(0,out _,out float full) && full>=.99f,"first hit that reaches threshold shows full100 before effects");
 var direct=new HashSet<int>{496};bool seenBurst=false;double end=UnityEditor.EditorApplication.timeSinceStartup+12;
 while(c.Model.Phase==BattlePhase.Resolving)
 {
  AutoInput();
  int hp=c.Model.Target.Health;if(hp>=488)direct.Add(hp);else{seenBurst=true;Check(direct.Contains(496)&&direct.Contains(492)&&direct.Contains(488),"all three direct hits arrive before the colour reaction");break;}
  if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception("100-percent reaction timeout");await Task.Delay(5);
 }
 Check(seenBurst,"colour burst still follows completed combo");await Until(()=>c.Model.Phase==BattlePhase.Choose,"reaction completes");
 await Fresh(0);int visible=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Count(b=>b.gameObject.activeInHierarchy && b.image && b.image.color.a>.1f);
 Check(visible==7 && !GameObject.Find("Change brush") && !GameObject.Find("Brush sketch"),"unique attacks use four cards and only attack/skill/end-turn");
 await Photo("Final-CommonActions");
 return $"PASS: {checks} live character attack checks; all18 basic/skills, body weight/arms/grip/planted feet/recovery/stable camera,1/2/3 real contacts, five windups, per-hit queued Perfect input,same-frame HP/paint, conserved totals/support, early death cancellation,100-before-burst and seven visible controls.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/HitTiming/AllCharacter-Inputs.csv",inputRows);System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/HitTiming/Body-ContactTrace.csv",rows);c.Stage.SetPaused(false);c.SetPaused(false);c.enabled=originalEnabled;}
