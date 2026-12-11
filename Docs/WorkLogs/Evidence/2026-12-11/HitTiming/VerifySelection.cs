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
async Task Until(Func<bool> test,string reason,int seconds=18){double limit=UnityEditor.EditorApplication.timeSinceStartup+seconds;while(!test()){if(c.AwaitingAttackInput && c.AttackElapsed>=c.AttackTargetSeconds-.050)c.Proceed();if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception(reason);if(c.AwaitingDefenseInput)Field(c,"defenseGrade",(TimingGrade?)TimingGrade.Perfect);await Task.Delay(8);}}
async Task Fresh(int id=0)
{
 c.StopAllCoroutines();c.Stage.StopAllCoroutines();((AttackBeatTiming)Read(c,"attackBeat")).Cancel();c.SetPaused(true);c.enabled=false;Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.MistForest);c.Model.SetParty(new[]{id,(id+1)%18,(id+2)%18,(id+3)%18});c.Model.GetType().GetField("<EncounterSeed>k__BackingField",flags).SetValue(c.Model,0);c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.Choose);Set(c,"FocusedColor",-1);Set(c,"ActivePainterIndex",-1);Field(c,"specialAction",null);
 foreach(var enemy in c.Model.Enemies)Set(enemy,"Health",500);
 Field(hud,"impactAge",2f);((TMP_Text)Read(hud,"impactLabel")).gameObject.SetActive(false);c.Stage.SetMap(MapId.MistForest);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(160);
}
void Resolve(){Field(c,"timingStarted",Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});}
async Task Photo(string name){c.Stage.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();hud.GetType().GetMethod("LateUpdate",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/HitTiming/Card-"+name+".png");await Task.Delay(140);c.Stage.SetPaused(false);}



bool wasEnabled=c.enabled;
try
{
 await Fresh();var cards=(UnityEngine.UI.Button[])Read(hud,"partyCards");var marks=(UnityEngine.UI.Image[])Read(hud,"cardSelectionMarks");var outlines=(UnityEngine.UI.Outline[])Read(hud,"cardOutlines");
 Check(marks.All(m=>!m.gameObject.activeSelf && !m.raycastTarget),"no selection mark at start; decorative marks never intercept input");
 Set(c.Model.Painters[1],"Charge",100);Set(c.Model.Painters[2],"Charge",100);Refresh();
 cards[3].onClick.Invoke();await Task.Delay(85);
 Check(marks[3].gameObject.activeSelf && marks.Where((m,i)=>i!=3).All(m=>!m.gameObject.activeSelf),"yellow painter selection uses exactly one visible mark");
 Check(outlines[3].effectDistance.x==4 && outlines[3].effectColor.r>.9f && outlines[3].effectColor.b>.5f && outlines[3].effectColor.g<.3f,"selected border uses bright pink distinct from native colour");
 Check(cards[3].transform.localScale.x>1.005f && cards[3].transform.localScale.x<=1.031f,"selection briefly rises within bounded scale");await Photo("Selected-Yellow");
 cards[1].onClick.Invoke();await Task.Delay(130);
 Check(marks[1].gameObject.activeSelf && !marks[3].gameObject.activeSelf && cards[3].transform.localScale.x<1.006f,"selection highlight moves and old card settles");
 Check(outlines[1].effectColor.r>.9f && outlines[1].effectColor.g<.3f && outlines[2].effectColor.g>.7f && outlines[2].effectColor.r<.4f,"ready-selected is pink while other ready painter retains teal");
 Check(((UnityEngine.UI.Image[])Read(hud,"chargeFills"))[1].color.g>.7f,"selected skill resource still retains its own colour");await Photo("Selected-Ready");
 int actions=c.Model.ActionsRemaining;Check(actions==3 && c.Model.Painters[1].Charge==100 && c.Model.Painters[2].Charge==100,"selection and animation spend no action or charge");
 cards[2].onClick.Invoke();await Task.Delay(35);c.SetPaused(true);var frozen=cards[2].transform.localScale;await Task.Delay(140);Check(cards[2].transform.localScale==frozen,"pause freezes selection animation");c.SetPaused(false);await Task.Delay(140);
 Rect Bounds(UnityEngine.UI.Button button){var points=new Vector3[4];button.GetComponent<RectTransform>().GetWorldCorners(points);float pad=4*((Canvas)Read(hud,"canvas")).scaleFactor;return Rect.MinMaxRect(points.Min(p=>p.x)-pad,points.Min(p=>p.y)-pad,points.Max(p=>p.x)+pad,points.Max(p=>p.y)+pad);}
 for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)Check(!Bounds(cards[i]).Overlaps(Bounds(cards[j])),"expanded selected border does not overlap another card");
 c.EndPlayerTurn();Check(marks.All(m=>!m.gameObject.activeSelf),"enemy turn clears user selection highlights");
 await Fresh();Set(c.Model.Painters[1],"Charge",100);c.QuickAttack(1);Check(marks[1].gameObject.activeSelf,"selected card remains marked during timing");Resolve();await Until(()=>c.Model.Phase==BattlePhase.Choose,"basic attack completion");
 cards[1].onClick.Invoke();Check(c.Model.HasActed(1) && marks[1].gameObject.activeSelf && !((UnityEngine.UI.Button)Read(hud,"attack")).interactable && ((UnityEngine.UI.Button)Read(hud,"skill")).interactable,"spent basic painter is still clearly selected for an available skill");
 Check(cards.All(card=>card.GetComponentsInChildren<UnityEngine.UI.Button>(true).Length==1),"selection feedback adds no nested buttons");
 int count=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Count(b=>b.gameObject.activeInHierarchy && b.image && b.image.color.a>.1f);Check(count==7,"visible action count remains seven");
 Canvas.ForceUpdateCanvases();foreach(var label in (TMP_Text[])Read(hud,"chargeLabels"))Check(label.GetPreferredValues(label.text,label.rectTransform.rect.width,Mathf.Infinity).y<=label.rectTransform.rect.height+.8f,"selection preserves card text bounds");
 await Photo("Selected-AfterBasic");return $"PASS: {checks} selected-card checks; ordinary/ready/spent-basic,exactly one mark,priority colours,pop/free selection,pause,nonoverlap,no new controls,text bounds and enemy-turn clearing.";
}
finally{c.Stage.SetPaused(false);c.SetPaused(false);c.enabled=wasEnabled;}
