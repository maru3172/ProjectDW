using System;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
var m=c.Model;
async Task Until(Func<bool> done,string label) { double end=Time.realtimeSinceStartupAsDouble+15; while(!done()) { if(Time.realtimeSinceStartupAsDouble>end) throw new Exception(label); await Task.Delay(15); } }
c.ChooseTarget(0);
// Give the target enough health to inspect every presentation phase without a round transition.
m.Target.GetType().GetProperty("Health").SetValue(m.Target,190);
foreach(int slot in new[]{0,2,1})
{
    c.ChoosePainter(slot); c.Proceed();
    typeof(CombatController).GetField("timingStarted",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(c,Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);
    c.Proceed();
    await Until(()=>m.Phase==BattlePhase.Resolving,"attack did not resolve");
    if(c.ActivePainterIndex!=slot || !c.CurrentActionText.Contains(m.Painters[slot].Name) || !c.CurrentActionText.Contains(m.Target.Name)) throw new Exception("Wrong active actor or target");
    await Until(()=>m.Phase==BattlePhase.Choose,"attack did not finish");
}
if(m.Target.PaintPercent!=90 || m.Target.PaintLayers.Count!=3) throw new Exception("Three colors did not accumulate");
c.ChoosePainter(3);
return new { gauge=m.Target.PaintPercent, layers=m.Target.PaintLayers, action=c.CurrentActionText, frame=Time.frameCount };