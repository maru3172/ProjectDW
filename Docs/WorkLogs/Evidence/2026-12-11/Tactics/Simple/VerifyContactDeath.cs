using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
CombatController c=null;BattleHud h=null;double startup=UnityEditor.EditorApplication.timeSinceStartup+18;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()))
{var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(f && !c)f.EnterBattle();if(UnityEditor.EditorApplication.timeSinceStartup>startup)throw new Exception("Battle startup timeout");await Task.Delay(16);}
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Field(object o,string n,object v)=>o.GetType().GetField(n,flags).SetValue(o,v);
void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
void Paint(EnemyState target,IEnumerable<PaintLayer> layers)=>target.GetType().GetMethod("SetPaintLayers",flags).Invoke(target,new object[]{layers});
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
Transform[] Roots()=>((IEnumerable)Read(c.Stage,"enemyRoots")).Cast<Transform>().ToArray();
object[] Slots()=>((IEnumerable)Read(Read(c.Stage,"feedback"),"bursts")).Cast<object>().ToArray();
bool Active(object s)=>((Transform)Read(s,"Root")).gameObject.activeSelf;
bool Has(string kind)=>Slots().Any(s=>Active(s) && Read(s,"Shape").ToString()==kind);
bool Died(EnemyState e)=>((IEnumerable)Read(c.Stage,"presentedDefeats")).Cast<EnemyState>().Contains(e);
int checks=0;void Check(bool ok,string why){if(!ok)throw new Exception(why);checks++;}
async Task Until(Func<bool> test,string text){double end=UnityEditor.EditorApplication.timeSinceStartup+15;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception(text);await Task.Delay(5);}}
async Task Photo(string name)
{
 c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/Tactics/Simple/"+name+".png");await Task.Delay(140);c.SetPaused(false);
}
async Task Fresh(int round=1,int actor=0)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;Field(c,"specialAction",null);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.MistForest);c.Model.SetParty(new[]{actor,3,6,9});c.Model.GetType().GetField("<EncounterSeed>k__BackingField",flags).SetValue(c.Model,0);c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
 for(int n=1;n<round;n++){Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();}
 Set(c.Model,"Phase",BattlePhase.Choose);c.Model.SelectPainter(0);Set(c,"FocusedColor",0);Set(c,"ActivePainterIndex",-1);
 c.Stage.SetMap(MapId.MistForest);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(150);
}
bool requireImmediate=true;
void Strike(bool skill,TimingGrade grade)
{
 if(skill)c.UseSkill();else c.Proceed();Check(c.Model.Phase==BattlePhase.Timing,"timing starts");
 Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
 c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{grade});
}
var rows=new List<string>{"case,contactFrame,hp,deathAtContact,activeAtContact,bodyActive,deathFrame,delayFrames"};bool enabled=c.enabled;int immediateCount=0;
try
{
 foreach(int round in new[]{1,3})foreach(bool skill in new[]{false,true})foreach(var grade in new[]{TimingGrade.Good,TimingGrade.Perfect})
 {
  await Fresh(round);var target=c.Model.Target;Set(target,"Health",1);Set(c.Model.Painters[0],"Charge",100);Refresh();
  var body=Roots()[0];Strike(skill,grade);int contactFrame=Time.frameCount;bool immediate=Died(target);int active=(int)Read(c.Stage,"activeDefeatAnimations");bool bodyActive=body.gameObject.activeSelf;
  string name=$"R{round}-{(skill ? "Skill" : "Basic")}-{grade}";
  Check(!target.Alive,"direct damage is applied at the strike contact");Check(immediate==requireImmediate,"death registration at direct contact matches expected stage");if(immediate)immediateCount++;
  if(requireImmediate){Check(active==1 && Has("Defeat") && bodyActive,"death and last strike visible in same contact frame");Check(Has(skill ? "Skill" : "Strike"),"lethal direct strike VFX remains visible");}
  if(round==1 && grade==TimingGrade.Perfect)await Photo((requireImmediate ? "After-" : "Before-")+name+"-Contact");
  await Until(()=>Died(target),"death registration timeout");int deathFrame=immediate ? contactFrame : Time.frameCount;
  rows.Add($"{name},{contactFrame},{target.Health},{immediate},{active},{bodyActive},{deathFrame},{deathFrame-contactFrame}");
  await Until(()=>body.localScale.y<.65f,"collapse timeout");Check(Mathf.Abs(body.localScale.x-body.localScale.y)<.02f && Mathf.Abs(body.localScale.z-body.localScale.y)<.02f,"uniform collapse");
  if(round==1 && grade==TimingGrade.Perfect)await Photo((requireImmediate ? "After-" : "Before-")+name+"-Collapse");
  await Until(()=>c.Model.Phase!=BattlePhase.Resolving,"action completion timeout");
  Check(!body.gameObject.activeSelf && (int)Read(c.Stage,"activeDefeatAnimations")==0,"body stays dead and action joins death");
  Check(((IEnumerable)Read(c.Stage,"presentedDefeats")).Cast<object>().Count()==1,"one registration for one death");
 }
 foreach(bool skill in new[]{false,true})foreach(var grade in new[]{TimingGrade.Good,TimingGrade.Perfect})
 {
  await Fresh(2);var target=c.Model.Target;Set(target,"Health",500);Set(c.Model.Painters[0],"Charge",100);Refresh();Strike(skill,grade);
  Check(target.Health<500 && target.Alive && target.PaintPercent>0,"surviving direct hit applies damage and paint together");
  Check(!Died(target) && (int)Read(c.Stage,"activeDefeatAnimations")==0,"surviving enemy does not start death");
  await Until(()=>c.Model.Phase!=BattlePhase.Resolving,"surviving action completion");var body=Roots()[0];
  Check(body.gameObject.activeSelf && Mathf.Abs(body.localScale.x-1)<.02f && Mathf.Abs(body.localScale.z-1)<.02f,"survivor retains body and returns to regular scale");
 }
 return $"PASS: {checks} direct-contact death assertions; immediate {immediateCount}/8 lethal hits, minion/boss, basic/skill, Good/Perfect; four surviving contacts preserved.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/Tactics/Simple/"+(requireImmediate ? "After" : "Before")+"-Trace.csv",rows);c.SetPaused(false);c.enabled=enabled;}