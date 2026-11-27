using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
var steps=new List<string>{c.LastMessage}; c.SetPaused(false);
double end=Time.realtimeSinceStartupAsDouble+15;
while(c.Model.Phase==BattlePhase.Resolving) {
 if(Time.realtimeSinceStartupAsDouble>end) throw new Exception("Chain presentation stalled");
 if(steps[steps.Count-1]!=c.LastMessage) steps.Add(c.LastMessage);
 await Task.Delay(10);
}
if(steps.Count<3 || !steps[0].Contains("1/3") || !steps[1].Contains("2/3") || !steps[2].Contains("3/3")) throw new Exception("Missing chained presentation");
if(c.Model.Enemies[0].PaintPercent!=20 || c.Model.Enemies[0].Paint!=Pigment.White) throw new Exception("Wrong overflow");
if(c.Model.Phase!=BattlePhase.Enemy || !c.CurrentActionText.Contains(c.Model.ActingEnemy.Name) || !c.CurrentActionText.Contains(c.Model.Defender.Name)) throw new Exception("Wrong enemy actor/defender");
c.SetPaused(true);
return new { steps, overflow=c.Model.Enemies[0].PaintPercent, enemyAction=c.CurrentActionText };