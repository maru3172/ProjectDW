using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
using TMPro;
CombatController c=null;BattleHud hud=null;double startup=UnityEditor.EditorApplication.timeSinceStartup+18;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>())){var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(formation && !c)formation.EnterBattle();if(UnityEditor.EditorApplication.timeSinceStartup>startup)throw new Exception("battle startup timeout");await Task.Delay(20);}
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);
void Field(object o,string n,object value)=>o.GetType().GetField(n,flags).SetValue(o,value);
void Set(object o,string n,object value)=>o.GetType().GetProperty(n).SetValue(o,value);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
int checks=0;void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
var trace=new List<string>{"case,frame,phase,actions,selected,health,paint"};
void Sample(string name)=>trace.Add($"{name},{Time.frameCount},{c.Model.Phase},{c.Model.ActionsRemaining},{c.Model.SelectedPainterIndex},{c.Model.Target.Health},{c.Model.Target.PaintPercent}");
async Task Until(Func<bool> test,string reason,int seconds=18){double limit=UnityEditor.EditorApplication.timeSinceStartup+seconds;while(!test()){if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception(reason);if(c.AwaitingDefenseInput)Field(c,"defenseGrade",(TimingGrade?)TimingGrade.Perfect);await Task.Delay(8);}}
async Task Fresh(bool durable=true)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);c.enabled=false;Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.MistForest);c.Model.SetParty(new[]{0,3,6,9});c.Model.GetType().GetField("<EncounterSeed>k__BackingField",flags).SetValue(c.Model,0);c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.Choose);Set(c,"FocusedColor",-1);Set(c,"ActivePainterIndex",-1);Field(c,"specialAction",null);
 if(durable)foreach(var enemy in c.Model.Enemies)Set(enemy,"Health",500);
 Field(hud,"impactAge",2f);((TMP_Text)Read(hud,"impactLabel")).gameObject.SetActive(false);c.Stage.SetMap(MapId.MistForest);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(160);
}
void Resolve(){Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});}
async Task Photo(string name){c.Stage.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();hud.GetType().GetMethod("LateUpdate",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/Tactics/Brush/"+name+".png");await Task.Delay(140);c.Stage.SetPaused(false);}
bool originalEnabled=c.enabled;
try
{
 await Fresh();
 var cards=(UnityEngine.UI.Button[])Read(hud,"partyCards");var labels=(TMP_Text[])Read(hud,"chargeLabels");
 var slots=(UnityEngine.UI.Button[])Read(hud,"orderSlots");var dabs=(BrushPlanSlot[])Read(hud,"orderDabs");
 Check(cards[0].GetComponent<RectTransform>().anchorMin.x==cards[2].GetComponent<RectTransform>().anchorMin.x && cards[0].GetComponent<RectTransform>().anchorMin.y>cards[2].GetComponent<RectTransform>().anchorMin.y,"formation choices form a 2-by-2 palette, not an implied four-action row");
 Check(!labels[0].text.StartsWith("1 ") && !c.Planning,"formation ordinals removed; sketch is optional");
 ((UnityEngine.UI.Button)Read(hud,"orderToggle")).onClick.Invoke();
 Check(c.Planning && c.Model.ActionsRemaining==3,"opening a sketch is free");
 Check(c.AddPlannedAction(1) && c.AddPlannedAction(0) && c.AddPlannedAction(2),"pick an arbitrary yellow-red-blue brush order");
 string before=c.PlannedForecasts()[2];int hp=c.Model.Target.Health;
 Check(c.Model.ActionsRemaining==3 && c.Model.Target.Health==hp && c.Model.Target.PaintPercent==0,"sketching does not deliver paint, HP or action cost");
 Check(!c.AddPlannedAction(3),"only three available brush strokes may be sketched");
 var root=dabs[0].transform.parent.GetComponent<RectTransform>();var home=root.anchoredPosition;
 var data=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){pointerDrag=dabs[0].gameObject,delta=new Vector2(25,10)};
 dabs[0].OnBeginDrag(data);dabs[0].OnDrag(data);Check(root.anchoredPosition!=home,"drag visibly moves the pigment sketch");dabs[1].OnDrop(data);dabs[0].OnEndDrag(data);
 Check(c.PlannedActions[0].Painter==0 && c.PlannedActions[1].Painter==1 && c.PlannedForecasts()[2]!=before,"dropping a pigment swaps its order and immediately changes the resulting blend");
 Check(root.anchoredPosition==home && root.GetComponent<CanvasGroup>().blocksRaycasts && c.Model.ActionsRemaining==3,"drop restores position and hit-testing without spending an action");
 slots[1].onClick.Invoke();Check(c.PlannedActions.Count==2 && c.AddPlannedAction(1),"tap removes one dab and any remaining painter may be inserted");
 c.TogglePlanning();Check(!c.Planning && c.PlannedActions.Count==0 && c.Model.ActionsRemaining==3,"folding the sketch clears it freely");
 c.TogglePlanning();Set(c.Model.Painters[0],"Charge",100);Refresh();
 Check(c.AddPlannedAction(0,true) && c.AddPlannedAction(0,true) && !c.AddPlannedAction(0,true),"preview reserves two fifty-cost skills without overspending a third");
 Check(c.Model.Painters[0].Charge==100 && c.Model.ActionsRemaining==3,"reservation never spends live charge or actions");
 c.Back();Check(c.PlannedActions.Count==1,"back removes the last pigment rather than executing");c.TogglePlanning();c.TogglePlanning();
 Check(c.AddPlannedAction(0) && c.AddPlannedAction(1) && c.AddPlannedAction(2),"rebuild a brush sequence");
 ((UnityEngine.UI.Button)Read(hud,"attack")).onClick.Invoke();Check(c.Model.Phase==BattlePhase.Timing && c.Model.SelectedPainterIndex==0 && c.PlannedActions.Count==2,"next brush starts only the chosen head, not an automatic combo");
 Resolve();Check(c.Model.ActionsRemaining==2 && c.Model.Target.PaintPercent==30 && c.Model.Target.Health<hp,"real contact pays one action and applies normal damage and paint");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"first brush completes");Check(c.Planning && c.PlannedActions.Count==2 && !c.AwaitingAttackInput,"after impact the next brush waits for the player to reconsider");
 c.MovePlannedAction(1,0);Check(c.PlannedActions[0].Painter==2 && c.Model.ActionsRemaining==2,"remaining order can be changed after seeing real results");
 c.ChooseTarget(1);Check(c.PlannedActions[0].Target==0 && c.Model.TargetIndex==1,"target selection does not silently rewrite the sketched target");
 c.ExecutePlannedAction();Check(c.Model.TargetIndex==0 && c.Model.SelectedPainterIndex==2,"execution respects the displayed painter and target");Resolve();await Until(()=>c.Model.Phase==BattlePhase.Choose,"second stroke completes");
 c.EndPlayerTurn();Check(!c.Planning && c.PlannedActions.Count==0,"ending the turn clears unfinished sketches");
 await Fresh();c.TogglePlanning();Check(c.AddPlannedAction(0),"prepare a target-invalidated sketch");Set(c.Model.Target,"Health",0);int actions=c.Model.ActionsRemaining;c.ExecutePlannedAction();
 Check(c.Model.Phase==BattlePhase.Choose && c.Model.ActionsRemaining==actions && c.PlannedForecasts()[0].Contains("변경"),"a dead planned target is reported and never charged or retargeted");
 c.TogglePlanning();await Fresh(false);Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);Refresh();
 await Photo("Palette-FreeChoice");c.TogglePlanning();Check(c.AddPlannedAction(1) && c.AddPlannedAction(0) && c.AddPlannedAction(2),"natural boss scene accepts the same three-color sketch");
 await Photo("Sketch-BeforeSwap");c.MovePlannedAction(0,1);await Photo("Sketch-AfterSwap");
 Canvas.ForceUpdateCanvases();
 foreach(var label in labels.Concat((TMP_Text[])Read(hud,"orderLabels")))
 {float height=label.GetPreferredValues(label.text,label.rectTransform.rect.width,Mathf.Infinity).y;Check(height<=label.rectTransform.rect.height+.8f,"palette and sketch text fit their visible height: "+label.text);}
 return $"PASS: {checks} brush sketch assertions; optional palette, arbitrary order, real drag/drop and restored raycasts, changed blend forecast, free edits and reservations, one-stroke execution, post-hit replanning, explicit targets, dead-target rejection and grid/sketch text bounds.";
}
finally{c.Stage.SetPaused(false);c.SetPaused(false);c.enabled=originalEnabled;}