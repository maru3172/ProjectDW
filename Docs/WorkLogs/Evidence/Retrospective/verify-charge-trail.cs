using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
var target=c.Model.Target;
target.GetType().GetProperty("Paint").SetValue(target,(Pigment?)Pigment.Blue);
target.GetType().GetProperty("PaintPercent").SetValue(target,80.0);
c.ChoosePainter(0); int previous=c.ResolvedTurns; c.Proceed(); double end=EditorApplication.timeSinceStartup+15;
while(c.TimingElapsed<CombatModel.TargetSeconds-.025) { if(EditorApplication.timeSinceStartup>end) throw new Exception("timing"); await Task.Delay(8); }
c.Proceed();
while(c.ResolvedTurns==previous) { if(EditorApplication.timeSinceStartup>end) throw new Exception("hit"); await Task.Delay(8); }
double hitAt=EditorApplication.timeSinceStartup;
Transform[] flying=null;
while(true)
{
    flying=c.Stage.GetComponentsInChildren<Transform>().Where(t=>t.name=="Paint droplet" && t.gameObject.activeInHierarchy && t.position.x<0).ToArray();
    if(EditorApplication.timeSinceStartup-hitAt>.65 && flying.Length>0) break;
    if(EditorApplication.timeSinceStartup>end) throw new Exception("Actual charge delivery trail missing");
    await Task.Delay(8);
}
c.Stage.SetPaused(true);
return new { MovingChargeDrops=flying.Length, Charge=c.Model.Painters[0].Charge, Phase=c.Model.Phase.ToString() };
