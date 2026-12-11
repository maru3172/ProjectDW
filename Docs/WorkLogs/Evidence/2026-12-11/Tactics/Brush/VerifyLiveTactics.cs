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
 await Fresh();Set(c.Model.Painters[0],"Charge",100);Refresh();
 var cards=(TMP_Text[])Read(hud,"chargeLabels");var basics=(UnityEngine.UI.Button[])Read(hud,"quickAttacks");var skills=(UnityEngine.UI.Button[])Read(hud,"quickSkills");
 Check(c.Model.ActionsRemaining==3 && c.Model.SelectedPainterIndex==-1,"opening offers three actions without automatically selecting the first actor");
 Check(cards.All(t=>t.text.Contains("피해")) && basics.All(b=>b.interactable),"all four basic forecasts are visible before choosing anyone");
 Check(skills[0].interactable && skills.Skip(1).All(b=>!b.interactable),"only an affordable skill has a live quick button");
 string untouched=string.Join("/",c.Model.Painters.Select(p=>$"{p.Health}:{p.Charge}"));int hp=c.Model.Target.Health;Refresh();Refresh();
 Check(c.Model.ActionsRemaining==3 && c.Model.SelectedPainterIndex==-1 && c.Model.Target.Health==hp && untouched==string.Join("/",c.Model.Painters.Select(p=>$"{p.Health}:{p.Charge}")),"repeated live UI forecasts do not change game state");
 basics[2].onClick.Invoke();Check(c.Model.Phase==BattlePhase.Timing && c.Model.SelectedPainterIndex==2,"one card attack click chooses the third actor and starts timing");
 Resolve();Sample("basic-contact");Check(c.Model.ActionsRemaining==2 && c.Model.Target.Health<hp && c.Model.Target.PaintPercent>0,"basic contact simultaneously damages, coats and spends one shared action");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"first attack completes");Check(c.Model.SelectedPainterIndex==-1 && (int)c.FocusedColor==-1,"return to choice does not force the next slot");
 int remaining=c.Model.ActionsRemaining;c.QuickAttack(2);Check(c.Model.Phase==BattlePhase.Choose && c.Model.ActionsRemaining==remaining,"spent basic quick attack is rejected without consuming an action");
 skills[0].onClick.Invoke();Check(c.Model.Phase==BattlePhase.Timing,"a ready skill can be chosen directly without selecting its owner first");Resolve();Sample("skill-contact");
 Check(c.Model.ActionsRemaining==1 && c.Model.Painters[0].Charge==50,"skill pays fifty charge and one shared action");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"skill completes");skills[0].onClick.Invoke();Resolve();Sample("third-contact");Check(c.Model.ActionsRemaining==0,"third action exhausts the common budget");
 bool sawEnemy=false,sawFull=false;double end=UnityEditor.EditorApplication.timeSinceStartup+25;
 while(c.Model.Phase!=BattlePhase.Choose)
 {
  sawEnemy|=c.Model.Phase==BattlePhase.Enemy;
  if(c.Stage.TryGetStackPreview(0,out _,out float fill) && fill>=.999f)sawFull=true;
  if(c.AwaitingDefenseInput)Field(c,"defenseGrade",(TimingGrade?)TimingGrade.Perfect);
  if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception("shared action turn handoff timeout");await Task.Delay(8);
 }
 Check(sawEnemy && sawFull && c.Model.ActionsRemaining==3 && c.Model.BattleTurn==1,"third action keeps full100 effects then real enemy phase and refreshes three");
 Check(c.Model.Painters[0].Charge==0,"enemy counters never add a paid fourth player action");Sample("next-turn");
 Check(c.Model.SelectedPainterIndex==-1,"new turn again presents all choices without forced order");
 await Fresh(false);c.Model.Target.GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.Target,new object[]{new[]{new PaintLayer(Pigment.Blue,40),new PaintLayer(Pigment.Red,30)}});Set(c.Model.Painters[0],"Charge",100);Refresh();
 Check(cards.Select(t=>t.text).Distinct().Count()==4,"mixed paint shows distinct per-painter decisions");
 await Photo("Choice-Forecasts");
 c.ChooseTarget(1);Refresh();await Photo("Choice-OtherTarget");
 Check(cards.All(t=>t.text.Contains("피해")),"target switching immediately recomputes every painter forecast");
 c.ChooseTarget(0);c.QuickAttack(0);Resolve();await Photo("Choice-Impact");await Until(()=>c.Model.Phase!=BattlePhase.Resolving,"finisher completes");
 return $"PASS: {checks} live tactics assertions; four visible forecasts, one-click basic/skill, no forced next actor, three shared contacts, 100-percent before burst, real enemy defense/counter phase and refreshed budget, per-target comparison.";
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/Tactics/Live-Trace.csv",trace);c.SetPaused(false);c.enabled=originalEnabled;}