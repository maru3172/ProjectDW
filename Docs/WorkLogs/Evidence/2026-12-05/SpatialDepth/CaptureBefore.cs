using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
CombatController c=null;BattleHud h=null;double end=UnityEditor.EditorApplication.timeSinceStartup+18;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()))
{var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(f && !c)f.EnterBattle();if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception("Battle startup timeout");await Task.Delay(16);}
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
void Field(object o,string n,object v)=>o.GetType().GetField(n,flags).SetValue(o,v);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
const string version="Before";const string folder="Docs/WorkLogs/Evidence/2026-12-05/SpatialDepth/";
var rows=new List<string>{"map,width,height,orthographic,nearUnitPx,farUnitPx,nearFarRatio,cameraX,cameraY,cameraZ"};
int frame=Time.frameCount;await Task.Delay(100);if(Time.frameCount==frame)throw new Exception("Frames frozen");
foreach(var map in new[]{MapId.MistForest,MapId.Snowfield,MapId.Village})
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(map);c.Model.SetParty(new[]{0,3,6,9});
 c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();Set(c.Model,"Phase",BattlePhase.Choose);c.Model.SelectPainter(0);Set(c,"FocusedColor",0);Set(c,"ActivePainterIndex",-1);Field(c,"specialAction",null);
 c.Stage.SetMap(map);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(600);
 c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();
 var cam=c.Stage.StageCamera;float Unit(float z)=>Vector3.Distance(cam.WorldToScreenPoint(new Vector3(0,1,z)),cam.WorldToScreenPoint(new Vector3(0,2,z)));
 var pos=cam.transform.position;float near=Unit(-1.5f),far=Unit(2);
 rows.Add(string.Join(",",map,Screen.width,Screen.height,cam.orthographic,near,far,near/far,pos.x,pos.y,pos.z));
 ScreenCapture.CaptureScreenshot(folder+version+"-"+map+".png");await Task.Delay(180);c.SetPaused(false);
}
System.IO.File.WriteAllLines(folder+version+"-Measurements.csv",rows);
return new{result="PASS: live three-map baseline captures and projection samples",version,screen=new{Screen.width,Screen.height},rows};
