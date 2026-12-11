using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;
CombatController c=null;BattleHud hud=null;double deadline=UnityEditor.EditorApplication.timeSinceStartup+18;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>())){var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(f && !c)f.EnterBattle();if(UnityEditor.EditorApplication.timeSinceStartup>deadline)throw new Exception("battle startup timeout");await Task.Delay(20);}
int frame=Time.frameCount;await Task.Delay(120);if(Time.frameCount==frame)throw new Exception("Frames not advancing");
var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Field(object o,string n,object value)=>o.GetType().GetField(n,flags).SetValue(o,value);
var stageCamera=c.Stage.StageCamera;
var rows=new List<string>{"version,power,age,activeBeads,rearBeads,maxRearZ,minFrontZ,maxHeight"};
int checks=0;void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
async Task Photo(string name){Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/Tactics/"+name+".png");await Task.Delay(150);}
        void DrawFloorPaintBefore(FloorPaintProbe paint)
        {
            bool quiet=paint.Power<=.2f;
            float lifetime=(quiet ? .8f : 1.9f)+paint.Power*.3f;
            var tint=Color.Lerp(paint.Color,Palette.Ink,.18f);
            tint.a=(quiet ? .55f : .88f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(quiet ? .2f : 1.05f,lifetime,paint.Age)));
            paint.Block.SetColor("_BaseColor",tint);
            foreach(var renderer in paint.Renderers)if(renderer)renderer.SetPropertyBlock(paint.Block);
            float core=(.45f+paint.Power*.45f)*Mathf.SmoothStep(.3f,1,Mathf.Clamp01(paint.Age/.075f));
            paint.Stains[0].gameObject.SetActive(true);paint.Stains[0].localScale=new Vector3(core,core*.8f,1);
            for(int i=0;i<paint.Beads.Length;i++)
            {
                int count=quiet ? 3 : paint.Power>=.7f ? 9 : paint.Power>=.4f ? 7 : 5;
                if(i>=count){paint.Beads[i].gameObject.SetActive(false);paint.Stains[i+1].gameObject.SetActive(false);continue;}
                float flight=.22f+paint.Power*.07f+i*.009f,t=Mathf.Clamp01(paint.Age/flight);
                float a=i*2.4f+paint.Seed*.31f;
                float radius=((quiet ? .35f : .65f)+paint.Power*1.3f)*(.55f+.45f*Mathf.Repeat(i*.618f+paint.Seed*.173f,1));
                var landing=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius*.85f);
                var bead=paint.Beads[i];bead.gameObject.SetActive(t<1);
                bead.localPosition=landing*(1-Mathf.Pow(1-t,3))+Vector3.up*((.3f+Mathf.Sin(t*Mathf.PI)*(.55f+paint.Power*.3f))*(1-t));
                if(stageCamera)
                {
                    var direction=stageCamera.transform.InverseTransformDirection(landing+Vector3.up*(.5f-1.6f*t));
                    bead.rotation=stageCamera.transform.rotation*Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90);
                }
                bead.localScale=new Vector3(.22f+paint.Power*.10f,.34f+paint.Power*.13f,1)*(1-t*.4f)*(quiet ? .65f : 1);
                var stain=paint.Stains[i+1];stain.gameObject.SetActive(t>=1);
                stain.localPosition=landing+Vector3.up*((i+1)*.0005f);
                float settle=Mathf.Clamp01((paint.Age-flight)/.15f);
                float size=(.32f+paint.Power*.30f)*(Mathf.SmoothStep(.6f,1,settle)+.18f*Mathf.Sin(settle*Mathf.PI))*(quiet ? .65f : 1);
                stain.localScale=new Vector3(size,size*(.7f+(i%3)*.2f),1);
            }
        }

c.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);
try
{
 foreach(float power in new[]{.16f,.28f,.42f,1.25f})
 {
  foreach(var slot in ((IEnumerable)Read(c.Stage,"floorPaint")).Cast<object>())((Transform)Read(slot,"Root")).gameObject.SetActive(false);
  var enemy=((IEnumerable)Read(c.Stage,"enemyRoots")).Cast<Transform>().First();
  c.Stage.GetType().GetMethod("StampFloorPaint",flags).Invoke(c.Stage,new object[]{enemy.localPosition,Palette.PigmentColor(Pigment.Red),power});
  var paint=((IEnumerable)Read(c.Stage,"floorPaint")).Cast<object>().Single(p=>((Transform)Read(p,"Root")).gameObject.activeSelf);
  Field(paint,"Seed",1);
  var probe=new FloorPaintProbe {Root=(Transform)Read(paint,"Root"),Renderers=(Renderer[])Read(paint,"Renderers"),Beads=(Transform[])Read(paint,"Beads"),Stains=(Transform[])Read(paint,"Stains"),Block=(MaterialPropertyBlock)Read(paint,"Block"),Power=power,Seed=1,Color=Palette.PigmentColor(Pigment.Red)};
  float beforeRear=0,afterRear=0;
  foreach(float age in new[]{.16f,.8f})foreach(bool after in new[]{false,true})
  {
   probe.Age=age;Field(paint,"Age",age);
   if(after)c.Stage.GetType().GetMethod("DrawFloorPaint",flags).Invoke(c.Stage,new[]{paint});else DrawFloorPaintBefore(probe);
   var active=probe.Beads.Where(b=>b.gameObject.activeSelf).ToArray();var stains=probe.Stains.Skip(1).Where(s=>s.gameObject.activeSelf).ToArray();var points=active.Length>0 ? active : stains;
   float rear=points.Length>0 ? points.Max(p=>p.localPosition.z) : 0,front=points.Length>0 ? points.Min(p=>p.localPosition.z) : 0,height=active.Length>0 ? active.Max(p=>p.localPosition.y) : 0;
   rows.Add($"{(after ? "after" : "before")},{power:R},{age:R},{active.Length},{points.Count(p=>p.localPosition.z>.2f)},{rear:R},{front:R},{height:R}");
   if(age==.8f){if(after)afterRear=rear;else beforeRear=rear;Check(active.Length==0 && stains.Length==(power<=.2f ? 3 : power>=.7f ? 9 : power>=.4f ? 7 : 5),"all beads land without increasing the fixed pool or obscuring actors permanently");}
   if(power==1.25f)await Photo((after ? "After" : "Before")+(age<.5f ? "-RearFlight" : "-RearLanding"));
  }
  Check(power<=.2f ? Mathf.Abs(afterRear-beforeRear)<.0001f : afterRear>beforeRear,"offensive rear reach grows while restrained counter remains unchanged");
 }
 return $"PASS: {checks} rear paint comparisons; verbatim HEAD DrawFloorPaint isolated on the same production transforms, seed1, four powers, air and landing ages; fixed pool, quiet counter unchanged.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/Tactics/RearPaint-Measurements.csv",rows);c.SetPaused(false);}
class FloorPaintProbe
{
 public Transform Root;public Renderer[] Renderers;public Transform[] Beads;public Transform[] Stains;public MaterialPropertyBlock Block;public float Age,Power;public int Seed;public Color Color;
}