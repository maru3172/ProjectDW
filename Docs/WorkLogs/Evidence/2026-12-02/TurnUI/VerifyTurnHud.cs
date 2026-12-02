using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ProjectDW.Combat;
using ProjectDW.UI;
using TMPro;
using UnityEngine;
CombatController c=null; BattleHud h=null;
double startup=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
    var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); if(formation && !c) formation.EnterBattle();
    if(UnityEditor.EditorApplication.timeSinceStartup>startup) throw new Exception("Battle startup timeout");
    await Task.Delay(12);
}
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
object Read(object owner,string name)=>owner.GetType().GetField(name,flags).GetValue(owner);
void Set(object owner,string name,object value)=>owner.GetType().GetProperty(name).SetValue(owner,value);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
var panel=(RectTransform)Read(h,"turnPanel"); var intro=(RectTransform)Read(h,"turnIntro");
var label=(TMP_Text)Read(h,"turnLabel"); var detail=(TMP_Text)Read(h,"turnDetail");
var main=(TMP_Text)Read(h,"turnIntroLabel"); var sub=(TMP_Text)Read(h,"turnIntroDetail");
var group=(CanvasGroup)Read(h,"turnIntroGroup");
int checks=0; var cases=new System.Collections.Generic.List<string>();
void Check(bool condition,string message){if(!condition) throw new Exception(message);checks++;}
async Task Photo(string name)
{
    ((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);
    ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/TurnUI/"+name+".png"); await Task.Delay(100);
}
bool wasEnabled=c.enabled;
try
{
    c.enabled=false; c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    Set(c.Model,"Phase",BattlePhase.Setup); c.Model.SetParty(new[]{0,3,6,9});
    c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
    Set(c.Model,"Phase",BattlePhase.Choose); c.Model.SelectPainter(0);
    c.Stage.SetParty(c.Model.Palette,c.Model.Party); c.Stage.SetEncounter(c.Model); c.SetPaused(false); Refresh();
    Check(panel.gameObject.activeSelf && label.text=="1턴" && detail.text.Contains("1라운드"),"Initial corner should show round one, turn one");
    Check(intro.gameObject.activeSelf && main.text=="1턴" && sub.text.Contains("플레이어"),"Initial player turn must announce centrally");
    Check(intro.GetComponentsInChildren<SketchbookBinding>(true).Length==1 && panel.GetComponentsInChildren<SketchbookBinding>(true).Length==1,"Both turn displays should have sketchbook binding");
    Check(main.color==ProjectDW.Presentation.Palette.Ink && sub.color==ProjectDW.Presentation.Palette.Wine && intro.Find("Sketchbook cover") && intro.Find("Next sketchbook sheet"),"The sketchbook should have readable ink, a cover, and a sheet underneath");
    Canvas.ForceUpdateCanvases();
    foreach(var text in new[]{label,detail,main,sub}) { text.ForceMeshUpdate(); Check(!text.isTextOverflowing,"Turn label clips: "+text.name); }
    Check(!group.blocksRaycasts && !group.interactable && intro.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).All(g=>!g.raycastTarget) && panel.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).All(g=>!g.raycastTarget),"Turn UI must not consume input");
    var corners=new Vector3[4]; panel.GetWorldCorners(corners);
    Check(corners[0].x>=0 && corners[2].x<Screen.width*.22f && corners[2].y<=Screen.height+1,"Persistent turn badge must stay at the left, clear of the action header");
    var initialPaper=(RectTransform)Read(h,"turnIntroPaper");
    Check(group.alpha==1 && initialPaper.localRotation==Quaternion.identity,"The first frame must show the open sketchbook without an entrance fold");
    float CenterX(RectTransform rect) => rect.TransformPoint(rect.rect.center).x;
    foreach(var text in new[]{label,detail,main,sub})
        Check(Mathf.Abs(CenterX(text.rectTransform)-CenterX((RectTransform)text.transform.parent))<.1f,"Text must be horizontally centered on its paper: "+text.name);
    Check(Mathf.Abs(CenterX(main.rectTransform)-CenterX(intro))<.1f && Mathf.Abs(CenterX(label.rectTransform)-CenterX(panel))<.1f,"Text and complete sketchbook must share a center");
    foreach(var rail in intro.GetComponentsInChildren<SketchbookBinding>(true).Concat(panel.GetComponentsInChildren<SketchbookBinding>(true)))
        Check(Mathf.Abs(CenterX((RectTransform)rail.transform)-CenterX((RectTransform)rail.transform.parent))<.1f,"Binding must align symmetrically with its book");
    for(int line=0;line<3;line++)
        Check(Mathf.Abs(CenterX((RectTransform)initialPaper.Find("Sketchbook ruled line "+line))-CenterX(initialPaper))<.1f,"Ruled lines must be centered on the page");
    double holdDeadline=UnityEditor.EditorApplication.timeSinceStartup+5;
    while((float)Read(h,"turnIntroAge")<.55f)
    { if(UnityEditor.EditorApplication.timeSinceStartup>holdDeadline) throw new Exception("Hold timeout"); await Task.Delay(10); }
    Check(group.alpha==1 && initialPaper.localRotation==Quaternion.identity,"The page must stay open and fully visible during its reading hold");
    double visibleDeadline=UnityEditor.EditorApplication.timeSinceStartup+5;
    while(group.alpha<.9f && intro.gameObject.activeSelf)
    { if(UnityEditor.EditorApplication.timeSinceStartup>visibleDeadline) throw new Exception("Announcement visibility timeout"); await Task.Delay(10); }
    Check(group.alpha>.9f && group.alpha<=1,"Central announcement should become clearly visible");
    c.SetPaused(true); float age=(float)Read(h,"turnIntroAge"),alpha=group.alpha;
    await Task.Delay(150); Check((float)Read(h,"turnIntroAge")==age && group.alpha==alpha,"Pause must freeze the announcement");
    await Photo("turn-sketchbook-center"); c.SetPaused(false);
    Check(!((TMP_Text)Read(h,"actionFocus")).transform.parent.gameObject.activeSelf,"Selection target header must be hidden during player choice");
    float before=(float)Read(h,"turnIntroAge");
    c.ChoosePainter(1); c.ChooseTarget(1); c.ToggleSound(); c.ToggleSound(); Refresh();
    Check((float)Read(h,"turnIntroAge")==before,"Selection and ordinary refresh must not restart the announcement");
    double pageDeadline=UnityEditor.EditorApplication.timeSinceStartup+5;
    while((float)Read(h,"turnIntroAge")<1.75f && intro.gameObject.activeSelf)
    { if(UnityEditor.EditorApplication.timeSinceStartup>pageDeadline) throw new Exception("Page departure timeout"); await Task.Delay(10); }
    var paper=(RectTransform)Read(h,"turnIntroPaper");
    Check(intro.gameObject.activeSelf && group.alpha>.01f && group.alpha<.99f,"The slower page should fade while turning");
    Check(intro.anchoredPosition.sqrMagnitude<.001f && Quaternion.Angle(Quaternion.identity,paper.localRotation)>45 && paper.pivot.y==1,"The page must fold strongly around its top edge without floating diagonally");
    Check(Mathf.Abs(Mathf.DeltaAngle(paper.localEulerAngles.y,0))<.01f && Mathf.Abs(Mathf.DeltaAngle(paper.localEulerAngles.z,0))<.01f,"The turn must not add sideways or diagonal tilt");
    var binding=intro.GetComponentInChildren<SketchbookBinding>(true);
    Check(!binding.transform.IsChildOf(paper) && binding.transform.localRotation==Quaternion.identity,"Binding must stay fixed while only the sheet turns");
    var sheetCorners=new Vector3[4]; paper.GetWorldCorners(sheetCorners);
    Check(Mathf.Abs(sheetCorners[1].y-sheetCorners[2].y)<.1f,"The sketchbook hinge must remain horizontal");
    c.SetPaused(true); var pagePosition=intro.anchoredPosition; var pageRotation=paper.localRotation;
    await Task.Delay(100); Check(intro.anchoredPosition==pagePosition && paper.localRotation==pageRotation,"Pause must freeze the page turn too");
    await Photo("turn-sketchbook-departure"); c.SetPaused(false);
    double fadeDeadline=UnityEditor.EditorApplication.timeSinceStartup+5;
    while(intro.gameObject.activeSelf)
    { if(UnityEditor.EditorApplication.timeSinceStartup>fadeDeadline) throw new Exception("Announcement did not fade out"); await Task.Delay(10); }
    Check(!intro.gameObject.activeSelf && panel.gameObject.activeSelf && label.text=="1턴","Center should expire while the current turn stays on the left");
    await Photo("turn-sketchbook-corner"); cases.Add("sketchbook center and left, fixed binding, readable hold then slower single-axis fold, fade, pause, no input capture or clipping");

    c.Model.SelectPainter(0); c.Model.Wait(); c.Model.CompletePlayerAction(); Refresh();
    Check(!intro.gameObject.activeSelf && label.text=="1턴","Another ordinary action is still the same turn");
    Set(c.Model.Painters[0],"Charge",100); c.Model.SelectPainter(0);
    Check(c.Model.BeginTiming(true) && c.Model.TryResolve(TimingGrade.Good,out _,AttackSource.Skill) && c.Model.CompletePlayerAction(),"Exercise a skill from an already acted painter"); Refresh();
    Check(!intro.gameObject.activeSelf && label.text=="1턴","Extra skill must not replay the turn announcement");
    for(int i=1;i<4;i++){c.Model.SelectPainter(i); c.Model.Wait(); c.Model.CompletePlayerAction();}
    Check(c.Model.EndPlayerTurn(),"End the ordinary/skill selection window"); Refresh();
    Check(!intro.gameObject.activeSelf && label.text=="1턴" && detail.text.Contains("적 차례"),"Enemy actions must retain the number and show whose turn it is");
    while(c.Model.Phase==BattlePhase.Enemy){c.Model.ApplyEnemyAction(TimingGrade.Miss); c.Model.CompleteResolution();}
    Refresh(); Check(label.text=="2턴" && main.text=="2턴" && intro.gameObject.activeSelf,"A completed enemy phase must announce the actual next player turn");
    cases.Add("same-turn ordinary/extra skill does not replay; enemy phase retains turn one; next actual player turn announces two");

    c.ChoosePainter(0); c.Proceed();
    Check(c.Model.Phase==BattlePhase.Timing && !intro.gameObject.activeSelf && panel.gameObject.activeSelf,"Timing input must hide the center immediately without losing the corner");
    c.GetType().GetField("timingStarted",flags).SetValue(c,Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);
    c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
    c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});
    double deadline=UnityEditor.EditorApplication.timeSinceStartup+15;
    while(c.Model.Phase==BattlePhase.Resolving || c.Model.Phase==BattlePhase.Timing){if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Ordinary action timeout"); await Task.Delay(4);}
    Check(!intro.gameObject.activeSelf && label.text=="2턴","Returning to Choose after combat must not replay the banner");
    foreach(var enemy in c.Model.Enemies) Set(enemy,"Health",0); Set(c.Model.Target,"Health",1);
    c.Model.SelectPainter(1); c.Model.BeginTiming(); c.Model.TryResolve(TimingGrade.Good,out _); c.Model.CompletePlayerAction(); Refresh();
    Check(c.Model.Phase==BattlePhase.RoundCleared && !intro.gameObject.activeSelf,"Round-complete overlay should own the center");
    c.Proceed(); Check(c.Model.Round==2 && label.text=="3턴" && detail.text.Contains("2라운드") && intro.gameObject.activeSelf,"New round must continue the battle count at turn three");
    cases.Add("timing/resolve hides center; new round announces round two, cumulative turn three");

    Set(c.Model,"Phase",BattlePhase.Lost); Refresh(); c.Restart(false);
    Check(c.Model.Round==1 && c.Model.Turn==0 && intro.gameObject.activeSelf && main.text=="1턴","Retry with the same numerical turn must still announce a new encounter");
    Set(c.Model,"BattleTurn",122); Refresh(); Canvas.ForceUpdateCanvases();
    Check(label.text=="123턴" && main.text=="123턴","Turn display must remain one-based with multiple digits");
    foreach(var text in new[]{label,detail,main,sub}) { text.ForceMeshUpdate(); Check(!text.isTextOverflowing,"Multi-digit turn label clips: "+text.name); }
    Set(c.Model,"Phase",BattlePhase.Setup); Refresh();
    Check(!panel.gameObject.activeSelf && !intro.gameObject.activeSelf,"Setup must not retain combat turn UI");
    cases.Add("retry/encounter identity, multi-digit text, setup cleanup");
    return new {result="PASS: turn-start center and persistent-left HUD",checks,cases=cases.ToArray()};
}
finally { c.StopAllCoroutines(); c.Stage.StopAllCoroutines(); c.enabled=wasEnabled; c.SetPaused(true); }


