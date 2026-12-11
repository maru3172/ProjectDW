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
CombatController c=null;BattleHud hud=null;double startup=UnityEditor.EditorApplication.timeSinceStartup+18;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>())){var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(formation && !c)formation.EnterBattle();if(UnityEditor.EditorApplication.timeSinceStartup>startup)throw new Exception("battle startup timeout");await Task.Delay(20);}
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Field(object o,string n,object value)=>o.GetType().GetField(n,flags).SetValue(o,value);
void Set(object o,string n,object value)=>o.GetType().GetProperty(n).SetValue(o,value);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
int checks=0;void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
var trace=new List<string>{"case,frame,phase,actions,selected,health,paint"};
void Sample(string name)=>trace.Add($"{name},{Time.frameCount},{c.Model.Phase},{c.Model.ActionsRemaining},{c.Model.SelectedPainterIndex},{c.Model.Target.Health},{c.Model.Target.PaintPercent}");
async Task Until(Func<bool> test,string reason,int seconds=18){double limit=UnityEditor.EditorApplication.timeSinceStartup+seconds;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception(reason);if(c.AwaitingDefenseInput)Field(c,"defenseGrade",(TimingGrade?)TimingGrade.Perfect);await Task.Delay(8);}}
async Task Fresh(int id=0)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.MistForest);c.Model.SetParty(new[]{id,(id+1)%18,(id+2)%18,(id+3)%18});c.Model.GetType().GetField("<EncounterSeed>k__BackingField",flags).SetValue(c.Model,0);c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.Choose);Set(c,"FocusedColor",-1);Set(c,"ActivePainterIndex",-1);Field(c,"specialAction",null);
 foreach(var enemy in c.Model.Enemies)Set(enemy,"Health",500);
 Field(hud,"impactAge",2f);((TMP_Text)Read(hud,"impactLabel")).gameObject.SetActive(false);c.Stage.SetMap(MapId.MistForest);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(160);
}
void Resolve(){Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});}
async Task Photo(string name){c.Stage.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();hud.GetType().GetMethod("LateUpdate",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/CharacterAttacks/ActionBody/"+name+".png");await Task.Delay(140);c.Stage.SetPaused(false);}



string variant="Before";var rows=new List<string>{"variant,id,motion,time,bodyX,bodyY,bodyQx,bodyQy,bodyQz,bodyQw,gripX,gripY,gripZ,feetWidth"};
foreach(int id in new[]{0,1,2,3,8})
{
 await Fresh(id);c.QuickAttack(0);c.Stage.SetPaused(true);var hero=(Transform)((IList)Read(c.Stage,"heroes"))[0];var body=hero.Find("Paper doll");var brush=(Transform)((IList)Read(c.Stage,"brushes"))[0];
 foreach(double t in new[]{.65,.78,.90})
 {
  c.Stage.PosePlayerSwing(t,false);var boots=body.Cast<Transform>().Where(x=>x.name=="Boot").ToArray();var q=body.localRotation;var b=body.localPosition;var g=brush.localPosition;
  rows.Add($"{variant},{id},{PainterRoster.Get(id).AttackMotion},{t:R},{b.x:R},{b.y:R},{q.x:R},{q.y:R},{q.z:R},{q.w:R},{g.x:R},{g.y:R},{g.z:R},{Math.Abs(boots[1].localPosition.x-boots[0].localPosition.x):R}");
  if(t==.90)await Photo(variant+"-Contact-"+id);
 }
 c.Stage.SetPaused(false);
}
System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/CharacterAttacks/ActionBody/"+variant+"-BodyPoses.csv",rows);c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=true;return variant+": captured five attack profiles at three poses; body,grip,feet data and five contact screenshots.";
