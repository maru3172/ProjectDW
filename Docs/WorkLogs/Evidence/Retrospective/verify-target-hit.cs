using System;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
int other=c.Model.Enemies[0].Health, target=c.Model.Enemies[1].Health;
c.Proceed();
if(c.Model.TargetIndex!=1 || !c.CurrentActionText.Contains(c.Model.Enemies[1].Name)) throw new Exception("Target changed at attack start");
typeof(CombatController).GetField("timingStarted",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(c,Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);
c.Proceed(); double end=Time.realtimeSinceStartupAsDouble+10;
while(c.Model.Phase!=BattlePhase.Resolving) { if(Time.realtimeSinceStartupAsDouble>end) throw new Exception("Attack did not resolve"); await Task.Delay(15); }
if(c.Model.Enemies[0].Health!=other || c.Model.Enemies[1].Health>=target || c.Model.TargetIndex!=1 || c.ActivePainterIndex!=0) throw new Exception("Wrong enemy received selected attack");
return new { target=1, targetDamage=target-c.Model.Enemies[1].Health, otherDamage=other-c.Model.Enemies[0].Health, action=c.CurrentActionText };