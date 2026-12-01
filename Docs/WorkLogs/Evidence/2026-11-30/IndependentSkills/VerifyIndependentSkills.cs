using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
CombatController c=null; BattleHud hud=null;
double startup=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
    var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); if(f && !c) f.EnterBattle();
    if(UnityEditor.EditorApplication.timeSinceStartup>startup) throw new Exception("Battle startup timeout");
    await Task.Delay(12);
}
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
void Set(object owner,string property,object value)=>owner.GetType().GetProperty(property).SetValue(owner,value);
object Read(object owner,string field)=>owner.GetType().GetField(field,flags).GetValue(owner);
var refresh=c.GetType().GetMethod("Refresh",flags);
var skill=(UnityEngine.UI.Button)Read(hud,"skill");
var attack=(UnityEngine.UI.Button)Read(hud,"attack");
var wait=(UnityEngine.UI.Button)Read(hud,"wait");
var end=(UnityEngine.UI.Button)Read(hud,"endTurn");
var cards=(UnityEngine.UI.Button[])Read(hud,"partyCards");
var bars=(UnityEngine.UI.Image[])Read(hud,"chargeFills");
var skillText=(TMP_Text)Read(hud,"skillLabel");
var report=new List<string>();
async Task Photo(string name)
{
    ((RectTransform)Read(hud,"pausePanel")).gameObject.SetActive(false);
    ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-11-30/IndependentSkills/"+name+".png");
    await Task.Delay(100);
}
void Prepare(int mode)
{
    c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    Set(c.Model,"Phase",BattlePhase.Setup); c.Model.SetParty(new[]{0,3,6,9});
    c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
    Set(c.Model,"Round",3); c.Model.GetType().GetMethod("ResetRound",flags).Invoke(c.Model,null);
    Set(c.Model,"Phase",BattlePhase.Choose);
    Set(c.Model.Painters[0],"Charge",mode==0 || mode==1 ? 100 : 50);
    int spent=mode==2 || mode==3 ? 4 : mode==1 || mode==4 ? 1 : 0;
    for(int i=0;i<spent;i++) { c.Model.SelectPainter(i); c.Model.Wait(); c.Model.CompletePlayerAction(); }
    c.GetType().GetField("usingSkill",flags).SetValue(c,false);
    hud.GetType().GetField("impactAge",flags).SetValue(hud,2f);
    hud.GetType().GetField("spreadAge",flags).SetValue(hud,2f);
    ((TMP_Text)Read(hud,"impactLabel")).gameObject.SetActive(false);
    foreach(var label in (TMP_Text[])Read(hud,"spreadLabels")) label.gameObject.SetActive(false);
    foreach(var label in (TMP_Text[])Read(hud,"allyEffectLabels")) label.gameObject.SetActive(false);
    var ages=(float[])Read(hud,"allyEffectAges"); for(int i=0;i<ages.Length;i++) ages[i]=2;
    c.Stage.SetParty(c.Model.Palette,c.Model.Party); c.Stage.SetEncounter(c.Model); c.SetPaused(false);
    c.ChoosePainter(0); refresh.Invoke(c,null);
}
async Task FinishTiming()
{
    if(c.Model.Phase!=BattlePhase.Timing) throw new Exception("Input did not start timing");
    c.GetType().GetField("timingStarted",flags).SetValue(c,Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);
    c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
    c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});
    double deadline=UnityEditor.EditorApplication.timeSinceStartup+20;
    while(c.Model.Phase==BattlePhase.Timing || c.Model.Phase==BattlePhase.Resolving)
    {
        if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Presentation timeout");
        await Task.Delay(4);
    }
}
async Task Cast(int expectedCharge,int expectedActions)
{
    if(!skill.interactable || !skillText.text.Contains("비용 50")) throw new Exception("Ready skill UI does not expose its fifty cost");
    Canvas.ForceUpdateCanvases(); skillText.ForceMeshUpdate(); if(skillText.isTextOverflowing) throw new Exception("Skill cost label clips");
    skill.onClick.Invoke(); await FinishTiming();
    if(c.Model.Painters[0].Charge!=expectedCharge || c.Model.ActionsRemaining!=expectedActions || Math.Abs(bars[0].rectTransform.anchorMax.x-expectedCharge/100f)>.001) throw new Exception("Cost, remaining gauge or action budget changed incorrectly");
}
bool wasEnabled=c.enabled;
try
{
    c.enabled=false;
    Prepare(0);
    await Cast(50,4); await Photo("remaining-fifty");
    c.ChoosePainter(0); await Cast(0,4);
    if(!c.Model.CanAct(0) || !attack.interactable) throw new Exception("Two skills consumed the ordinary attack");
    attack.onClick.Invoke(); await FinishTiming();
    if(!c.Model.HasActed(0) || c.Model.ActionsRemaining!=3) throw new Exception("Ordinary attack should remain once after the skills");
    report.Add("unused actor: skill100->50->0, normal actions4->4->4, then ordinary attack consumes one");

    Prepare(1);
    if(!c.Model.HasActed(0) || attack.interactable || wait.interactable || !cards[0].interactable) throw new Exception("Completed actor selection does not distinguish skill and ordinary action");
    await Photo("acted-skill-ready");
    await Cast(50,3); c.ChoosePainter(0); await Cast(0,3);
    if(cards[0].interactable || c.Model.CanUseSkill(0)) throw new Exception("Spent actor with zero gauge should no longer be selectable");
    report.Add("acted actor: card selectable for two skills; attack/wait disabled; normal actions stay3");

    Prepare(2);
    if(c.Model.Phase!=BattlePhase.Choose || !end.gameObject.activeSelf || attack.gameObject.activeSelf || wait.gameObject.activeSelf || !skill.interactable) throw new Exception("Last-action skill opportunity or end-turn UI missing");
    await Photo("last-action-skill-or-end");
    end.onClick.Invoke();
    if(c.Model.Phase!=BattlePhase.Enemy || c.Model.Painters[0].Charge!=50 || skill.interactable) throw new Exception("End turn should preserve fifty and reject enemy-turn casting");
    c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    report.Add("all ordinary actions spent: explicit end turn preserves50 and starts enemies");

    Prepare(3); await Cast(0,0);
    if(c.Model.Phase!=BattlePhase.Enemy) throw new Exception("Last paid skill should start enemies when no other action remains");
    c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    report.Add("all ordinary actions spent: final50-cost skill works and then starts enemies");

    Prepare(4); Set(c.Model.Painters[0],"Charge",49); refresh.Invoke(c,null); c.UseSkill();
    if(skill.interactable || c.Model.Phase!=BattlePhase.Choose || c.Model.Painters[0].Charge!=49) throw new Exception("Insufficient charge was accepted");
    Set(c.Model.Painters[0],"Health",0); Set(c.Model.Painters[0],"Charge",100); refresh.Invoke(c,null); c.UseSkill();
    if(cards[0].interactable || skill.interactable || c.Model.Phase!=BattlePhase.Choose) throw new Exception("Dead actor skill was accepted");
    report.Add("49-cost rejection and dead-actor rejection preserve Choose without an action");
    return new {result="PASS: live button/selection, fifty-cost gauge, independent normal actions, acted actor skills, last-action skill/end turn, insufficient/dead guards",cases=report.ToArray()};
}
finally { c.StopAllCoroutines(); c.Stage.StopAllCoroutines(); c.enabled=wasEnabled; c.SetPaused(true); }
