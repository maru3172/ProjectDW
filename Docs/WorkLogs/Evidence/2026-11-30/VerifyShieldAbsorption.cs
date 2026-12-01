using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;
using TMPro;
using UnityEngine;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
var hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>();
if(!c || !hud) throw new Exception("Battle scene required");
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
void Set(object owner,string property,object value)=>owner.GetType().GetProperty(property).SetValue(owner,value);
var refresh=c.GetType().GetMethod("Refresh",flags);
var labels=(TMP_Text[])hud.GetType().GetField("painterShieldLabels",flags).GetValue(hud);
var trails=(HealthDamageTrail[])hud.GetType().GetField("shieldTrails",flags).GetValue(hud);
var fills=(UnityEngine.UI.Image[])hud.GetType().GetField("shieldFills",flags).GetValue(hud);
var damageFills=(UnityEngine.UI.Image[])hud.GetType().GetField("shieldDamageFills",flags).GetValue(hud);
var report=new List<string>();
bool wasEnabled=c.enabled;
try
{
    c.enabled=false;
    for(int mode=0;mode<4;mode++)
    {
        c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
        Set(c.Model,"Phase",BattlePhase.Setup); c.Model.SetParty(new[]{0,3,6,9});
        c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
        Set(c.Model,"Round",2); c.Model.GetType().GetMethod("ResetRound",flags).Invoke(c.Model,null);
        Set(c.Model,"Phase",BattlePhase.Choose);
        for(int i=0;i<4;i++) { c.Model.SelectPainter(i); c.Model.Wait(); c.Model.CompletePlayerAction(); }
        int raw=c.Model.IncomingBeforeShield,slot=c.Model.DefenderIndex;
        if(raw<3) throw new Exception("Expected damaging fixture");
        int initial=mode==0 ? raw+4 : mode==1 ? raw-2 : raw;
        Set(c.Model.Defender,"Shield",initial);
        c.Stage.SetParty(c.Model.Palette,c.Model.Party); c.Stage.SetEncounter(c.Model); c.Stage.SetDefender(slot);
        refresh.Invoke(c,null);
        if(!labels[slot].gameObject.activeSelf || labels[slot].text!=$"보호막 {initial}" || fills[slot].rectTransform.anchorMax.x!=1) throw new Exception("Shield gain must display immediately at full capacity");
        var result=new TurnResult(null,TimingGrade.Miss,0,c.Model.IncomingDamage,0,false,false,c.Model.Defender.Color,0,actorIndex:slot);
        int hp=c.Model.Defender.Health; bool hit=false; string failure=null;
        c.GetType().GetField("defenseGrade",flags).SetValue(c,mode==3 ? (TimingGrade?)TimingGrade.Perfect : null);
        c.GetType().GetField("enemyStarted",flags).SetValue(c,Time.unscaledTimeAsDouble);
        c.SetPaused(false);
        c.StartCoroutine(c.Stage.PlayEnemyAction(c.Model.Intent,result,()=>c.EnemyElapsed,()=>c.AwaitingDefenseInput,()=>
        {
            var grade=(TimingGrade)c.GetType().GetMethod("OnEnemyImpact",flags).Invoke(c,new object[]{c.Model.Intent,result});
            int absorbed=mode==3 ? 0 : Math.Min(initial,raw),remaining=initial-absorbed;
            if(c.Model.Defender.Shield!=remaining || c.Model.Defender.Health!=hp-(mode==3 ? 0 : raw-absorbed)) failure="Incorrect absorption or HP overflow";
            if(labels[slot].text!=$"보호막 {remaining}") failure="Shield number did not update at contact";
            if(absorbed>0)
            {
                if(!trails[slot].HasTrail || Math.Abs(trails[slot].CurrentFraction-(double)remaining/initial)>.001 || trails[slot].TrailingFraction!=1) failure="Shield loss did not start exact pale gap";
                var effects=(IList)c.Stage.GetType().GetField("allyEffects",flags).GetValue(c.Stage);
                var effect=(Transform)effects[slot].GetType().GetField("Absorption").GetValue(effects[slot]);
                if(!effect.gameObject.activeInHierarchy || !damageFills[slot].gameObject.activeInHierarchy) failure="Shield break lost absorption or trail effect";
                var feedback=(TMP_Text[])hud.GetType().GetField("allyEffectLabels",flags).GetValue(hud);
                if(!feedback[slot].text.Contains($"보호막 {absorbed} 흡수")) failure="Absorption amount feedback missing";
            }
            else if(trails[slot].HasTrail) failure="Perfect block spent shield";
            hit=true; c.SetPaused(true); return grade;
        }));
        double deadline=UnityEditor.EditorApplication.timeSinceStartup+10;
        while(!hit)
        {
            if(c.Model.Defender.Shield!=initial || c.Model.Defender.Health!=hp) throw new Exception("Shield or HP changed before contact");
            if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Shield contact timed out");
            await Task.Delay(4);
        }
        if(failure!=null) throw new Exception(failure);
        var state=trails[slot]; double frozen=state.TrailingFraction;
        await Task.Delay(100);
        if(state.TrailingFraction!=frozen) throw new Exception("Paused shield trail moved");
        if(mode==1)
        {
            ((RectTransform)hud.GetType().GetField("pausePanel",flags).GetValue(hud)).gameObject.SetActive(false);
            ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-11-30/shield-break-trailing.png");
            await Task.Delay(100);
        }
        report.Add($"mode={mode}, raw={raw}, shield={initial}->{c.Model.Defender.Shield}, hp={hp}->{c.Model.Defender.Health}, trail={state.CurrentFraction:R}..{state.TrailingFraction:R}");
        c.StopAllCoroutines(); c.Stage.StopAllCoroutines(); c.SetPaused(false); await Task.Delay(1500); c.SetPaused(true);
        if(state.HasTrail || damageFills[slot].gameObject.activeSelf) throw new Exception("Shield trail did not finish");
        if(c.Model.Defender.Shield==0 && labels[slot].gameObject.activeSelf) throw new Exception("Broken shield gauge did not disappear after trail");
    }
    return new {result="PASS: immediate shield amount, partial/full absorption, HP overflow, perfect defense, exact pale loss interpolation, pause and expiry",cases=report.ToArray()};
}
finally { c.StopAllCoroutines(); c.Stage.StopAllCoroutines(); c.enabled=wasEnabled; c.SetPaused(true); }
