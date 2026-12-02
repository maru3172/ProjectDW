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
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();var h=UnityEngine.Object.FindAnyObjectByType<BattleHud>();
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Field(object o,string n,object v)=>o.GetType().GetField(n,flags).SetValue(o,v);
void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
object[] Items(object o,string n)=>((IEnumerable)Read(o,n)).Cast<object>().ToArray();
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
int checks=0;var measures=new List<string>{"case,kind,index,selection_outer,health_inner,stroke_width_px,hp_text_box_overlap"};
void Check(bool ok,string reason){if(!ok)throw new Exception(reason);checks++;}
Transform Brush(int i)=>(Transform)Items(c.Stage,"brushes")[i];
float Shade(int i)=>(float)Read(Items(c.Stage,"painterShades")[i],"Amount");
bool Ready(int i)=>((Transform)Read(Items(Read(c.Stage,"feedback"),"ready")[i],"Root")).gameObject.activeSelf;
bool Spent(int i)=>(bool)Read(c.Stage,"feedback").GetType().GetMethod("IsSpent").Invoke(Read(c.Stage,"feedback"),new object[]{i});
async Task Until(Func<bool> test,string text,double timeout=12)
{double end=UnityEditor.EditorApplication.timeSinceStartup+timeout;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception(text);await Task.Delay(8);}}
async Task Photo(string name)
{
 c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);
 Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/ActionReadability/"+name+".png");await Task.Delay(90);c.SetPaused(false);
}
async Task Fresh(MapId map=MapId.MistForest,int round=1)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;
 Field(c,"specialAction",null);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(map);c.Model.SetParty(new[]{0,1,2,9});
 c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
 for(int n=1;n<round;n++){Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();}
 Set(c.Model,"Phase",BattlePhase.Choose);c.Model.SelectPainter(0);Set(c,"FocusedColor",0);Set(c,"ActivePainterIndex",-1);
 Set(c.Model.Target,"Health",500);c.Stage.SetMap(map);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);
 c.SetPaused(false);Refresh();await Task.Delay(250);
}
void Resolve(bool skill)
{
 c.ChoosePainter(0);if(skill)c.UseSkill();else c.Proceed();Check(c.Model.Phase==BattlePhase.Timing,"timing starts");
 Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
 c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Good});
}
bool enabled=c.enabled;
try
{
 await Fresh();int textCount=UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include).Length;
 Check(!Spent(0) && !Ready(0) && Shade(0)==0 && Quaternion.Angle(Brush(0).localRotation,Quaternion.identity)<1,"unused painter holds brush and is bright");await Photo("Action-Available");
 Set(c.Model.Painters[0],"Charge",100);Refresh();Resolve(true);await Until(()=>c.Model.Phase==BattlePhase.Choose,"skill-only resolves");await Task.Delay(450);
 Check(!c.Model.HasActed(0) && !Spent(0) && Ready(0) && Shade(0)==0,"skill-only does not mark normal action spent");
 Check(Quaternion.Angle(Brush(0).localRotation,Quaternion.identity)<1,"skill-only keeps held brush");await Photo("Action-SkillOnly");
 await Fresh();Set(c.Model.Painters[0],"Charge",40);Refresh();Resolve(false);await Until(()=>c.Model.Phase==BattlePhase.Choose,"normal resolves");await Task.Delay(600);c.ChoosePainter(0);Refresh();
 Check(c.Model.HasActed(0) && Spent(0) && Ready(0) && Shade(0)==0,"normal spent and skill ready remains bright with aura");
 Check(Quaternion.Angle(Brush(0).localRotation,Quaternion.Euler(0,0,155))<1,"normal spent rests brush tip down");
 Check(((Mesh)Read(Items(Read(c.Stage,"feedback"),"spent")[0],"Mesh")).vertexCount==0,"no persistent completion/check icon");
 Check(UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include).Length==textCount,"no completion text is added");await Photo("Action-NormalSpent-SkillReady");
 Resolve(true);await Until(()=>c.Model.Phase==BattlePhase.Choose,"last50 skill resolves");await Task.Delay(600);
 Check(c.Model.HasActed(0) && Spent(0) && !Ready(0) && Math.Abs(Shade(0)-.3f)<.001,"no basic or skill remains: rested and dim");
 Check(Enumerable.Range(1,3).All(i=>Shade(i)==0),"shared red materials do not darken other painters");await Photo("Action-AllSpent");
 Set(c.Model.Painters[0],"Charge",50);Refresh();await Task.Delay(250);
 Check(Ready(0) && Shade(0)==0 && Spent(0),"new skill charge reactivates aura/brightness without restoring normal");
 foreach(var p in c.Model.Painters)Set(p,"Charge",0);
 for(int i=1;i<4;i++){c.Model.SelectPainter(i);Check(c.Model.Wait() && c.Model.CompletePlayerAction(),"spend remaining normal actions");}
 while(c.Model.Phase==BattlePhase.Enemy)Check(c.Model.ApplyEnemyAction(TimingGrade.Miss) && c.Model.CompleteResolution(),"advance enemy actions without counters");
 Refresh();await Task.Delay(600);Check(!c.Model.HasActed(0) && !Spent(0) && Shade(0)==0 && Quaternion.Angle(Brush(0).localRotation,Quaternion.identity)<1,"next player turn restores held bright state");await Photo("Action-NextTurn");
 foreach(var map in new[]{MapId.MistForest,MapId.Snowfield,MapId.Village})foreach(int round in new[]{2,3})
 {
  await Fresh(map,round);foreach(var p in c.Model.Painters){Set(p,"Health",12);Set(p,"Shield",8);}Refresh();await Task.Delay(180);
  var camera=c.Stage.StageCamera;var canvas=(UnityEngine.Canvas)Read(h,"canvas");var canvasRect=(RectTransform)canvas.transform;
  Vector2 Project(Vector3 v){var vp=camera.WorldToViewportPoint(v);return new Vector2((vp.x-.5f)*canvasRect.rect.width,(vp.y-.5f)*canvasRect.rect.height);}
  Rect Bounds(IEnumerable<Vector2> pts){var a=pts.ToArray();return Rect.MinMaxRect(a.Min(v=>v.x),a.Min(v=>v.y),a.Max(v=>v.x),a.Max(v=>v.y));}
  void Ring(Transform ring,float inner,TMP_Text hp,string kind,int index)
  {
   float outer=ring.GetComponent<MeshFilter>().sharedMesh.vertices.Max(v=>Mathf.Sqrt(v.x*v.x+v.z*v.z));
   Check(outer<inner,"selection outline stays inside empty HP center");
   var stroke=ring.Find("Selection highlight");Check(stroke!=null && ring.Find("Selection keyline")!=null,"selection has contrasting keyline and pigment stroke");
   var verts=stroke.GetComponent<MeshFilter>().sharedMesh.vertices;float width=verts.Max(v=>v.magnitude)-verts.Min(v=>v.magnitude);
   float px=Vector2.Distance(Project(stroke.TransformPoint(Vector3.zero)),Project(stroke.TransformPoint(Vector3.right*width)))*Screen.width/canvasRect.rect.width;
   Check(px>=7,"selection stroke is visibly thick at current screen size");
   hp.ForceMeshUpdate();var bounds=hp.textBounds;var hpBox=Bounds(new[]{Project(camera.ScreenToWorldPoint(camera.WorldToScreenPoint(hp.transform.position)))});
   // TMP is overlay space: use its actual glyph corners in canvas coordinates.
   var corners=new[]{new Vector3(bounds.min.x,bounds.min.y,0),new Vector3(bounds.max.x,bounds.max.y,0)};
   hpBox=Bounds(corners.Select(v=>(Vector2)canvasRect.InverseTransformPoint(hp.transform.TransformPoint(v))));
   var ringBox=Bounds(ring.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v=>Project(ring.TransformPoint(v))));
   bool overlap=hpBox.Overlaps(ringBox);
   measures.Add($"{map}-R{round},{kind},{index},{outer:R},{inner:R},{px:R},{overlap}");
   Check(!overlap,$"selection bounding box does not obscure HP glyphs: {kind}{index} hp={hpBox} ring={ringBox}");
  }
  for(int i=0;i<4;i++){c.ChoosePainter(i);Refresh();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Ring((Transform)Items(c.Stage,"painterSelections")[i],.63f,((TMP_Text[])Read(h,"painterHealthLabels"))[i],"ally",i);}
  for(int i=0;i<c.Model.Enemies.Count;i++){c.ChooseTarget(i);Refresh();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);var text=((UnityEngine.UI.Button[])Read(h,"enemyCards"))[i].GetComponentsInChildren<TMP_Text>(true).First(t=>t.name!="" && t.gameObject.activeSelf);Ring((Transform)Items(c.Stage,"enemySelectionRings")[i],round==3 ? 1.28f : .64f,text,"enemy",i);}
  await Photo("Selection-"+map+"-R"+round);
 }
 return $"PASS: {checks} readability assertions; held/rested brush, skill-only independence, ready/dim states, shared materials, next-turn reset, no check/text, inner selection rings with HP glyph separation across3 maps/minions/bosses.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-02/ActionReadability/SelectionMeasurements.csv",measures);c.SetPaused(false);c.enabled=enabled;}
