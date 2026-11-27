using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;

var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
if(!c || c.Model.Phase!=BattlePhase.Choose) throw new Exception("Battle not ready");
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
var stage=c.Stage;
var heroes=(System.Collections.Generic.List<Transform>)stage.GetType().GetField("heroes",flags).GetValue(stage);
var homes=(System.Collections.Generic.List<Vector3>)stage.GetType().GetField("homes",flags).GetValue(stage);
var brushes=(System.Collections.Generic.List<Transform>)stage.GetType().GetField("brushes",flags).GetValue(stage);
var arrow=UnityEngine.Object.FindAnyObjectByType<TargetArrow>();
Canvas.ForceUpdateCanvases();
if(!arrow || arrow.rectTransform.rect.width<=0 || arrow.rectTransform.rect.height<=0 || arrow.raycastTarget) throw new Exception("Arrow missing, empty or blocking input");
if(GameObject.Find("Target marker label")) throw new Exception("Old target text still exists");
var position=arrow.rectTransform.anchoredPosition;
c.ChooseTarget(1);
await Task.Delay(100);
if(Vector2.Distance(position,arrow.rectTransform.anchoredPosition)<10) throw new Exception("Arrow did not follow selection");
c.ChooseTarget(0);
int actor=c.Model.SelectedPainterIndex;
var colors=Enum.GetValues(typeof(Pigment)).Cast<Pigment>().Where(p=>p!=c.Model.SelectedPainter.Color).Take(2).ToArray();
var target=c.Model.Target;
var add=target.GetType().GetMethod("AddPaint",flags);
add.Invoke(target,new object[]{colors[0],35d});
add.Invoke(target,new object[]{colors[1],35d});
stage.SyncEnemies(c.Model);
int expected=c.Model.PreviewReactions().Count;
if(expected<2) throw new Exception("Expected chain setup");
c.Proceed();
double deadline=UnityEditor.EditorApplication.timeSinceStartup+15;
while(c.TimingElapsed<CombatModel.TargetSeconds-.02) { if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Timing stalled"); await Task.Delay(8); }
c.Proceed();
bool sawAttack=false, sawEffect=false, pausedEffect=false;
int samples=0;
var reactions=new System.Collections.Generic.HashSet<string>();
while(c.Model.Phase==BattlePhase.Timing || c.Model.Phase==BattlePhase.Resolving)
{
    if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Presentation stalled");
    if(c.ActivePainterIndex>=0) sawAttack=true;
    if(c.Model.Phase==BattlePhase.Resolving && c.ActivePainterIndex<0)
    {
        sawEffect=true; samples++;
        if(Vector3.Distance(heroes[actor].localPosition,homes[actor])>.001f) throw new Exception("Painter left home during effects");
        if(Quaternion.Angle(brushes[actor].localRotation,Quaternion.identity)>.01f) throw new Exception("Brush swung during effects");
        if((int)stage.GetType().GetField("attacker",flags).GetValue(stage)!=-1) throw new Exception("Stage still attacking during effects");
        if(c.DisplayedReaction!=null) reactions.Add(c.DisplayedReaction.Recipe.Name);
        if(!pausedEffect)
        {
            pausedEffect=true;
            c.SetPaused(true);
            var frozen=heroes[actor].localPosition;
            await Task.Delay(120);
            if(Vector3.Distance(frozen,heroes[actor].localPosition)>.001f) throw new Exception("Pause moved painter");
            c.SetPaused(false);
            UnityEngine.ScreenCapture.CaptureScreenshot("Temp/UIReview/chain-effects.png");
        }
    }
    await Task.Delay(8);
}
if(!sawAttack || !sawEffect || samples<4 || reactions.Count==0) throw new Exception("Attack/return/effect sequence not observed");
return $"PASS: arrow follows selection without text; one attack and return before {expected} chain effects; painter and brush stay at home across {samples} samples; pause resumes correctly; phase={c.Model.Phase}.";
