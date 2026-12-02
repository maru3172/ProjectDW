using System;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
using System.Reflection;
CombatController c=null; BattleHud h=null;
double deadline=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
    var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(formation && !c)formation.EnterBattle();
    if(UnityEditor.EditorApplication.timeSinceStartup>deadline)throw new Exception("Startup timeout");await Task.Delay(12);
}
c.enabled=false;c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.ChoosePainter(1);c.ChooseTarget(1);
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);
var rings=(System.Collections.IEnumerable)c.Stage.GetType().GetField("painterSelections",flags).GetValue(c.Stage);
Color actual=Color.clear;foreach(Transform ring in rings)if(ring.gameObject.activeInHierarchy)actual=ring.Find("Selection highlight").GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor");
await Task.Delay(300); Canvas.ForceUpdateCanvases(); h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null); Canvas.ForceUpdateCanvases();
ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/Selection/MagentaSelection.png");await Task.Delay(150);
return new {playerSelectionColor=ColorUtility.ToHtmlStringRGB(actual),screen=new{Screen.width,Screen.height},frame=Time.frameCount};

