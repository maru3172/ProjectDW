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
void AutoInput(){if(c.Model.Phase==BattlePhase.Resolving && c.AwaitingAttackInput && c.AttackElapsed>=c.AttackTargetSeconds+.075){double elapsed=c.AttackElapsed,target=c.AttackTargetSeconds;int part=c.AttackPart;c.Proceed();inputRows.Add($"{Time.frameCount},{part},{elapsed:R},{target:R},{((AttackBeatTiming)Read(c,"attackBeat")).Grade}");}}
void Resolve(){Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});}
async Task Photo(string name){c.Stage.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();hud.GetType().GetMethod("LateUpdate",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/TimingDefense/Body-"+name+".png");await Task.Delay(140);c.Stage.SetPaused(false);}


bool originalEnabled=c.enabled;var events=new List<string>{"case,frame,part,grade,hp,paint,dot,tipGap"};string scenario="";int observedHp=500;
Action observer=()=>{
 if(c.ActivePainterIndex<0 || c.Model.Enemies[0].Health==observedHp)return;
 observedHp=c.Model.Enemies[0].Health;
 var combo=(ComboAttackPlayback)Read(c,"activeCombo");if(combo==null)return;
 var brush=(Transform)((IList)Read(c.Stage,"brushes"))[c.ActivePainterIndex];
 var motion=c.Model.Painters[c.ActivePainterIndex].Definition.AttackMotion;
 var target=(Vector3)c.Stage.GetType().GetMethod("AttackContactPoint",flags).Invoke(c.Stage,new object[]{motion,Math.Max(0,combo.Delivered-1)});
 float dot=Vector3.Dot((brush.TransformPoint(new Vector3(.45f,1.1f,0))-brush.position).normalized,(target-brush.position).normalized);
 events.Add($"{scenario},{Time.frameCount},{combo.Delivered},{combo.LastHit.Grade},{observedHp},{c.Model.Enemies[0].PaintPercent:R},{dot:R},{Vector3.Distance(brush.TransformPoint(new Vector3(.45f,1.1f,0)),target):R}");
 Check(dot>.995f,"brush points toward actual contact on each delivered hit");
};
async Task Wait(Func<bool> predicate,string why,double seconds=14){double end=UnityEditor.EditorApplication.timeSinceStartup+seconds;while(!predicate()){if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception(why);await Task.Delay(4);}}
async Task New(int id,string name){await Fresh(id);scenario=name;observedHp=500;}
void First(){c.QuickAttack(0);Resolve();}
async Task Beat(int part){await Wait(()=>((AttackBeatTiming)Read(c,"attackBeat")).Open && c.AttackPart==part,"next beat opens");}
async Task Finish(){await Wait(()=>c.Model.Phase==BattlePhase.Choose,"combo returns choose");}
try
{
 c.Changed+=observer;
 foreach(int id in new[]{0,1,2,3,4})
 {
  await New(id,"real-first-"+id);c.enabled=true;c.QuickAttack(0);
  await Wait(()=>c.AttackElapsed>=c.AttackTargetSeconds-.050,"first timing ready");double t=c.AttackElapsed,target=c.AttackTargetSeconds;c.Proceed();
  await Wait(()=>c.Model.Phase==BattlePhase.Resolving,"first contact arrives");Check(c.Model.Enemies[0].Health<500 && c.LastJudgment=="Perfect!","first input graded at profile contact");
  while(c.Model.Phase==BattlePhase.Resolving){AutoInput();await Task.Delay(4);}
  Check(c.Model.ActionsRemaining==2,"full combo spends exactly one shared action");c.enabled=false;
 }
 await New(2,"mixed-early-late");First();Check(c.Model.Enemies[0].Health==496,"first perfect damage4");
 await Beat(1);c.Proceed();var beat=(AttackBeatTiming)Read(c,"attackBeat");Check(beat.Grade==TimingGrade.Miss,"early follow-up is Miss");
 await Wait(()=>beat.Elapsed>=beat.Target-.050,"duplicate near centre");c.Proceed();Check(beat.Grade==TimingGrade.Miss && c.Model.Enemies[0].Health==496,"duplicate cannot upgrade or apply early damage");
 await Beat(2);Check(c.Model.Enemies[0].Health==494,"early miss damages only its own fraction2");
 await Wait(()=>beat.Elapsed>=beat.Target+.150,"late good");c.Proceed();Check(beat.Grade==TimingGrade.Good,"late input grades Good");await Finish();
 Check(c.Model.Enemies[0].Health==491 && Math.Abs(c.Model.Enemies[0].PaintPercent-70.0/3)<.00001,"mixed grades deliver4+2+3 and separate paint fractions");
 await New(2,"missing-second");First();await Beat(2);Check(c.Model.Enemies[0].Health==494,"missing second input only misses second hit");await Wait(()=>beat.Elapsed>=beat.Target-.05,"third cue");c.Proceed();await Finish();Check(c.Model.Enemies[0].Health==490,"third hit still succeeds after missing second");
 await New(2,"pause-and-last-action");Field(c.Model,"actionsSpent",2);First();await Beat(1);c.SetPaused(true);double frozen=beat.Elapsed;int hp=c.Model.Enemies[0].Health;var brush0=(Transform)((IList)Read(c.Stage,"brushes"))[0];var pose=brush0.rotation;await Task.Delay(230);c.Proceed();
 Check(Math.Abs(beat.Elapsed-frozen)<.00001 && beat.Grade==null && c.Model.Enemies[0].Health==hp && brush0.rotation==pose,"pause freezes time,pose,damage and ignores input");c.SetPaused(false);Check(c.Model.ActionsRemaining==0,"last shared action has already been paid");
 while(c.Model.Phase==BattlePhase.Resolving){AutoInput();if(c.AwaitingDefenseInput)Field(c,"defenseGrade",(TimingGrade?)TimingGrade.Perfect);await Task.Delay(4);if(c.Model.Phase==BattlePhase.Enemy)break;}
 Check(events.Any(x=>x.StartsWith("pause-and-last-action,") && x.Split(',')[2]=="3"),"last-action follow-up inputs still accepted at zero AP");
 await New(2,"skill-cost");Set(c.Model.Painters[0],"Charge",100);c.QuickSkill(0);Resolve();await Beat(1);Check(c.Model.Painters[0].Charge==50,"skill pays50 once before follow-ups");
 while(c.Model.Phase==BattlePhase.Resolving){AutoInput();await Task.Delay(4);}Check(c.Model.ActionsRemaining==2 && c.Model.Painters[0].Charge==50,"multi-hit skill costs one action and50 charge");
 Check(events.Count>20,"contact observer exercised real callbacks");return $"PASS: {checks} live input edge/contact checks; five first-hit profiles,per-hit early/late/missing/duplicate input,pause,last shared action,skill cost and blade contact alignment.";
}
finally{c.Changed-=observer;System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/TimingDefense/InputEdges-Contacts.csv",events);c.StopAllCoroutines();c.Stage.StopAllCoroutines();((AttackBeatTiming)Read(c,"attackBeat")).Cancel();c.SetPaused(false);c.enabled=originalEnabled;}
