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
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/DirectContact/"+name+".png");await Task.Delay(140);c.SetPaused(false);
}
async Task Fresh(int round=1,int actor=0)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;Field(c,"specialAction",null);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.MistForest);c.Model.SetParty(new[]{actor,3,6,9});c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
 for(int n=1;n<round;n++){Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();}
 Set(c.Model,"Phase",BattlePhase.Choose);c.Model.SelectPainter(0);Set(c,"FocusedColor",0);Set(c,"ActivePainterIndex",-1);
 c.Stage.SetMap(MapId.MistForest);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(150);
}
void Resolve(bool skill=false)
{
 if(skill)c.UseSkill();else c.Proceed();Check(c.Model.Phase==BattlePhase.Timing,"timing starts");Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
 c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});
}
var rows=new List<string>{"case,frame,hp,deathRegistered,activeDeaths,bodyActive,bodyScale,burstVisible,defeatVisible"};bool enabled=c.enabled;
try
{
 foreach(int round in new[]{1,3})
 {
  await Fresh(round);var target=c.Model.Target;Paint(target,new[]{new PaintLayer(Pigment.Red,70)});
  var planned=new CombatModel();planned.SetParty(new[]{0,3,6,9});planned.StartBattle();
  for(int n=1;n<round;n++){Set(planned,"Phase",BattlePhase.RoundCleared);planned.AdvanceRound();}
  Set(planned.Target,"Health",500);Paint(planned.Target,new[]{new PaintLayer(Pigment.Red,70)});planned.SelectPainter(0);Check(planned.BeginTiming(),"plan lethal contact");Check(planned.TryResolve(TimingGrade.Perfect,out var plan),"resolve lethal plan");
  int health=plan.Contact.Result.Outgoing+1;Set(target,"Health",health);Refresh();Resolve();Check(target.Health==1 && !Died(target),"basic contact leaves one HP before color burst");
  await Until(()=>!target.Alive,"lethal color lands");var body=Roots()[0];bool burst=Slots().Any(s=>Active(s) && (bool)Read(s,"HasMix"));
  rows.Add($"R{round},{Time.frameCount},{target.Health},{Died(target)},{Read(c.Stage,"activeDefeatAnimations")},{body.gameObject.activeSelf},{body.localScale.y:R},{burst},{Has("Defeat")}");
  Check(Died(target) && (int)Read(c.Stage,"activeDefeatAnimations")==1,"death starts with the same lethal effect impact");
  Check(burst && Has("Defeat") && body.gameObject.activeSelf,"color explosion and death are visible together");await Photo("Simultaneous-R"+round+"-Impact");
  await Until(()=>body.localScale.y<.65f,"body collapses while effect continues");Check(body.localScale.x<.7f && body.localScale.z<.7f && Mathf.Abs(body.localScale.x-body.localScale.y)<.02f,"death scales uniformly without flattening the character");
  await Photo("Simultaneous-R"+round+"-Collapse");await Until(()=>c.Model.Phase!=BattlePhase.Resolving,"last effect completes");
  Check(!body.gameObject.activeSelf && (int)Read(c.Stage,"activeDefeatAnimations")==0,"action waits for the started death and does not restore the body");
  Check(((IEnumerable)Read(c.Stage,"presentedDefeats")).Cast<object>().Count()==1,"one lethal target has one death registration");
 }
 await Fresh(2,1);Set(c.Model.Painters[0],"Charge",100);Set(c.Model.Target,"Health",500);Set(c.Model.Enemies[1],"Health",1);Set(c.Model.Enemies[2],"Health",500);Refresh();Resolve(true);
 var neighbor=c.Model.Enemies[1];var neighborBody=Roots()[1];Check(!neighbor.Alive && Died(neighbor),"an ordinary lethal area coat starts death at the skill contact");
 Check(Has("Coat") && Has("Defeat") && neighborBody.gameObject.activeSelf,"area splatter and death share their contact");await Photo("Simultaneous-Area-Impact");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"area skill completes");Check(!neighborBody.gameObject.activeSelf && (int)Read(c.Stage,"activeDefeatAnimations")==0,"area death completes once without leaving a join pending");
 return $"PASS: {checks} simultaneous defeat assertions; minion/boss color burst and lethal area coat start death at impact, preserve final burst, uniform collapse, one death, joined completion.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/DirectContact/SimultaneousDeathTrace.csv",rows);c.SetPaused(false);c.enabled=enabled;}
