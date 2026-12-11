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


bool originalEnabled=c.enabled;var rows=new List<string>{"actor,skill,expected,part,elapsed,target,queued"};
try
{
 foreach(int id in new[]{0,1,2,3,4})foreach(bool skill in new[]{false,true})foreach(var grade in new[]{TimingGrade.Perfect,TimingGrade.Good})
 {
  await Fresh(id);c.enabled=true;if(skill)Set(c.Model.Painters[0],"Charge",100);var expected=c.Model.PreviewAction(0,skill,grade);Refresh();
  if(skill)c.QuickSkill(0);else c.QuickAttack(0);int inputs=0;double deadline=UnityEditor.EditorApplication.timeSinceStartup+14;
  while(c.Model.Phase==BattlePhase.Timing || c.Model.Phase==BattlePhase.Resolving)
  {
   if(c.AwaitingAttackInput && c.AttackElapsed>=c.AttackTargetSeconds+(grade==TimingGrade.Perfect ? .025 : .105))
   {
    double elapsed=c.AttackElapsed,target=c.AttackTargetSeconds;int part=c.AttackPart;bool first=c.Model.Phase==BattlePhase.Timing;c.Proceed();
    var got=first ? (TimingGrade?)Read(c,"pendingGrade") : ((AttackBeatTiming)Read(c,"attackBeat")).Grade;
    rows.Add($"{id},{skill},{grade},{part},{elapsed:R},{target:R},{got}");Check(got==grade,"actual late attack input receives intended wider grade");inputs++;
   }
   if(UnityEditor.EditorApplication.timeSinceStartup>deadline)throw new Exception("attack window stalled");await Task.Delay(4);
  }
  Check(inputs==PainterRoster.Get(id).AttackHits,"every strike takes one input");
  Check(c.Model.Enemies.Select(e=>(e.Health,e.PaintPercent)).SequenceEqual(expected.Enemies.Select(e=>(e.Health,e.PaintPercent))),"actual basic/skill damage and paint match each late grade");
  Check(c.Model.Painters.Select(p=>(p.Charge,p.Health,p.Shield)).SequenceEqual(expected.Painters.Select(p=>(p.Charge,p.Health,p.Shield))) && c.Model.ActionsRemaining==2,"late skill inputs keep charge/support and one action cost");
 }
 return $"PASS: {checks} live attack-window checks; five motions,basic/skill,late Perfect/Good,each follow-up input,exact HP/paint/support and one shared action.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/TimingDefense/AttackWindow-Inputs.csv",rows);c.StopAllCoroutines();c.Stage.StopAllCoroutines();((AttackBeatTiming)Read(c,"attackBeat")).Cancel();c.SetPaused(false);c.enabled=originalEnabled;}
