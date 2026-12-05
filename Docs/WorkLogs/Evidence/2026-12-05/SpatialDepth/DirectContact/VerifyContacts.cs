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
CombatController c=null;BattleHud h=null;
double startup=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()))
{
 var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(f && !c)f.EnterBattle();
 if(UnityEditor.EditorApplication.timeSinceStartup>startup)throw new Exception("Battle startup timeout");await Task.Delay(12);
}
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Field(object o,string n,object v)=>o.GetType().GetField(n,flags).SetValue(o,v);
void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
int checks=0;var trace=new List<string>{"case,frame,health,paint,hidden,preview,fill,popup"};
void Check(bool ok,string reason){if(!ok)throw new Exception(reason);checks++;}
TMP_Text Popup()=>(TMP_Text)Read(h,"impactLabel");
RectTransform Badge()=>((RectTransform[])Read(h,"stackBadges"))[0];
void Sample(string name)
{
 bool preview=c.Stage.TryGetStackPreview(0,out var reaction,out float fill);
 trace.Add($"{name},{Time.frameCount},{c.Model.Target.Health},{c.Model.Target.PaintPercent},{c.Stage.IsStackHidden(0)},{preview},{fill:R},\"{Popup().text.Replace("\n"," / ")}\"");
}
async Task Until(Func<bool> test,string text,double timeout=12)
{double end=UnityEditor.EditorApplication.timeSinceStartup+timeout;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception(text);await Task.Delay(5);}}
async Task Photo(string name)
{
 c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);
 Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/DirectContact/"+name+".png");await Task.Delay(90);c.SetPaused(false);
}
async Task Fresh(double paint,int health=500,int painter=0)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;
 Field(c,"specialAction",null);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.MistForest);c.Model.SetParty(new[]{painter,3,6,9});
 c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.Choose);c.Model.SelectPainter(0);
 Set(c,"FocusedColor",0);Set(c,"ActivePainterIndex",-1);Set(c.Model.Painters[0],"Charge",100);
 Set(c.Model.Target,"Health",health);
 c.Model.Target.GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.Target,new object[]{paint>0 ? new[]{new PaintLayer(Pigment.Red,paint)} : Array.Empty<PaintLayer>()});
 c.Stage.SetMap(MapId.MistForest);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);
 c.SetPaused(false);Refresh();await Task.Delay(160);
}
void Resolve(bool skill,TimingGrade grade)
{
 if(skill)c.UseSkill();else c.Proceed();Check(c.Model.Phase==BattlePhase.Timing,"timing starts");
 Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
 c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{grade});
}
bool enabled=c.enabled;
try
{
 int frame=Time.frameCount;await Task.Delay(100);Check(Time.frameCount>frame,"live frames advance");
 foreach(bool skill in new[]{false,true})foreach(var grade in new[]{TimingGrade.Good,TimingGrade.Perfect})
 {
  await Fresh(70);string name=(skill ? "Skill" : "Basic")+grade;int damage=skill ? (grade==TimingGrade.Perfect ? 24 : 21) : (grade==TimingGrade.Perfect ? 12 : 9);
  Sample(name+"-BeforeResolve");Resolve(skill,grade);Check(c.Model.Target.Health==500-damage && c.Model.Target.PaintPercent==(skill ? 115 : 100),"normal and skill both apply HP and paint immediately at brush contact");
  await Until(()=>c.Model.Target.Health<500,"wait actual contact");Sample(name+"-Contact");
  Check(c.Model.Target.Health==500-damage,"base attack or skill gets independent damage");
  Check(c.Model.Target.PaintPercent==(skill ? 115 : 100),"damage and paint are delivered together");
  Check(!c.Stage.IsStackHidden(0) && Badge().gameObject.activeSelf,"contact keeps stack gauge visible");
  Check(c.Stage.TryGetStackPreview(0,out _,out float firstFill) && firstFill>.70f,"gauge visibly advances in the damage callback itself");
  Check(Popup().text.Contains(damage+" 피해"),"contact damage number is visible");
  Check(!skill || Popup().text.Contains("스킬 효과 · "+c.Model.Painters[0].Definition.SkillName),"skill effect and name are visible");
  Check(!skill || !Popup().text.Contains("Perfect!"),"skill popup is not Perfect");
  await Photo(name+"-Contact");
  await Until(()=>c.Stage.TryGetStackPreview(0,out var r,out float fill) && fill>=1,"100 percent must be visible before burst");
  Check(c.Model.Target.Health==500-damage,"full gauge precedes reaction damage");Sample(name+"-Full");await Photo(name+"-Full");
  await Until(()=>c.Model.Target.Health<500-damage,"wait color burst");Sample(name+"-Burst");
  Check(c.Model.Target.Health==500-damage-20,"color burst adds its damage once");
  Check(!Popup().text.Contains("Perfect!") && !c.LastJudgment.Contains("Perfect!"),"color burst has no Perfect text");
  Check(c.Stage.IsStackHidden(0),"only saturated color burst hides stack");await Photo(name+"-Burst");
  await Until(()=>c.Model.Phase==BattlePhase.Choose,"action completes");
  Check(!c.Stage.IsStackHidden(0) && c.Model.Target.PaintPercent==(skill ? 15 : 0),"only surviving overflow is restored");
  Check(Badge().gameObject.activeSelf==skill,"empty gauge stays hidden; overflow remains");
 }
 await Fresh(0);Resolve(true,TimingGrade.Perfect);await Until(()=>c.Model.Target.Health<500,"unsaturated skill impact");Sample("Skill-Under100");
 Check(c.Model.Target.Health==476 && c.Model.Target.PaintPercent==45,"unsaturated skill damage and paint coincide");
 Check(((UnityEngine.UI.Image[])Read(h,"paintFills"))[0].rectTransform.anchorMax.x>0,"unsaturated skill gauge visibly starts filling with damage");
 Check(!c.Stage.IsStackHidden(0) && Badge().gameObject.activeSelf,"skill alone never hides gauge");await Photo("Skill-Under100");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"unsaturated skill completes");Check(c.Model.Target.Health==476 && c.Model.Target.PaintPercent==45,"no extra color burst below100");
 foreach(int id in new[]{1,4})
 {
  await Fresh(70,500,id);
  var planned=new CombatModel();planned.SetParty(new[]{id,3,6,9});planned.StartBattle();Set(planned.Target,"Health",500);Set(planned.Painters[0],"Charge",100);
  planned.Target.GetType().GetMethod("SetPaintLayers",flags).Invoke(planned.Target,new object[]{new[]{new PaintLayer(Pigment.Red,70)}});
  planned.SelectPainter(0);Check(planned.BeginTiming(true),"plan special skill");Check(planned.TryResolve(TimingGrade.Perfect,out var plan,AttackSource.Skill),"special skill plan resolves");
  Resolve(true,TimingGrade.Perfect);Check(c.Model.Target.Health==500-plan.Contact.Result.Outgoing,"area/support skill damage is immediate at brush contact");
  foreach(var splash in plan.Contact.Result.Splashes)if(splash.Reaction==null)Check(c.Model.Enemies[splash.TargetIndex].Health==c.Model.Enemies[splash.TargetIndex].MaxHealth-splash.Damage,"ordinary area skill recipients take damage at the same contact");
  await Until(()=>c.Model.Phase==BattlePhase.Choose,"special skill and color finish");
  Check(c.Model.Enemies.Select(e=>e.Health).SequenceEqual(planned.Enemies.Select(e=>e.Health)),"area/support skill plus color has exact planned final damage");
  Check(c.Model.Enemies.Select(e=>e.PaintPercent).SequenceEqual(planned.Enemies.Select(e=>e.PaintPercent)),"area/support skill preserves exact paint overflow");
  Check(c.Model.Painters.Select(p=>p.Shield).SequenceEqual(planned.Painters.Select(p=>p.Shield)),"contact support and later color support apply once each");
 }
 foreach(int hp in new[]{1,13})
 {
  await Fresh(70,hp);Resolve(false,TimingGrade.Perfect);await Until(()=>c.Model.Target.Health<hp,"lethal case contact");Sample("Lethal"+hp);
  if(hp==1)Check(!c.Stage.TryGetStackPreview(0,out var r,out float fill),"fatal basic does not start full-gauge reaction");
  else {Check(c.Model.Target.Health==1 && c.Model.Target.PaintPercent==100,"lethal color case still deals basic first");await Until(()=>!c.Model.Target.Alive,"last color burst kills");Check(!Popup().text.Contains("Perfect!"),"lethal color burst has no Perfect");}
  await Until(()=>c.Model.Phase==BattlePhase.Choose,"lethal presentation completes");Check(!c.Model.Target.Alive || c.Model.TargetIndex!=0,"lethal chain stops and retargets");
 }
 return $"PASS: {checks} live contact assertions; basic/skill Good and Perfect, simultaneous HP/paint, full100 before color, separate damage, skill label/numbers, gauge persistence, overflow and lethal termination.";
}
finally
{
 System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/DirectContact/ContactTrace.csv",trace);
 c.SetPaused(false);c.enabled=enabled;
}
