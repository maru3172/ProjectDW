using System;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;

var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
if(!c || c.Model.Phase!=BattlePhase.Choose) throw new Exception("Battle not ready");
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
var target=c.Model.Target;
var layers=new[]{new PaintLayer(Pigment.Red,30),new PaintLayer(Pigment.Blue,30),new PaintLayer(Pigment.White,30)};
target.GetType().GetMethod("SetPaintLayers",flags).Invoke(target,new object[]{layers});
target.GetType().GetProperty("Health").SetValue(target,1);
int targetIndex=c.Model.TargetIndex;
var roots=(System.Collections.Generic.List<Transform>)c.Stage.GetType().GetField("enemyRoots",flags).GetValue(c.Stage);
var root=roots[targetIndex];
if(c.Model.PreviewReactions().Count<2) throw new Exception("Need multiple queued reactions");
c.Proceed();
double deadline=UnityEditor.EditorApplication.timeSinceStartup+15;
while(c.TimingElapsed<CombatModel.TargetSeconds-.02) { if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Timing stalled"); await Task.Delay(8); }
c.Proceed();
bool sawLethalEffect=false;
int samples=0;
while(c.Model.Phase==BattlePhase.Timing || c.Model.Phase==BattlePhase.Resolving)
{
    if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Presentation stalled");
    if(c.Model.Phase==BattlePhase.Resolving && c.ActivePainterIndex<0)
    {
        if(target.Alive) throw new Exception("Target should already be defeated in model");
        if(!root.gameObject.activeInHierarchy) throw new Exception("Lethal effect was hidden before finishing");
        if(c.DisplayedReaction!=null) throw new Exception("Canceled follow-up reaction was displayed");
        sawLethalEffect=true; samples++;
        if(samples==20) UnityEngine.ScreenCapture.CaptureScreenshot("Temp/UIReview/lethal-final-effect.png");
    }
    await Task.Delay(8);
}
if(!sawLethalEffect || samples<5 || root.gameObject.activeSelf) throw new Exception("Final lethal effect did not finish before enemy removal");
return $"PASS: lethal reaction remained visible for {samples} samples, canceled later reactions did not play, defeated target removed only after final effect.";
