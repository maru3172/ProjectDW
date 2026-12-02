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
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/SpreadFeedback/"+name+".png");await Task.Delay(90);
}
async Task Fresh(MapId map,int round=1)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;
 Field(c,"specialAction",null);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(map);c.Model.SetParty(new[]{3,0,6,9});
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
 await Fresh(MapId.MistForest);c.SetPaused(true);var target=c.Model.Enemies[0];Set(target,"Health",500);
 target.GetType().GetMethod("SetPaintLayers",flags).Invoke(target,new object[]{new[]{new PaintLayer(Pigment.Red,40),new PaintLayer(Pigment.Blue,30)}});
 var expected=c.Model.PreviewReactions().ToArray();Check(expected.Length==2,"three arrived layers create two weighted adjacent reactions");Refresh();c.SetPaused(false);
 c.Proceed();Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Good});
 var rows=new System.Collections.Generic.List<string>{"step,base,finish,normalizedBasePercent,normalizedFinishPercent,contributionPercent,power,expectedPower,baseShare,pure"};
 int hp=500,hits=0;bool full=false;double end=UnityEditor.EditorApplication.timeSinceStartup+25;
 while(c.Model.Phase==BattlePhase.Resolving)
 {
  if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception("multicolor chain timeout");
  if(c.Stage.TryGetStackPreview(0,out _,out float fill) && fill>=.999f)full=true;
  if(target.Health<hp)
  {
   Check(full,"initial 100 percent precedes every chained effect");hp=target.Health;c.SetPaused(true);
   var slot=Slots().Where(s=>Active(s) && (bool)Read(s,"HasMix")).OrderByDescending(s=>(int)Read(s,"Seed")).First();var reaction=expected[hits];var profile=new ProjectDW.Presentation.ReactionFeedbackProfile(reaction);
   Check(Math.Abs((float)Read(slot,"Power")-profile.Scale)<.0001f,"each actual chain step uses its own composition power");
   Check(Math.Abs(reaction.ContributionPercent-(hits==0 ? 70 : 60))<.0001,"actual effects retain 40+30 and 30+30 percent of the full gauge");
   Check(Math.Abs((float)Read(slot,"BaseShare")-(float)reaction.BaseRatio)<.0001f,"each actual step retains its own adjacent pigment share");
   Check(!(bool)Read(slot,"Pure") && !(bool)Read(slot,"Critical"),"a multicolor chain does not masquerade as pure saturation or Perfect");
   var art=Enemies()[0].Find("Encounter appearance");var recoil=((Array)Read(Read(c.Stage,"feedback"),"recoils")).Cast<object>().First(r=>Read(r,"Target") is Transform t && t==art);
   Check(Read(recoil,"Motion").ToString()=="Critical" && Vector3.Distance(art.localScale,(Vector3)Read(recoil,"Scale"))<.0001f,"every scaled effect hurts strongly without deforming the character");
   Check(!((TMP_Text)Read(h,"impactLabel")).text.Contains("Perfect!"),"composition strength adds no Perfect wording");
   rows.Add(string.Join(",",hits+1,reaction.BaseColor,reaction.FinishColor,reaction.BasePercent,reaction.FinishPercent,reaction.ContributionPercent,Read(slot,"Power"),profile.Scale,Read(slot,"BaseShare"),Read(slot,"Pure")));
   hits++;await Photo("Weighted-Step-"+hits);c.SetPaused(false);
  }
  await Task.Delay(6);
 }
 Check(hits==2 && target.Alive,"both weighted effects deliver to the living target");
 Check(target.PaintLayers.Count==0 && target.PaintPercent==0,"the single full gauge is consumed without extra paint");
 System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-02/SpreadFeedback/WeightedMeasurements.csv",rows);
 return new{result="PASS: actual 70/60 percent combinations scale independently; full gauge first, no duplicated gauge or paint",checks,hits};
}
finally{c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=wasEnabled;c.SetPaused(true);}