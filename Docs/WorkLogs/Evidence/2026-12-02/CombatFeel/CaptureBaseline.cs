using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
CombatController c=null;BattleHud h=null;
double deadline=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
 var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(formation && !c)formation.EnterBattle();
 if(UnityEditor.EditorApplication.timeSinceStartup>deadline)throw new Exception("Startup timeout");await Task.Delay(12);
}
int first=Time.frameCount;await Task.Delay(120);if(Time.frameCount<=first)throw new Exception("No advancing frames");
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
c.enabled=false;c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(false);
int captures=0;
foreach(var pigment in new[]{Pigment.Red,Pigment.Green,Pigment.Purple})
{
 var reaction=CombatModel.EvaluateReaction(pigment,70,pigment,30);
 var hit=new TurnResult(reaction.Recipe,TimingGrade.Perfect,18,0,0,false,false,pigment,0,100,AttackSource.Timed,PaintStrength.Strong,reaction,30,actorIndex:0);
 bool contact=false,done=false;
 IEnumerator Run(){yield return c.Stage.PlayPlayerEffect(hit,true,100,()=>contact=true);done=true;}
 c.Stage.StartCoroutine(Run());double limit=UnityEditor.EditorApplication.timeSinceStartup+10;
 while(!contact){if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception("Contact timeout");await Task.Delay(8);}
 await Task.Delay(110);c.SetPaused(true);((RectTransform)h.GetType().GetField("pausePanel",flags).GetValue(h)).gameObject.SetActive(false);
 h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);
 ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/CombatFeel/Before-"+pigment+".png");await Task.Delay(100);captures++;c.SetPaused(false);
 while(!done){if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception("Effect timeout");await Task.Delay(8);}
}
c.SetPaused(true);return new{captures,screen=new{Screen.width,Screen.height},startFrame=first,endFrame=Time.frameCount};
