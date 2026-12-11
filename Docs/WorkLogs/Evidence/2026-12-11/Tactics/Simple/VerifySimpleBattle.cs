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
async Task Photo(string name){c.Stage.SetPaused(true);((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);hud.GetType().GetMethod("StopTurnIntro",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();hud.GetType().GetMethod("LateUpdate",flags).Invoke(hud,null);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-11/Tactics/Simple/"+name+".png");await Task.Delay(140);c.Stage.SetPaused(false);}

bool originalEnabled=c.enabled;
try
{

 await Fresh();
 var cards=(UnityEngine.UI.Button[])Read(hud,"partyCards");var attack=(UnityEngine.UI.Button)Read(hud,"attack");var skill=(UnityEngine.UI.Button)Read(hud,"skill");var cycle=(UnityEngine.UI.Button)Read(hud,"brushCycle");
 int visible=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Count(b=>b.gameObject.activeInHierarchy && b.image && b.image.color.a>.1f);
 Check(visible==8,"only four painter cards plus attack, skill, brush change and end-turn are visible: "+visible);
 Check(!GameObject.Find("Brush sketch") && !GameObject.Find("Painter talent") && !GameObject.Find("Quick attack 0") && !GameObject.Find("Wait"),"no sketch slots, talent panel, nested attack buttons or wait box remain");
 Check(cards.All(b=>b.GetComponentsInChildren<UnityEngine.UI.Button>(true).Length==1),"each painter card is one simple choice, without nested action buttons");
 Check(!attack.interactable && !skill.interactable && c.Model.ActionsRemaining==3,"unselected actions are inactive");
 await Photo("Simple-Unselected");
 cards[0].onClick.Invoke();Check(c.Model.SelectedPainterIndex==0 && c.Model.Phase==BattlePhase.Choose && c.Model.ActionsRemaining==3,"a card selects a painter without accidentally attacking");
 Check(attack.interactable && ((TMP_Text)Read(hud,"attackLabel")).text=="찍기","selected painter exposes the common attack");
 string initialForecast=((TMP_Text[])Read(hud,"chargeLabels"))[0].text;
 cycle.onClick.Invoke();Check(c.Model.Brush==BrushStyle.Coat && c.Model.ActionsRemaining==3,"one brush button cycles to coating for free");
 Check(((TMP_Text)Read(hud,"attackLabel")).text=="덧칠" && ((TMP_Text[])Read(hud,"chargeLabels"))[0].text!=initialForecast,"actual attack name and all forecasts reflect brush change");
 cycle.onClick.Invoke();Check(c.Model.Brush==BrushStyle.Suppress,"same button selects suppression");cycle.onClick.Invoke();Check(c.Model.Brush==BrushStyle.Strike,"same button returns to strike");cycle.onClick.Invoke();
 await Photo("Simple-Selected");attack.onClick.Invoke();Check(c.Model.Phase==BattlePhase.Timing,"common attack begins selected painter timing");Resolve();
 Check(c.Model.Target.Health==494 && c.Model.Target.PaintPercent==45 && c.Model.ActionsRemaining==2,"coating contact applies damage and paint together");
 Check(c.LastJudgment.Contains("피해 +3"),"timing bonus text matches coating");
 Check(((TMP_Text)Read(hud,"impactLabel")).text.Contains("덧칠 +45%"),"coating gain is concise");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"coating completes");Check(c.Model.SelectedPainterIndex==-1 && !c.AwaitingAttackInput,"next painter is not forced and no queued action starts");
 Set(c.Model.Painters[0],"Charge",100);cards[0].onClick.Invoke();Check(!attack.interactable && skill.interactable,"spent basic still allows affordable skill through the same common button");
 skill.onClick.Invoke();Resolve();Check(c.Model.Painters[0].Charge==50 && c.Model.ActionsRemaining==1,"common skill pays fifty charge and one shared action");await Until(()=>c.Model.Phase==BattlePhase.Choose,"skill completes");
 await Fresh();Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();Set(c.Model,"Turn",0);foreach(var e in c.Model.Enemies)Set(e,"Health",500);c.Stage.SetEncounter(c.Model);Refresh();await Task.Delay(80);
 var links=(System.Collections.IList)Read(c.Stage,"coverLinks");Check(((Transform)links[0]).gameObject.activeSelf && ((Transform)links[2]).gameObject.activeSelf,"guardian exposes ground links to both neighbors");
 await Photo("Guardian-Before");c.ChooseBrush(BrushStyle.Suppress);c.ChooseTarget(1);c.QuickAttack(0);Resolve();
 Check(c.Model.Enemies[1].Stopped && ((TMP_Text)Read(hud,"impactLabel")).text.Contains("호위 해제"),"guardian break status and advantage appear at actual contact");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"guardian suppression completes");await Task.Delay(65);
 Check(!((Transform)links[0]).gameObject.activeSelf && !((Transform)links[2]).gameObject.activeSelf,"cover links vanish as adjacent attacks become open");
 c.ChooseTarget(0);c.ChooseBrush(BrushStyle.Strike);await Photo("Guardian-Opened");
 await Fresh();Set(c.Model,"Turn",2);Refresh();c.ChooseBrush(BrushStyle.Suppress);c.QuickAttack(0);Resolve();await Until(()=>c.Model.Phase==BattlePhase.Choose,"wash suppression completes");
 c.EndPlayerTurn();await Until(()=>((TMP_Text)Read(hud,"impactLabel")).text.Contains("색 보존"),"wash prevention cue at enemy contact");
 Check(c.Model.Enemies[0].PaintPercent==15,"cancelled wash preserves paint at the enemy impact");await Photo("Wash-Prevented");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"next turn after preventing wash");Check(c.Model.Enemies[0].PaintPercent==15 && c.Model.ActionsRemaining==3,"preserved paint really carries into refreshed next turn");
 await Fresh();Set(c.Model,"Turn",2);Refresh();c.ChooseBrush(BrushStyle.Coat);c.QuickAttack(0);Resolve();await Until(()=>c.Model.Phase==BattlePhase.Choose,"coating before wash completes");c.EndPlayerTurn();
 await Until(()=>((TMP_Text)Read(hud,"impactLabel")).text=="색 -25%","actual wash contact cue");Check(c.Model.Enemies[0].PaintPercent==20,"successful perfect block does not silently cancel paint wash");await Photo("Wash-Applied");
 await Until(()=>c.Model.Phase==BattlePhase.Choose,"washed next turn");Check(c.Model.Enemies[0].PaintPercent==20,"washed paint also persists into next turn");
 await Fresh(false);
 // Freeze production feedback, then inspect its actual mesh at known ages.
 c.Stage.SetPaused(true);object feedback=Read(c.Stage,"feedback");var ft=feedback.GetType();var shapeType=ft.Assembly.GetType("ProjectDW.Presentation.ImpactShape");
 void Invoke(string method,params object[] args)=>ft.GetMethod(method,flags).Invoke(feedback,args);
 object Emit(string shape,MixReaction reaction){Invoke("Clear");ft.GetMethod("EmitReaction",flags).Invoke(feedback,new object[]{Enum.Parse(shapeType,shape),((Transform)((System.Collections.IList)Read(c.Stage,"enemyRoots"))[0]).TransformPoint(new Vector3(0,1,-.35f)),Color.blue,reaction,1f,false});return Read(feedback,"lastEmitted");}
 float Number(object o,string n)=>(float)Read(o,n);
 void Age(object canvas,float age){Field(canvas,"Age",age);ft.GetMethod("Draw",flags).Invoke(feedback,new[]{canvas});}
 float Alpha(object canvas)=>((Mesh)Read(canvas,"Mesh")).colors.Max(x=>x.a);
 var mix=CombatModel.EvaluateReaction(Pigment.Blue,70,Pigment.Red,30);var pure=CombatModel.EvaluateReaction(Pigment.Red,70,Pigment.Red,30);
 foreach(string shape in new[]{"Wave","Flame","Scorch","Roots","Snare","Bloom","Drain","Pierce","Charge"})
 {
  object canvas=Emit(shape,mix);float burst=Number(canvas,"BurstLife"),life=Number(canvas,"Life");Check(life>burst && Number(canvas,"ResidualLife")>0,"flowing reaction has a residual life: "+shape);
  Age(canvas,burst-.0001f);var before=((Mesh)Read(canvas,"Mesh")).vertices;float first=Alpha(canvas);Age(canvas,burst+.0001f);var after=((Mesh)Read(canvas,"Mesh")).vertices;float second=Alpha(canvas);
  Check(after.Length==36 && after.SequenceEqual(before.Skip(before.Length-36))==false && Mathf.Abs(first-second)<.003f,"same continuous strands survive the burst boundary without a second explosion: "+shape);
  Age(canvas,life-.12f);float late=Alpha(canvas);Age(canvas,life-.03f);Check(Alpha(canvas)<late && Alpha(canvas)<second,"flow tapers and fades late: "+shape);
  Field(canvas,"Age",life-.01f);Invoke("Tick",.02f);Check(!((Transform)Read(canvas,"Root")).gameObject.activeSelf,"flow releases fixed pool slot at end: "+shape);
 }
 object mixed=Emit("Wave",mix);float bl=Number(mixed,"BurstLife");Age(mixed,bl+.1f);await Photo("Residual-Mixed");
 object pureCanvas=Emit("Flame",pure);Age(pureCanvas,Number(pureCanvas,"BurstLife")+.1f);Check(((Mesh)Read(pureCanvas,"Mesh")).vertexCount==60,"pure reaction keeps five strands instead of mixed three");await Photo("Residual-Pure");
 foreach(string shape in new[]{"Ward","Block","Parry","Strike","Skill"}){object canvas=Emit(shape,mix);Check(Number(canvas,"ResidualLife")==0 && Number(canvas,"Life")==Number(canvas,"BurstLife"),"defense and ordinary attack are not prolonged paint explosions: "+shape);}
 Invoke("Clear");int hp=c.Model.PlayerHealth,actions=c.Model.ActionsRemaining;for(int i=0;i<36;i++)Emit("Wave",mix);
 Check(((Array)Read(feedback,"bursts")).Length==12 && c.Model.PlayerHealth==hp && c.Model.ActionsRemaining==actions,"feedback reuses fixed twelve-slot pool without gameplay mutation");Invoke("Clear");
 c.Stage.SetPaused(false);await Fresh(false);Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();Set(c.Model,"Turn",0);c.Stage.SetEncounter(c.Model);Refresh();await Task.Delay(80);await Photo("Tactical-Palette");
 Canvas.ForceUpdateCanvases();foreach(var label in ((TMP_Text[])Read(hud,"chargeLabels")).Concat((TMP_Text[])Read(hud,"statusLabels")).Where(t=>t.gameObject.activeSelf))
 {float height=label.GetPreferredValues(label.text,label.rectTransform.rect.width,Mathf.Infinity).y;Check(height<=label.rectTransform.rect.height+.8f,"tactical text fits: "+label.text);}
 return $"PASS: {checks} live tactical/flow assertions; eight visible controls, one-button brush cycling, common attack/skill, simultaneous coating contact, real cover break, wash prevented/applied and next-turn carry, nine residual shapes and boundary/fade/release, pure/mixed, defense exclusions, fixed pool and text bounds.";
}
catch(Exception error){System.IO.File.WriteAllText("Docs/WorkLogs/Evidence/2026-12-11/Tactics/Simple/Live-Exception.txt",error.ToString());throw;}
finally{c.Stage.SetPaused(false);c.enabled=originalEnabled;}
