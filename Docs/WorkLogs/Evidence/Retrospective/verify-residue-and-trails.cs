using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
c.ChoosePainter(1); c.Proceed();
double end=EditorApplication.timeSinceStartup+15;
while(c.TimingElapsed<CombatModel.TargetSeconds-.025) { if(EditorApplication.timeSinceStartup>end) throw new Exception("timing"); await Task.Delay(8); }
c.Proceed();
while(c.Model.Phase!=BattlePhase.Choose) { if(EditorApplication.timeSinceStartup>end) throw new Exception("presentation"); await Task.Delay(8); }
if(c.Model.Target.Paint!=Pigment.Purple || c.Model.Target.PaintPercent<=0) throw new Exception("No residual paint");
return new { Paint=c.Model.Target.Paint.ToString(), c.Model.Target.PaintPercent, c.Model.Target.Burn, c.Model.Painters[1].Charge, Phase=c.Model.Phase.ToString() };
