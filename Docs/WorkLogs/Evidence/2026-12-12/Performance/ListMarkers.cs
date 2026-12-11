using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
var names=handles.Select(h=>ProfilerRecorderHandle.GetDescription(h)).Select(d=>d.Category.Name+"|"+d.Name)
 .Where(n=>n.Contains("BattleStage")||n.Contains("BattleHud")||n.Contains("CombatController")||n.Contains("Canvas")||n.Contains("GC.")||n.Contains("ScriptRunBehaviour")||n.Contains("Main Thread")||n.Contains("CPU Main")||n.Contains("Render Thread")||n.Contains("WaitForPresent")||n.Contains("Draw Calls")||n.Contains("Batches")||n.Contains("SetPass")||n.Contains("UGUI")||n.Contains("TextMeshPro")||n.Contains("Inl_")||n.Contains("RenderLoop"))
 .Distinct().OrderBy(x=>x);
return string.Join("\n",names);
