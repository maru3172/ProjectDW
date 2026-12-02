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
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/ConcentrationFeedback/"+name+".png");await Task.Delay(90);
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
 await Fresh(MapId.MistForest);c.SetPaused(true);var fb=Read(c.Stage,"feedback");var emit=fb.GetType().GetMethod("EmitReaction");var shapeType=emit.GetParameters()[0].ParameterType;
 void Clear()=>fb.GetType().GetMethod("Clear").Invoke(fb,null);
 void Tick(){for(int n=0;n<2;n++)fb.GetType().GetMethod("Tick").Invoke(fb,new object[]{.05f});}
 object Slot()=>Slots().First(s=>Active(s) && (bool)Read(s,"HasMix"));
 var location=Enemies()[0].TransformPoint(new Vector3(0,.9f,-.6f));
 var rows=new System.Collections.Generic.List<string>{"name,base,finish,basePercent,finishPercent,damage,healing,shield,control,scale,density,depth,droplets,baseDrops,finishDrops,widthPx,heightPx,screenWidth,screenHeight"};
 string F(float x)=>x.ToString("R",System.Globalization.CultureInfo.InvariantCulture);
 int contacts=0;
 var specs=new System.Collections.Generic.List<(string name,Pigment a,double share,Pigment b)>();
 foreach(Pigment pigment in Enum.GetValues(typeof(Pigment)))specs.Add(("Pure-"+pigment,pigment,50,pigment));
 foreach(int share in new[]{10,50,90})specs.Add(("RedBlue-"+share,Pigment.Red,share,Pigment.Blue));
 foreach(int share in new[]{10,90}){specs.Add(("ShieldMix-"+share,Pigment.Yellow,share,Pigment.White));specs.Add(("HealMix-"+share,Pigment.Red,share,Pigment.White));}
 foreach(var spec in specs)
 {
  Clear();Field(fb,"serial",0);var reaction=CombatModel.EvaluateReaction(spec.a,spec.share,spec.b,100-spec.share);var p=new ProjectDW.Presentation.ReactionFeedbackProfile(reaction);
  var result=new TurnResult(reaction.Recipe,TimingGrade.Good,reaction.Damage,0,0,false,false,spec.b,0,100,AttackSource.Timed,PaintStrength.Strong,reaction,30,actorIndex:0);
  var routine=(IEnumerator)c.Stage.GetType().GetMethod("PlayReactionAccent",flags).Invoke(c.Stage,new object[]{result,location,null,(Action)(()=>contacts++),Enemies()[0]});
  Check(routine.MoveNext(),"actual stage accent starts");Tick();var slot=Slot();
  Check(Math.Abs((float)Read(slot,"Power")-p.Scale)<.0001f && (int)Read(slot,"Droplets")==p.Droplets,"actual stage uses the ratio profile");
  Check((bool)Read(slot,"Pure")==reaction.IsPure && !(bool)Read(slot,"Critical"),"pure saturation never invents a Perfect flag");
  var mesh=(Mesh)Read(slot,"Mesh");var colors=mesh.colors;int offset=colors.Length-p.Droplets*4,baseDrops=0,finishDrops=0;
  bool Same(Color x,Color y)=>Mathf.Abs(x.r-y.r)+Mathf.Abs(x.g-y.g)+Mathf.Abs(x.b-y.b)<.0001f;
  for(int i=0;i<p.Droplets;i++){var color=colors[offset+i*4];if(Same(color,(Color)Read(slot,"BaseTint")))baseDrops++;else if(Same(color,(Color)Read(slot,"FinishTint")))finishDrops++;else throw new Exception("A droplet loses its pigment ratio");}
  Check(baseDrops==(p.Pure ? p.Droplets : Mathf.RoundToInt(p.Droplets*p.BaseShare)) && baseDrops+finishDrops==p.Droplets,"rendered droplet colors match the percentage allocation");
  var root=(Transform)Read(slot,"Root");var pts=mesh.vertices.Select(v=>c.Stage.StageCamera.WorldToScreenPoint(root.TransformPoint(v))).ToArray();float width=pts.Max(v=>v.x)-pts.Min(v=>v.x),height=pts.Max(v=>v.y)-pts.Min(v=>v.y);
  rows.Add(string.Join(",",spec.name,spec.a,spec.b,spec.share,100-spec.share,reaction.Damage,reaction.Healing,reaction.Shield,reaction.PrimaryControl,F(p.Scale),F(p.Density),F(p.Depth),p.Droplets,baseDrops,finishDrops,F(width),F(height),Screen.width,Screen.height));
  await Photo(spec.name);(routine as IDisposable)?.Dispose();
 }
 Check(contacts==specs.Count,"each stage accent has exactly one contact");
 var widths=new System.Collections.Generic.List<float>();
 foreach(int share in new[]{50,90,100})
 {
  Clear();Field(fb,"serial",0);var reaction=share==100 ? CombatModel.EvaluateReaction(Pigment.Red,50,Pigment.Red,50) : CombatModel.EvaluateReaction(Pigment.Red,share,Pigment.Blue,100-share);var p=new ProjectDW.Presentation.ReactionFeedbackProfile(reaction);
  emit.Invoke(fb,new object[]{Enum.Parse(shapeType,"Blast"),location,ProjectDW.Presentation.Palette.ReactionColor(reaction),reaction,p.Scale,false});Tick();widths.Add(((Mesh)Read(Slot(),"Mesh")).bounds.size.x);
 }
 Check(widths[2]>widths[1] && widths[1]>widths[0],"same shape/seed/age: pure > dominant > balanced visible extent");
 Clear();var allyCtor=typeof(AllyImpact).GetConstructors(BindingFlags.Instance|BindingFlags.NonPublic).Single();var shieldPowers=new System.Collections.Generic.List<float>();
 foreach(int amount in new[]{2,16})
 {
  Clear();var ally=(AllyImpact)allyCtor.Invoke(new object[]{0,0,amount,0});var result=new TurnResult(null,TimingGrade.Good,0,0,0,false,false,actorIndex:0,source:AttackSource.Skill,allies:new[]{ally});c.Stage.ShowAllyEffect(result,0);
  var ward=Slots().First(s=>Active(s) && Shape(s)=="Ward");shieldPowers.Add((float)Read(ward,"Power"));Check((Color)Read(ward,"Color")==ProjectDW.Presentation.Palette.Shield,"scaled shields remain sky blue");
 }
 Check(shieldPowers[1]>shieldPowers[0],"delivered shield amount changes its splash size");
 Clear();var charge=(AllyImpact)allyCtor.Invoke(new object[]{0,0,0,20});c.Stage.ShowAllyEffect(new TurnResult(null,TimingGrade.Good,0,0,0,false,false,actorIndex:0,source:AttackSource.Skill,allies:new[]{charge}),0);
 Check(Math.Abs((float)Read(Slots().First(s=>Active(s) && Shape(s)=="Charge"),"Power")-.68f)<.0001f,"charge effect remains unchanged");
 fb.GetType().GetMethod("Emit").Invoke(fb,new object[]{Enum.Parse(shapeType,"Strike"),location,ProjectDW.Presentation.Palette.Gold,.85f});
 Check(Slots().Any(s=>Active(s) && Shape(s)=="Strike" && !(bool)Read(s,"HasMix") && !(bool)Read(s,"Pure") && (float)Read(s,"Speed")==1),"pool reuse resets reaction-only parameters");
 Check(((Transform)Read(fb,"root")).GetComponentsInChildren<MeshFilter>(true).Length==20,"ratio variations reuse the existing fixed pool");
 System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-02/ConcentrationFeedback/Measurements.csv",rows);
 return new{result="PASS: actual stage ratio profiles, rendered pigment counts, seven pure effects, bounds, support, unchanged charge and pool reset",checks,contacts,screen=new{Screen.width,Screen.height},sameShapeWidths=string.Join(",",widths.Select(F))};
}
finally{c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=wasEnabled;c.SetPaused(true);}