using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using ProjectDW.Combat;
using ProjectDW.UI;
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();var h=UnityEngine.Object.FindAnyObjectByType<BattleHud>();
int checks=0;void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
if(c && h)
{
 c.enabled=false;foreach(var painter in c.Model.Painters)painter.GetType().GetProperty("Charge").SetValue(painter,100);
 c.SetPaused(false);c.GetType().GetMethod("Refresh",flags).Invoke(c,null);await Task.Delay(180);
 h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/CombatFeel/WetFinal-ReadyAuras.png");await Task.Delay(100);
 var feedback=c.Stage.GetType().GetField("feedback",flags).GetValue(c.Stage);var ready=(Array)feedback.GetType().GetField("ready",flags).GetValue(feedback);
 Check(ready.Cast<object>().All(s=>((Transform)s.GetType().GetField("Root").GetValue(s)).gameObject.activeSelf),"all four ready body auras remain visible in final code");
 c.ReturnToFormation();
}
double deadline=UnityEditor.EditorApplication.timeSinceStartup+15;FormationScreen formation=null;
while(!(formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>())){if(UnityEditor.EditorApplication.timeSinceStartup>deadline)throw new Exception("Formation return timeout");await Task.Delay(12);}
var initial=FormationScreen.SelectedMap;var rows=new System.Collections.Generic.List<object>();
try
{
 foreach(var map in Expeditions.Maps)
 {
  formation.ChooseMap(map.Id);await Task.Delay(150);Canvas.ForceUpdateCanvases();
  var description=(TMP_Text)formation.GetType().GetField("mapDescription",flags).GetValue(formation);description.ForceMeshUpdate();
  Check(description.text.Contains(map.Strategy),"formation shows exact regional strategy");
  Check(!description.isTextOverflowing,"formation strategy clips: "+map.Name);
  rows.Add(new{map=map.Name,text=description.text,overflow=description.isTextOverflowing});
  ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/CombatFeel/WetFormation-"+map.Id+".png");await Task.Delay(100);
 }
}
finally{formation.ChooseMap(initial);}
return new{result="PASS: final ready aura and three formation strategy panels",checks,rows};
