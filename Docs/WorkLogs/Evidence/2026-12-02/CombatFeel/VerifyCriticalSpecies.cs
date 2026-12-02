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
bool Has(string shape)=>Slots().Any(s=>Active(s) && Shape(s)==shape);
bool Died(EnemyState target)=>((IEnumerable)Read(c.Stage,"presentedDefeats")).Cast<EnemyState>().Contains(target);
int checks=0;var cases=new System.Collections.Generic.List<string>();
void Check(bool ok,string reason){if(!ok)throw new Exception(reason);checks++;}
async Task Until(Func<bool> test,string text,double timeout=12)
{double limit=UnityEditor.EditorApplication.timeSinceStartup+timeout;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception(text);await Task.Delay(8);}}
async Task Photo(string name)
{
 c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);
 Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/CombatFeel/"+name+".png");await Task.Delay(90);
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
 var samples=new System.Collections.Generic.List<object>();
 foreach(var grade in new[]{TimingGrade.Good,TimingGrade.Perfect})
 {
  await Fresh(MapId.MistForest);var target=c.Model.Enemies[0];int hp=target.Health;
  c.Proceed();Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
  c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{grade});
  Check(target.Health==hp,"critical damage is deferred until its own contact");
  await Until(()=>target.Health<hp,"direct contact missing");c.SetPaused(true);
  var slot=Slots().First(s=>Active(s) && Shape(s)=="Strike");
  bool crit=(bool)Read(slot,"Critical");float power=(float)Read(slot,"Power");
  var art=Enemies()[0].Find("Encounter appearance");if(!art)art=Enemies()[0].GetChild(0);
  Check(crit==(grade==TimingGrade.Perfect),"only Perfect marks the visual as critical");
  var texts=h.GetComponentsInChildren<TMP_Text>(true).Where(t=>t.gameObject.activeInHierarchy && t.text.Contains("크리티컬!")).ToArray();
  if(crit){Check(texts.Length>0,"maximum contact must say critical");foreach(var text in texts){text.ForceMeshUpdate();Check(!text.isTextOverflowing,"critical damage label must fit");}}
  samples.Add(new{grade=grade.ToString(),damage=hp-target.Health,power,crit});
  await Photo("WetCritical-"+grade);c.SetPaused(false);await Until(()=>c.Model.Phase==BattlePhase.Choose,"critical completion missing");
 }
 await Fresh(MapId.MistForest,2);c.SetPaused(true);var fb=Read(c.Stage,"feedback");var arts=Enemies()[0].GetComponentsInChildren<Transform>().First(x=>x.name.StartsWith("Creature ·")).parent;
 var kick=fb.GetType().GetMethod("KickAs");var motion=kick.GetParameters()[3].ParameterType;
 var poses=new System.Collections.Generic.List<object>();var positions=new System.Collections.Generic.List<Vector3>();
 foreach(string profile in new[]{"Hit","Critical","Counter","Block","Parry"})
 {
  fb.GetType().GetMethod("Clear").Invoke(fb,null);var start=arts.localPosition;var scale=arts.localScale;
  kick.Invoke(fb,new object[]{arts,1f,1f,Enum.Parse(motion,profile)});
  positions.Add(arts.localPosition-start);poses.Add(new{profile,position=arts.localPosition-start,scale=arts.localScale,rotation=arts.localEulerAngles.z});
  if(profile=="Block")Check(arts.localScale.y<scale.y,"block braces and compresses");
  if(profile=="Parry" || profile=="Counter")Check(arts.localScale.y>scale.y,"parry and counter spring instead of using hurt squash");
  fb.GetType().GetMethod("Tick").Invoke(fb,new object[]{0f});Check(positions.Last()==arts.localPosition-start,"pause preserves each impact pose");
  for(int n=0;n<8;n++)fb.GetType().GetMethod("Tick").Invoke(fb,new object[]{.05f});
  Check(Vector3.Distance(arts.localPosition,start)<.0001f && Vector3.Distance(arts.localScale,scale)<.0001f,"each profile restores its original art pose");
 }
 Check(positions.Distinct().Count()==5,"all five profiles have different contact motions");
 foreach(var map in Expeditions.Maps)
 {
  await Fresh(map.Id,2);var species=c.Model.Enemies.Select(e=>e.Species.ToString()).ToArray();Check(species.Distinct().Count()==3,"region has three distinct monsters");
  for(int i=0;i<3;i++)Check(Enemies()[i].GetComponentsInChildren<Transform>().Any(t=>t.name=="Creature · "+species[i]),"runtime creature matches its roster species");
  await Photo("WetSpecies-"+map.Id);c.SetPaused(false);
 }
 await Fresh(MapId.MistForest);c.SetPaused(true);var targetPaint=c.Model.Enemies[0];
 targetPaint.GetType().GetMethod("SetPaintLayers",flags).Invoke(targetPaint,new object[]{new[]{new PaintLayer(Pigment.Red,40),new PaintLayer(Pigment.Blue,20)}});
 var update=c.Stage.GetType().GetMethod("UpdatePaintVisuals",flags);
 if(update==null)throw new Exception("Paint flow update method missing");
 update.Invoke(c.Stage,new object[]{Time.unscaledTime});
 var paintVisuals=((IEnumerable)Read(c.Stage,"paintVisuals")).Cast<object>().ToArray();var marks=((IEnumerable)Read(paintVisuals[0],"Marks")).Cast<object>().ToArray();var mark=marks.First(m=>Read(m,"Color").ToString()=="Red");
 var runs=((IEnumerable)Read(mark,"Runs")).Cast<Transform>().ToArray();Field(mark,"WetAge",0f);update.Invoke(c.Stage,new object[]{Time.unscaledTime});var initial=runs[0].localPosition;
 Field(mark,"WetAge",1f);update.Invoke(c.Stage,new object[]{Time.unscaledTime});var settled=runs[0].localPosition;
 Check(settled.y<initial.y-.15f,"fresh painted pigment must run down before settling");Field(mark,"WetAge",2f);update.Invoke(c.Stage,new object[]{Time.unscaledTime});Check(Vector3.Distance(settled,runs[0].localPosition)<.001f,"paint stops running after settling");
 await Fresh(MapId.MistForest);c.SetPaused(true);var reactionTarget=c.Model.Enemies[0];
 reactionTarget.GetType().GetMethod("SetPaintLayers",flags).Invoke(reactionTarget,new object[]{new[]{new PaintLayer(Pigment.Blue,60),new PaintLayer(Pigment.Red,30)}});c.SetPaused(false);Refresh();
 c.Proceed();Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Good});
 await Until(()=>Slots().Any(s=>Active(s) && Shape(s)!="Strike"),"reaction burst contact missing");c.SetPaused(true);
 var reactionSlot=Slots().First(s=>Active(s) && Shape(s)!="Strike");var reactions=((Array)Read(Read(c.Stage,"feedback"),"recoils")).Cast<object>().Where(r=>Read(r,"Target") is Transform t && t).ToArray();
 Check(reactions.Any(r=>Read(r,"Motion").ToString()=="Critical" && (float)Read(r,"Power")>=1.8f),"a noncritical color reaction uses the large critical-like hurt motion");
 Check(!(bool)Read(reactionSlot,"Critical"),"large reaction hurt motion does not change its critical flag");
 Check(!h.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.gameObject.activeInHierarchy && t.text.Contains("크리티컬!")),"reaction hurt motion must not add a critical label");
 await Photo("WetEffect-HeavyHurt");c.SetPaused(false);await Until(()=>c.Model.Phase==BattlePhase.Choose || c.Model.Phase==BattlePhase.RoundCleared,"reaction completion missing");
 return new{result="PASS: Good/critical contacts, five motion profiles, nine regional creatures, wet flow and heavy reaction without critical label",checks,detail=string.Join("; ",samples.Select(x=>x.ToString())),poses=string.Join("; ",poses.Select(x=>x.ToString()))};
}
finally{c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=wasEnabled;c.SetPaused(true);}