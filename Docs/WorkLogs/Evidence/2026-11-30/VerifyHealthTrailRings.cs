using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;

var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
if(!c || c.Model.Phase!=BattlePhase.Choose) throw new Exception("Choose phase required");
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
HealthDamageTrail State(string field,int index)
{
    var rings=(IList)c.Stage.GetType().GetField(field,flags).GetValue(c.Stage);
    return (HealthDamageTrail)rings[index].GetType().GetField("State").GetValue(rings[index]);
}
var painter=State("painterDamageRings",0);
var enemy=State("enemyDamageRings",0);
var refresh=c.GetType().GetMethod("Refresh",flags);
c.SetPaused(true);
c.Model.Painters[0].GetType().GetProperty("Health").SetValue(c.Model.Painters[0],PainterState.MaxHealth);
c.Model.Enemies[0].GetType().GetProperty("Health").SetValue(c.Model.Enemies[0],c.Model.Enemies[0].MaxHealth);
c.Stage.SyncEnemies(c.Model); refresh.Invoke(c,null);
if(painter.HasTrail || enemy.HasTrail) throw new Exception("Prepared full health should not trail");
c.Model.Painters[0].GetType().GetProperty("Health").SetValue(c.Model.Painters[0],12);
c.Model.Enemies[0].GetType().GetProperty("Health").SetValue(c.Model.Enemies[0],c.Model.Enemies[0].MaxHealth/2);
refresh.Invoke(c,null);
if(Math.Abs(painter.CurrentFraction-.5)>.001 || Math.Abs(painter.TrailingFraction-1)>.001) throw new Exception("Painter gap not exact");
if(Math.Abs(enemy.CurrentFraction-.5)>.001 || Math.Abs(enemy.TrailingFraction-1)>.001) throw new Exception("Enemy gap not exact");
c.SetPaused(false);
double deadline=UnityEditor.EditorApplication.timeSinceStartup+6;
while(painter.TrailingFraction>.9)
{
    if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Health trail did not advance");
    await Task.Delay(4);
}
c.SetPaused(true);
double frozen=painter.TrailingFraction;
await Task.Delay(140);
if(Math.Abs(painter.TrailingFraction-frozen)>.000001) throw new Exception("Pause advanced ring trail");
var hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>();
((RectTransform)hud.GetType().GetField("pausePanel",flags).GetValue(hud)).gameObject.SetActive(false);
var ringsNow=(IList)c.Stage.GetType().GetField("painterDamageRings",flags).GetValue(c.Stage);
var arc=(Transform)ringsNow[0].GetType().GetField("Arc").GetValue(ringsNow[0]);
var color=arc.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor");
var normal=Palette.PigmentColor(c.Model.Painters[0].Color);
if(color.r<=normal.r || color.g<=normal.g || color.b<=normal.b) throw new Exception("Trail is not lighter than health");
return new { result="PASS: exact half-health gaps on ally and minion; damped movement; pause; lighter tint", current=painter.CurrentFraction, trailing=painter.TrailingFraction, enemyTrailing=enemy.TrailingFraction, color=color.ToString(), paused=true };
