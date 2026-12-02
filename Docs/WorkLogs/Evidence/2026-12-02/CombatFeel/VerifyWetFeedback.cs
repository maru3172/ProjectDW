using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
CombatController c=null; BattleHud h=null;
double startup=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
 var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(formation && !c)formation.EnterBattle();
 if(UnityEditor.EditorApplication.timeSinceStartup>startup)throw new Exception("Startup timeout");await Task.Delay(12);
}
var flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
object Read(object owner,string name)=>owner.GetType().GetField(name,flags).GetValue(owner);
void Set(object owner,string name,object value)=>owner.GetType().GetProperty(name).SetValue(owner,value);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
int checks=0;void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
async Task Until(Func<bool> test,string text,double timeout=8)
{double limit=UnityEditor.EditorApplication.timeSinceStartup+timeout;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception(text);await Task.Delay(8);}}
async Task Photo(string name)
{
 c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);
 Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/CombatFeel/Wet-"+name+".png");await Task.Delay(100);
}
int before=Time.frameCount;await Task.Delay(100);Check(Time.frameCount>before,"Play must advance frames");
bool wasEnabled=c.enabled;float timeScale=Time.timeScale;
try
{
 c.enabled=false;c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);
 Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(c.Stage.Map);c.Model.SetParty(new[]{0,3,6,9});c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.Choose);c.Model.SelectPainter(0);
 c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(100);
 var feedback=Read(c.Stage,"feedback");Check(feedback!=null,"Feedback presenter exists");
 var slots=((Array)Read(feedback,"bursts")).Cast<object>().ToArray();var ready=((Array)Read(feedback,"ready")).Cast<object>().ToArray();var spent=((Array)Read(feedback,"spent")).Cast<object>().ToArray();
 Transform Root(object slot)=>(Transform)Read(slot,"Root");
 object Active()=>slots.FirstOrDefault(s=>Root(s).gameObject.activeSelf);
 void Clear()=>feedback.GetType().GetMethod("Clear").Invoke(feedback,null);
 void Emit(string shape,Vector3 position,float power)
 {var method=feedback.GetType().GetMethod("Emit");var kind=Enum.Parse(method.GetParameters()[0].ParameterType,shape);method.Invoke(feedback,new object[]{kind,position,ProjectDW.Presentation.Palette.Gold,power});}
 var shader=Resources.Load<Shader>("CombatFeedback");Check(shader && shader.isSupported && UnityEditor.ShaderUtil.GetShaderMessages(shader).Length==0,"Feedback shader is supported without shader errors");
 Check(slots.Length==12 && ready.Length==4 && spent.Length==4,"Feedback pool has a fixed event/aura capacity");
 var measurements=new System.Collections.Generic.List<object>();var widths=new System.Collections.Generic.List<float>();
 async Task Measure(string name,IEnumerator action)
 {
  Clear();bool done=false;IEnumerator Run(){yield return action;done=true;}c.SetPaused(false);c.Stage.StartCoroutine(Run());
  await Until(()=>Active()!=null,"No impact burst for "+name);var slot=Active();await Until(()=>(float)Read(slot,"Age")>=.09f || !Root(slot).gameObject.activeSelf,"Impact did not age");
  Check(Root(slot).gameObject.activeSelf,"Burst must remain visible at capture");await Photo(name);
  var mesh=(Mesh)Read(slot,"Mesh");var points=mesh.vertices.Select(v=>c.Stage.StageCamera.WorldToScreenPoint(Root(slot).TransformPoint(v))).ToArray();
  float width=points.Max(p=>p.x)-points.Min(p=>p.x),height=points.Max(p=>p.y)-points.Min(p=>p.y);
  Check(width>15 && height>10,"Impact must be readable at the real gameplay camera");
  measurements.Add(new{name,width,height,vertices=mesh.vertexCount,shape=Read(slot,"Shape").ToString(),age=Read(slot,"Age")});widths.Add(width);
  float age=(float)Read(slot,"Age");await Task.Delay(100);Check((float)Read(slot,"Age")==age,"Pause freezes pooled feedback");
  c.SetPaused(false);await Until(()=>done && Active()==null,"Feedback failed to finish "+name);c.Stage.SetStackHidden(0,false);Refresh();
 }
 foreach(bool skill in new[]{false,true})
 {
  c.Stage.BeginPlayerSwing(Pigment.Red,c.Model.Intent,0);c.Stage.PosePlayerSwing(.9,false);
  var result=new TurnResult(null,TimingGrade.Perfect,8,0,0,false,false,Pigment.Red,0,0,skill ? AttackSource.Skill : AttackSource.Timed,PaintStrength.Strong,actorIndex:0);
  await Measure(skill ? "SkillContact" : "NormalContact",c.Stage.FinishPlayerSwing(result));
 }
 var pairs=new[]{new[]{Pigment.Red,Pigment.Red},new[]{Pigment.Red,Pigment.Yellow},new[]{Pigment.Yellow,Pigment.Blue},new[]{Pigment.Red,Pigment.Blue},new[]{Pigment.Red,Pigment.White},new[]{Pigment.Yellow,Pigment.White},new[]{Pigment.Blue,Pigment.White},new[]{Pigment.Blue,Pigment.Green},new[]{Pigment.Green,Pigment.Green},new[]{Pigment.Orange,Pigment.Orange},new[]{Pigment.Blue,Pigment.Blue}};
 var names=new[]{"Blast","Flame","Roots","Fracture","Bloom","Ward","Pierce","RootsSuppression","Drain","Scorch","Wave"};
 for(int i=0;i<pairs.Length;i++)
 {
  var reaction=CombatModel.EvaluateReaction(pairs[i][0],70,pairs[i][1],30);
  var result=new TurnResult(reaction.Recipe,TimingGrade.Perfect,18,0,0,false,false,pairs[i][1],0,100,AttackSource.Timed,PaintStrength.Strong,reaction,30,actorIndex:0);
  await Measure(names[i],c.Stage.PlayPlayerEffect(result,true,100,()=>{c.Stage.SetStackHidden(0,true);Refresh();}));
 }
 Check(widths[1]>widths[0]*1.2f && widths[2]>widths[1]*1.1f,"Normal < skill < color reaction must differ in visible projected impact width");
 Clear();c.SetPaused(false);
 var atlas=Resources.Load<Texture2D>("PaintImpactAtlas-wet-v2");Check(atlas && atlas.width==1254 && atlas.height==1254,"Generated paint atlas must be loaded at its native dimensions");
 Check(((Material)Read(feedback,"material")).mainTexture==atlas,"Pooled impact material must sample the real paint atlas");
 foreach(var amount in new[]{25,100})
 {
  foreach(var painter in c.Model.Painters)Set(painter,"Charge",amount);Refresh();
  Check(((UnityEngine.UI.Image[])Read(h,"chargeFills")).All(fill=>fill.color==ProjectDW.Presentation.Palette.SkillResource),"Skill gauge keeps one resource color before and after readiness");
 }
 foreach(var painter in c.Model.Painters)Set(painter,"Charge",0);Refresh();
 Check(c.Model.SelectPainter(0) && c.Model.Wait() && c.Model.CompletePlayerAction(),"Prepare an ordinary action already spent");Refresh();
 await Until(()=>Root(spent[0]).gameObject.activeSelf,"Ordinary completion needs a dry-brush residue marker");
 Check(spent.Skip(1).All(s=>!Root(s).gameObject.activeSelf),"Unused painters must not get the spent marker");
 await Photo("Acted");c.SetPaused(false);
 Set(c.Model.Painters[1],"Charge",100);Check(c.Model.SelectPainter(1) && c.Model.BeginTiming(true) && c.Model.TryResolve(TimingGrade.Good,out _,AttackSource.Skill) && c.Model.CompletePlayerAction(),"Exercise a skill before spending a normal action");Refresh();await Task.Delay(60);
 Check(!c.Model.HasActed(1) && !Root(spent[1]).gameObject.activeSelf,"Skill use alone must not display the ordinary-action marker");
 Set(c.Model.Painters[0],"Charge",50);Refresh();await Until(()=>Root(ready[0]).gameObject.activeSelf,"An acted painter with fifty charge still gets its skill aura");
 Check(Root(spent[0]).gameObject.activeSelf,"Skill readiness does not erase normal-action completion");
 await Photo("ActedAndReady");c.SetPaused(false);
 for(int i=0;i<4;i++)if(c.Model.CanAct(i)){c.Model.SelectPainter(i);c.Model.Wait();c.Model.CompletePlayerAction();}
 if(c.Model.Phase==BattlePhase.Choose)c.Model.EndPlayerTurn();
 while(c.Model.Phase==BattlePhase.Enemy){c.Model.ApplyEnemyAction();c.Model.CompleteResolution();}
 Refresh();await Until(()=>spent.All(s=>!Root(s).gameObject.activeSelf),"Next player turn must clear all action-spent markers");
 c.Model.Enemies[0].GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.Enemies[0],new object[]{new[]{new PaintLayer(Pigment.Red,30),new PaintLayer(Pigment.Blue,20),new PaintLayer(Pigment.Yellow,15)}});Refresh();await Task.Delay(250);await Photo("LayeredPaint");c.SetPaused(false);
 foreach(string field in new[]{"hit","skillHit","burstHit","criticalHit","shieldHit","shieldBreak","enemyHit"})
 {
  var clip=(AudioClip)Read(c,field);Check(clip && clip.length>0,"Wet impact audio was created: "+field);
  var samples=new float[clip.samples*clip.channels];clip.GetData(samples,0);
  Check(samples.Max(v=>Mathf.Abs(v))<=.321f && samples.Max(v=>Mathf.Abs(v))>.01f,"Generated impact PCM must have useful level and headroom: "+field);
  Check(Mathf.Abs(samples[0])<.0001f && Mathf.Abs(samples[samples.Length-1])<.001f,"Impact sound must have soft sample edges: "+field);
 }
 bool originalSound=c.SoundEnabled;if(!originalSound)c.ToggleSound();
 c.GetType().GetMethod("PlayImpact",flags).Invoke(c,new object[]{new TurnResult(null,TimingGrade.Good,5,0,0,false,false)});await Task.Delay(10);
 Check(((AudioSource)Read(c,"sfx")).isPlaying,"Delivered impact audio must actually start");c.ToggleSound();Check(!c.SoundEnabled && ((AudioSource)Read(c,"sfx")).mute,"Sound toggle still mutes the new feedback");if(originalSound)c.ToggleSound();
 Clear();c.SetPaused(false);foreach(var painter in c.Model.Painters)Set(painter,"Charge",100);Refresh();await Until(()=>ready.Count(s=>Root(s).gameObject.activeSelf)==4,"All ready painters need a body aura");await Photo("ReadyAuras");
 Check(ready.All(s=>((Mesh)Read(s,"Mesh")).vertexCount>0),"Ready aura has visible orbit/mote geometry");
 Set(c.Model.Painters[0],"Charge",50);c.SetPaused(false);Refresh();await Task.Delay(50);Check(Root(ready[0]).gameObject.activeSelf,"Fifty charge remains skill-ready");
 Set(c.Model.Painters[0],"Charge",49);Refresh();await Until(()=>!Root(ready[0]).gameObject.activeSelf,"Aura must stop below skill cost");
 Set(c.Model.Painters[1],"Health",0);Refresh();await Until(()=>!Root(ready[1]).gameObject.activeSelf,"Dead painter must lose the aura");
 foreach(var painter in c.Model.Painters){Set(painter,"Charge",0);Set(painter,"Health",24);}Refresh();await Until(()=>ready.All(s=>!Root(s).gameObject.activeSelf),"All auras should clear");
 var position=c.Stage.PainterClickPosition(0);
 foreach(string kind in new[]{"Hurt","Block","Parry","Shatter","Charge"})
 {
  Clear();c.SetPaused(false);Emit(kind,position+Vector3.back*.6f,.95f);await Until(()=>(float)Read(Active(),"Age")>=.10f,"Defense feedback did not age");await Photo(kind);
 }
 Clear();var pool=(Transform)Read(feedback,"root");int meshCount=pool.GetComponentsInChildren<MeshFilter>(true).Length;
 var shapes=new[]{"Strike","Skill","Blast","Flame","Roots","Fracture","Bloom","Ward","Wave","Charge","Hurt","Block","Parry","Shatter"};
 for(int i=0;i<70;i++) Emit(shapes[i%shapes.Length],position,.8f);
 Check(pool.GetComponentsInChildren<MeshFilter>(true).Length==meshCount && meshCount==20,"Seventy emissions cannot grow the fixed mesh pool");
 Check(slots.Count(s=>Root(s).gameObject.activeSelf)<=12,"Overlapping feedback respects its event budget");c.SetPaused(false);await Until(()=>Active()==null,"All burst slots must release after their lifetimes");
 var art=c.Stage.transform.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Paper doll");var basePos=art.localPosition;var baseScale=art.localScale;var baseRotation=art.localRotation;
 c.SetPaused(true);feedback.GetType().GetMethod("Kick").Invoke(feedback,new object[]{art,1.2f,1f});feedback.GetType().GetMethod("Tick").Invoke(feedback,new object[]{.05f});Check(Vector3.Distance(art.localScale,baseScale)>.01f,"A delivered hit must visibly squash the art");
 for(int tick=0;tick<6;tick++)feedback.GetType().GetMethod("Tick").Invoke(feedback,new object[]{.05f});Check(Vector3.Distance(art.localScale,baseScale)<.001f,"Recoil restores baseline scale");
 Check(Time.timeScale==timeScale,"Feedback must not change timing or global time scale");
 Check(((Canvas)Read(h,"canvas")).renderMode==RenderMode.ScreenSpaceOverlay,"HUD remains above world feedback");
 return new{result="PASS: combat VFX hierarchy, families, aura, pooling, pause and recoil",checks,screen=new{Screen.width,Screen.height},measurements,poolMeshes=meshCount};
}
finally{c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=wasEnabled;c.SetPaused(true);}




