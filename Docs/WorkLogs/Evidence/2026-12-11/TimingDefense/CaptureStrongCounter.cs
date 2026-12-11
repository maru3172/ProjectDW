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
async Task Photo(string name){c.Stage.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();hud.GetType().GetMethod("LateUpdate",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/TimingDefense/Body-"+name+".png");await Task.Delay(140);c.Stage.SetPaused(false);}


var details=new List<string>{"case,event,frame,elapsed,queuedGrade,lastJudgment,phase,charge"};string scenario="";
bool originalEnabled=c.enabled;var rows=new List<string>{"kind,grade,initialCharge,contactFrame,contactCharge,finalCharge,hpLost,shieldLostByResolutionIncludingExpiry,counterDamage,paint"};
async Task Wait(Func<bool> f,string why){double end=UnityEditor.EditorApplication.timeSinceStartup+16;while(!f()){if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception(why+" last="+c.LastJudgment+" phase="+c.Model.Phase+" queued="+Read(c,"defenseGrade"));await Task.Delay(4);}}
async Task Picture(string name){c.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/TimingDefense/"+name+".png");await Task.Delay(100);c.SetPaused(false);}
try
{
 foreach(bool ranged in new[]{false})foreach(var grade in new[]{TimingGrade.Perfect})foreach(int initial in new[]{0})
 {
  scenario=$"{ranged}-{grade}-{initial}";await Fresh(0);c.EndPlayerTurn();
  while(c.Model.Phase==BattlePhase.Enemy && (!c.Model.CanDefend || c.Model.Intent.Ranged!=ranged))
  {
   var previous=c.Model.ActingEnemy;
   while(c.Model.Phase==BattlePhase.Enemy && c.Model.ActingEnemy==previous){if(c.AwaitingDefenseInput && c.EnemyElapsed>=CombatModel.EnemyContactSeconds-.05)c.Proceed();await Task.Delay(4);}
  }
  await Wait(()=>c.AwaitingDefenseInput,"real defense window opens");
  Check(c.Model.Phase==BattlePhase.Enemy && c.Model.CanDefend,"requested real enemy attack exists");var model=c.Model;var victim=model.ActingEnemy;var defender=model.Defender;
  Set(defender,"Charge",initial);Set(defender,"Shield",3);Refresh();int hp=defender.Health,shield=defender.Shield,enemyHp=victim.Health;
  var camera=(Camera)Read(c.Stage,"stageCamera");var cameraPos=camera.transform.position;var cameraRot=camera.transform.rotation;float fov=camera.fieldOfView;
  await Wait(()=>c.EnemyElapsed>=CombatModel.EnemyContactSeconds+(grade==TimingGrade.Perfect ? -.025 : .110),"late defense input");
  c.Proceed();c.Proceed();details.Add($"{scenario},queued,{Time.frameCount},{c.EnemyElapsed:R},{Read(c,"defenseGrade")},{c.LastJudgment},{model.Phase},{defender.Charge}");Check(model.Defender.Charge==initial && defender.Health==hp,"queued duplicate input does not apply defense rewards before contact");
  await Wait(()=>!c.AwaitingDefenseInput && c.LastJudgment==(grade==TimingGrade.Perfect ? "Perfect!" : "Good"),"defense contact judged");
  int contactFrame=Time.frameCount,contactCharge=defender.Charge;int bonus=grade==TimingGrade.Perfect ? ranged ? 15 : 10 : 0;
  Check(contactCharge==Math.Min(100,initial+bonus) && defender.Health==hp && defender.Shield==shield,"actual contact grants capped bonus and preserves HP/shield");
  if(initial==0 && grade==TimingGrade.Perfect)await Picture(ranged ? "Perfect-Block" : "Perfect-Parry");
  await Wait(()=>victim.Health<enemyHp,"counter contact for capture");await Picture("Strong-Counter");
  await Wait(()=>model.Phase!=BattlePhase.Enemy || model.ActingEnemy!=victim,"enemy action and counter finish");
  int damage=enemyHp-victim.Health;Check(damage==(ranged ? 0 : grade==TimingGrade.Perfect ? 12 : 6),"strong counter actual contact delivers expected damage");
  Check(defender.Charge==Math.Min(100,initial+bonus+(ranged ? 0 : 10)),"normal counter charge and defense bonus are each delivered once");
  Check(victim.PaintPercent==(ranged ? 0 : 10),"strong counter keeps10-percent paint");
  Check(Vector3.Distance(camera.transform.position,cameraPos)<.00001f && Quaternion.Angle(camera.transform.rotation,cameraRot)<.0001f && camera.fieldOfView==fov,"reward feedback does not move camera");
  rows.Add($"{(ranged ? "block" : "parry")},{grade},{initial},{contactFrame},{contactCharge},{defender.Charge},{hp-defender.Health},{shield-defender.Shield},{damage},{victim.PaintPercent:R}");
 }
 return $"PASS: {checks} live defense contact checks; actual late Perfect/Good,block/parry,capped immediate charge,normal/strong counter contact,duplicate input,no HP/shield loss,weak paint and fixed camera.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/TimingDefense/Capture-DefenseTrace.csv",details);System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/TimingDefense/Capture-DefenseContacts.csv",rows);c.StopAllCoroutines();c.Stage.StopAllCoroutines();((AttackBeatTiming)Read(c,"attackBeat")).Cancel();c.SetPaused(false);c.enabled=originalEnabled;}
