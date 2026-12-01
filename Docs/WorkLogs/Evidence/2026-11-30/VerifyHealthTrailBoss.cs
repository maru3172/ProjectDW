using System;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;

var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
var hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>();
if(!c || !hud) throw new Exception("Battle required");
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
var refresh=c.GetType().GetMethod("Refresh",flags);
c.SetPaused(true);
foreach(var painter in c.Model.Painters) painter.GetType().GetProperty("Health").SetValue(painter,PainterState.MaxHealth);
c.Model.GetType().GetProperty("Round").SetValue(c.Model,3);
c.Model.GetType().GetProperty("Phase").SetValue(c.Model,BattlePhase.Choose);
c.Model.GetType().GetMethod("ResetRound",flags).Invoke(c.Model,null);
c.Model.SelectPainter(0); c.Stage.SetEncounter(c.Model); refresh.Invoke(c,null);
var trails=(HealthDamageTrail[])hud.GetType().GetField("enemyHealthTrails",flags).GetValue(hud);
var bars=(UnityEngine.UI.Image[])hud.GetType().GetField("enemyFills",flags).GetValue(hud);
var overlays=(UnityEngine.UI.Image[])hud.GetType().GetField("enemyDamageFills",flags).GetValue(hud);
if(trails[0].HasTrail || Math.Abs(trails[0].TrailingFraction-1)>.001) throw new Exception("New boss inherited old enemy damage");
c.Model.Target.GetType().GetProperty("Health").SetValue(c.Model.Target,c.Model.Target.MaxHealth/2);
refresh.Invoke(c,null);
if(Math.Abs(trails[0].CurrentFraction-.5)>.001 || Math.Abs(trails[0].TrailingFraction-1)>.001) throw new Exception("Boss gap not exact");
c.SetPaused(false);
double deadline=UnityEditor.EditorApplication.timeSinceStartup+5;
double previous=trails[0].TrailingFraction;
int samples=0;
while(trails[0].TrailingFraction>.88)
{
    if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Boss trail did not move");
    if(trails[0].TrailingFraction>previous+.00001) throw new Exception("Boss trail moved backward");
    previous=trails[0].TrailingFraction; samples++;
    await Task.Delay(4);
}
c.SetPaused(true);
Canvas.ForceUpdateCanvases();
var overlay=overlays[0];
if(!overlay.gameObject.activeInHierarchy || overlay.raycastTarget) throw new Exception("Boss trail hidden or blocks clicks");
if(Math.Abs(overlay.rectTransform.anchorMin.x-.5)>.001 || Math.Abs(overlay.rectTransform.anchorMax.x-trails[0].TrailingFraction)>.001 || Math.Abs(bars[0].rectTransform.anchorMax.x-.5)>.001) throw new Exception("Boss bar does not isolate the lost HP segment");
double frozen=trails[0].TrailingFraction;
await Task.Delay(140);
if(Math.Abs(frozen-trails[0].TrailingFraction)>.000001) throw new Exception("Paused boss trail changed");
((RectTransform)hud.GetType().GetField("pausePanel",flags).GetValue(hud)).gameObject.SetActive(false);
return new { result="PASS: new boss reset, exact lost segment, monotonic HUD interpolation, nonblocking pale overlay and pause", current=trails[0].CurrentFraction, trailing=trails[0].TrailingFraction, alpha=overlay.color.a, samples };
