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
 int frame=Time.frameCount;await Task.Delay(100);Check(Time.frameCount>frame,"live frames advance");
 var cases=new System.Collections.Generic.List<string>();
 foreach(string mode in new[]{"ForestPlain","ForestMixed","SnowPlain"})
 {
  var map=mode=="SnowPlain" ? MapId.Snowfield : MapId.MistForest;await Fresh(map,2);c.SetPaused(true);
  foreach(var foe in c.Model.Enemies)Set(foe,"Health",500);
  c.Model.Enemies[0].GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.Enemies[0],new object[]{new[]{new PaintLayer(Pigment.Red,70)}});
  if(mode=="ForestMixed")c.Model.Enemies[1].GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.Enemies[1],new object[]{new[]{new PaintLayer(Pigment.Blue,40),new PaintLayer(Pigment.White,45),new PaintLayer(Pigment.Red,5)}});
  int[] hp=c.Model.Enemies.Select(e=>e.Health).ToArray();Refresh();c.SetPaused(false);
  c.Proceed();Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Good});
  await Until(()=>Has("Spread"),"source pop missing");c.SetPaused(true);
  Check(c.Model.Enemies[1].Health==hp[1] && c.Model.Enemies[2].Health==hp[2],"secondary HP waits during outbound paint flight");
  Check(c.Model.Enemies[2].PaintPercent==0,"secondary paint waits during flight");
  Check(((LineRenderer)Read(c.Stage,"stroke")).positionCount==0,"spread is a liquid fan without a connector line");
  var drops=((IEnumerable)Read(c.Stage,"droplets")).Cast<Transform>().ToArray();Check(drops.Count(d=>d.gameObject.activeSelf)==12,"fixed twelve liquid droplets fan toward both neighbors");
  await Photo(mode+"-Launch");c.SetPaused(false);await Task.Delay(65);c.SetPaused(true);
  var positions=drops.Where(d=>d.gameObject.activeSelf).Select(d=>d.position).ToArray();Check(positions.Length>0 && positions.Select(p=>p.x).Distinct().Count()>1,"paint separates into a broad moving fan");await Photo(mode+"-Flight");c.SetPaused(false);
  var waves=new System.Collections.Generic.HashSet<int>();var coats=new System.Collections.Generic.HashSet<int>();int firstHits=0,lastFirstHP=hp[1];bool sawFull=false,coatBeforeReaction=false,hitPhoto=false;double limit=UnityEditor.EditorApplication.timeSinceStartup+20;
  while(c.Model.Phase==BattlePhase.Resolving)
  {
   if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception("spread playback timeout "+mode);
   foreach(var slot in Slots().Where(Active))
   {
    if(Shape(slot)=="Spread")waves.Add((int)Read(slot,"Seed"));
    if(Shape(slot)=="Coat")
    {
     coats.Add((int)Read(slot,"Seed"));
     if(mode=="ForestMixed" && c.Model.Enemies[1].Health==hp[1])coatBeforeReaction=true;
    }
   }
   if(c.Stage.TryGetStackPreview(1,out _,out float fill) && fill>=.999f)sawFull=true;
   if(c.Model.Enemies[1].Health<lastFirstHP){firstHits++;lastFirstHP=c.Model.Enemies[1].Health;if(mode=="ForestMixed")Check(sawFull,"secondary reaction sees 100 percent before its own damage");}
   if(!hitPhoto && c.Model.Enemies[2].Health<hp[2]){hitPhoto=true;Check(c.Model.Enemies[2].PaintPercent==15,"splash paints exactly fifteen percent at its own arrival");if(map==MapId.Snowfield)Check(c.Model.Enemies[2].IceArmor==0,"splash armor breaks at the recipient contact");await Photo(mode+"-Coated");
    var labels=((TMP_Text[])Read(h,"spreadLabels")).Where(l=>l.gameObject.activeInHierarchy).ToArray();foreach(var label in labels){label.ForceMeshUpdate();Check(!label.isTextOverflowing,"simultaneous splash damage fits its label");}if(mode!="ForestMixed")Check(labels.All(l=>!l.text.Contains("물감 번짐")),"clear splash motion replaces repetitive spread explanation text");c.SetPaused(false);}
   await Task.Delay(5);
  }
  Check(waves.Count==1 && coats.Count==2,"one source pop coats each neighbor once even if a neighbor has several reactions");
  if(mode=="ForestMixed")Check(firstHits==2 && coatBeforeReaction && c.Model.Enemies[1].PaintPercent==5,"a coated neighbor reacts twice without a new launch and carries only overflow five");
  else Check(firstHits==1 && c.Model.Enemies[1].PaintPercent==15,"ordinary neighbor gets one delivered hit and one new paint layer");
  await Task.Delay(150);var visuals=((IEnumerable)Read(c.Stage,"paintVisuals")).Cast<object>().ToArray();
  for(int n=1;n<3;n++){var marks=((IEnumerable)Read(visuals[n],"Marks")).Cast<object>();Check(marks.Any(m=>Read(m,"Color").ToString()=="Red" && ((Transform)Read(m,"Root")).gameObject.activeSelf),"wet red stains persist on each living neighbor after the pop");}
  Check(c.Model.Phase==BattlePhase.Choose && c.Model.Painters.All(p=>p.Health==24),"spread completes without incidental enemy ripostes");await Photo(mode+"-Settled");c.SetPaused(false);cases.Add(mode);
 }
 return new{result="PASS: source pop, simultaneous fan, arrival coat/HP/paint, armor, secondary full gauge, no repeated launch and persistent stains",checks,cases};
}
finally{c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=wasEnabled;c.SetPaused(true);}