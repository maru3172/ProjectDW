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
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/PainFeedback/AspectPreserved/"+name+".png");await Task.Delay(90);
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
 int frame=Time.frameCount;await Task.Delay(100);Check(Time.frameCount>frame,"Play advances frames");
 var evidence=new System.Collections.Generic.List<string>();
 foreach(var grade in new[]{TimingGrade.Good,TimingGrade.Perfect})
 {
  await Fresh(MapId.MistForest);var target=c.Model.Enemies[0];int hp=target.Health;var art=Enemies()[0].Find("Encounter appearance");
  var eye=art.GetComponentsInChildren<Transform>().First(t=>t.name=="Creature eye");var original=eye.localScale;
  c.Proceed();Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{grade});
  Check(target.Health==hp,"HP must wait for contact");await Until(()=>target.Health<hp,"contact missing");c.SetPaused(true);
  Check(art.Find("Hurt expression").gameObject.activeSelf,"actual contact opens the pain mouth");Check(eye.localScale.y<original.y*.6f,"actual contact winces eyes");
  var text=(TMP_Text)Read(h,"impactLabel");text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Perfect damage fits");
  Check(text.text.Contains("Perfect!")==(grade==TimingGrade.Perfect),"only max timing says Perfect!");Check(!text.text.Contains("크리티컬"),"old critical wording removed");
  if(grade==TimingGrade.Perfect)Check(c.LastJudgment.Contains("Perfect!"),"judgment says Perfect!");
  await Photo("Pain-"+grade);c.SetPaused(false);await Until(()=>c.Model.Phase==BattlePhase.Choose,"attack completion missing");
  Check(!art.Find("Hurt expression").gameObject.activeSelf && Vector3.Distance(eye.localScale,original)<.0001f,"expression restores after hurt");evidence.Add(grade+" actual contact, wincing, mouth, label and restore");
 }
 await Fresh(MapId.MistForest);var chainTarget=c.Model.Enemies[0];Set(chainTarget,"Health",500);
 chainTarget.GetType().GetMethod("SetPaintLayers",flags).Invoke(chainTarget,new object[]{new[]{new PaintLayer(Pigment.Blue,40),new PaintLayer(Pigment.Red,10),new PaintLayer(Pigment.White,40)}});
 int expected=c.Model.PreviewReactions().Count;Check(expected==3,"fixture previews three color reactions");Refresh();
 var chainArt=Enemies()[0].Find("Encounter appearance");var chainEye=chainArt.GetComponentsInChildren<Transform>().First(t=>t.name=="Creature eye");var eyeBase=chainEye.localScale;
 c.Proceed();Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Good});
 int lastHP=500,hits=0;bool full=false;double end=UnityEditor.EditorApplication.timeSinceStartup+20;
 while(c.Model.Phase==BattlePhase.Resolving)
 {
  if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception("chain timeout");
  if(c.Stage.TryGetStackPreview(0,out _,out float fill) && fill>=.999f)full=true;
  if(chainTarget.Health<lastHP)
  {
   Check(full,"100 percent was shown before effect damage");lastHP=chainTarget.Health;hits++;c.SetPaused(true);
   var fb=Read(c.Stage,"feedback");var recoil=((Array)Read(fb,"recoils")).Cast<object>().First(r=>Read(r,"Target") is Transform t && t==chainArt);
   Check((float)Read(recoil,"Age")<.065f,"every effect restarts hurt age at contact");Check(Read(recoil,"Motion").ToString()=="Critical","every effect gets strong hurt");
   Check(chainArt.Find("Hurt expression").gameObject.activeSelf && chainEye.localScale.y<eyeBase.y*.6f,"every effect visibly hurts and winces");
   Check(!h.GetComponentsInChildren<TMP_Text>(true).Any(t=>t.gameObject.activeInHierarchy && (t.text.Contains("Perfect!") || t.text.Contains("크리티컬"))),"strong effect hurt adds no max timing wording");
   Check(Has("Passive"),"each actual Ember reaction gets its passive paint seal");var proc=((TMP_Text[])Read(h,"passiveLabels"))[0];proc.ForceMeshUpdate();Check(proc.gameObject.activeSelf && proc.text=="패시브" && !proc.isTextOverflowing,"passive uses one short readable word");Check(!((TMP_Text)Read(h,"impactLabel")).text.Contains("패시브"),"target damage has no long passive explanation");
   var pose=chainArt.localPosition;await Task.Delay(80);Check(Vector3.Distance(pose,chainArt.localPosition)<.0001f,"pause freezes hurt");
   await Photo("Pain-Chain-"+hits);c.SetPaused(false);
  }
  await Task.Delay(6);
 }
 Check(hits==expected && chainTarget.Alive,"all three living-target reactions each hurt once");
 await Task.Delay(450);Check(!chainArt.Find("Hurt expression").gameObject.activeSelf && Vector3.Distance(chainEye.localScale,eyeBase)<.0001f,"last effect restores expression");evidence.Add("three effects -> three fresh pain contacts; no Perfect label");
 c.SetPaused(true);var feedback=Read(c.Stage,"feedback");feedback.GetType().GetMethod("Clear").Invoke(feedback,null);var baseline=chainArt.localPosition;var scale=chainArt.localScale;
 var kick=feedback.GetType().GetMethod("KickAs");var motion=kick.GetParameters()[3].ParameterType;
 kick.Invoke(feedback,new object[]{chainArt,1.8f,1f,Enum.Parse(motion,"Critical")});for(int i=0;i<3;i++)feedback.GetType().GetMethod("Tick").Invoke(feedback,new object[]{.05f});
 kick.Invoke(feedback,new object[]{chainArt,1.8f,1f,Enum.Parse(motion,"Critical")});
 var active=((Array)Read(feedback,"recoils")).Cast<object>().First(r=>Read(r,"Target") is Transform t && t==chainArt);
 Check(Vector3.Distance(chainArt.localScale,scale)<.0001f,"strong repeated hurt preserves body proportions");await Photo("Pain-Silhouette");
 Check((float)Read(active,"Age")==0,"overlapping hits reset hurt immediately");Check(Vector3.Distance((Vector3)Read(active,"Position"),baseline)<.0001f,"overlapping hit does not capture a bent baseline");
 for(int i=0;i<8;i++)feedback.GetType().GetMethod("Tick").Invoke(feedback,new object[]{.05f});
 Check(Vector3.Distance(chainArt.localPosition,baseline)<.0001f && Vector3.Distance(chainArt.localScale,scale)<.0001f,"rapid hit restores body without drift");
 foreach(string profile in new[]{"Block","Parry"}){kick.Invoke(feedback,new object[]{chainArt,.7f,1f,Enum.Parse(motion,profile)});Check(!chainArt.Find("Hurt expression").gameObject.activeSelf,"successful defense has no hurt face");feedback.GetType().GetMethod("Clear").Invoke(feedback,null);}
 await Fresh(MapId.MistForest,3);c.SetPaused(true);var boss=(Transform)Read(c.Stage,"bossBody");Check(boss.Find("Hurt expression"),"boss gets hurt expression");feedback=Read(c.Stage,"feedback");feedback.GetType().GetMethod("Kick").Invoke(feedback,new object[]{boss,1.2f,1f});Check(boss.Find("Hurt expression").gameObject.activeSelf,"boss winces on delivered hit");await Photo("Pain-Boss");feedback.GetType().GetMethod("Clear").Invoke(feedback,null);
 var heroes=((IEnumerable)Read(c.Stage,"heroes")).Cast<Transform>().ToArray();var painter=heroes[0].GetChild(1);c.Stage.ShowReceivedHit(0,4,TimingGrade.Miss,false);Check(painter.Find("Hurt expression").gameObject.activeSelf,"damaged ally also hurts");await Photo("Pain-Ally");feedback.GetType().GetMethod("Clear").Invoke(feedback,null);Check(!painter.Find("Hurt expression").gameObject.activeSelf,"clear restores ally face");
 await Fresh(MapId.MistForest);c.SetPaused(true);
 foreach(var label in (TMP_Text[])Read(h,"passiveLabels"))label.gameObject.SetActive(false);
 Set(c.Model,"Phase",BattlePhase.Setup);Check(c.Model.SetParty(new[]{15,3,6,9}),"Canopy test party is accepted in Setup");Set(c.Model,"Phase",BattlePhase.Choose);c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);c.Model.SelectPainter(0);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);
 var wardTarget=c.Model.Enemies[0];wardTarget.GetType().GetMethod("SetPaintLayers",flags).Invoke(wardTarget,new object[]{new[]{new PaintLayer(Pigment.Green,10)}});Refresh();c.SetPaused(false);
 c.Proceed();Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Good});
 Check(c.Model.Painters.All(p=>p.Shield==0),"normal accumulation passive shield waits for its own contact");await Until(()=>c.Model.Painters[0].Shield>0,"Canopy contact missing");c.SetPaused(true);
 Check(c.Model.Painters.All(p=>p.Shield==1),"Canopy applies shield one to every living painter at contact");
 Check(!Has("Charge") && !((TMP_Text[])Read(h,"allyEffectLabels"))[0].text.Contains("충전"),"ordinary passive adds no new charge animation or text");Check(c.Model.Painters[0].Charge==10,"ordinary Good charge amount remains ten");Check(Has("Passive") && Has("Ward"),"normal accumulation passive shows a gold seal and actual shield VFX");
 var ff=Read(c.Stage,"feedback");var seal=Slots().First(s=>Active(s) && Shape(s)=="Passive");var sealRoot=(Transform)Read(seal,"Root");var follow=(Transform)Read(seal,"Follow");var saved=follow.position;var old=sealRoot.position;
 follow.position+=Vector3.right*.2f;ff.GetType().GetMethod("Tick").Invoke(ff,new object[]{0f});Check(Vector3.Distance(sealRoot.position-old,Vector3.right*.2f)<.001f,"passive seal follows the returning actor");follow.position=saved;ff.GetType().GetMethod("Tick").Invoke(ff,new object[]{0f});
 ff.GetType().GetMethod("Tick").Invoke(ff,new object[]{.04f});ff.GetType().GetMethod("Tick").Invoke(ff,new object[]{.04f});await Photo("Passive-CanopyContact");c.SetPaused(false);await Until(()=>c.Model.Phase==BattlePhase.Choose,"Canopy return missing");await Task.Delay(800);
 Check(!Has("Passive") && !((TMP_Text[])Read(h,"passiveLabels"))[0].gameObject.activeSelf,"passive seal and short label expire");
 await Fresh(MapId.MistForest);foreach(var label in (TMP_Text[])Read(h,"passiveLabels"))label.gameObject.SetActive(false);var noProc=c.Model.Enemies[0];int noProcHP=noProc.Health;
 c.Proceed();Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Good});await Until(()=>noProc.Health<noProcHP,"ordinary contact missing");c.SetPaused(true);
 Check(!Has("Passive") && !((TMP_Text[])Read(h,"passiveLabels"))[0].gameObject.activeSelf,"untriggered passive creates no seal or label");
 return new{result="PASS: proportion-preserving pain, Perfect, each chain rehit, passive seal and delivered shield",checks,hits,evidence};
}
finally{c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=wasEnabled;c.SetPaused(true);}