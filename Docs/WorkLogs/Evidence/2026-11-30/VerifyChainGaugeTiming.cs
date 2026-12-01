using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;

CombatController c=null; BattleHud hud=null;
double startup=UnityEditor.EditorApplication.timeSinceStartup+10;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
    var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); if(f && !c) f.EnterBattle();
    if(UnityEditor.EditorApplication.timeSinceStartup>startup) throw new Exception("Battle startup timeout");
    await Task.Delay(12);
}
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
void Set(object owner,string property,object value) => owner.GetType().GetProperty(property).SetValue(owner,value);
string Paint(EnemyState enemy) => string.Join("|",enemy.PaintLayers.Select(l=>$"{l.Color}:{l.Percent:R}"));
void Layers(EnemyState enemy,params PaintLayer[] values) => enemy.GetType().GetMethod("SetPaintLayers",flags).Invoke(enemy,new object[]{values});
var refresh=c.GetType().GetMethod("Refresh",flags);
var report=new List<string>();
async Task Case(int mode)
{
    bool chain=mode==3 || mode==5 || mode==6;
    int actor=chain ? 9 : 2;
    c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    Set(c.Model,"Phase",BattlePhase.Setup);
    c.Model.SetParty(new[]{actor,(actor+1)%18,(actor+2)%18,(actor+3)%18});
    c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
    Set(c.Model,"Round",chain ? 3 : 2);
    c.Model.GetType().GetMethod("ResetRound",flags).Invoke(c.Model,null);
    Set(c.Model,"Phase",BattlePhase.Choose); c.Model.SelectPainter(0);
    c.GetType().GetField("usingSkill",flags).SetValue(c,false);
    if(mode==6) Layers(c.Model.Target,new PaintLayer(Pigment.Red,40),new PaintLayer(Pigment.Blue,20),new PaintLayer(Pigment.Yellow,10),new PaintLayer(Pigment.Blue,20));
    else if(chain) Layers(c.Model.Target,new PaintLayer(Pigment.Red,30),new PaintLayer(Pigment.Blue,30),new PaintLayer(Pigment.Yellow,30));
    else Layers(c.Model.Target,new PaintLayer(Pigment.Red,90));
    if(mode==1 || mode==2) Layers(c.Model.Enemies[1],new PaintLayer(Pigment.Blue,85));
    if(mode==2)
    {
        var native=CombatModel.EvaluateReaction(Pigment.Red,90,Pigment.Red,30);
        Set(c.Model.Enemies[1],"Health",Math.Max(3,(int)Math.Ceiling(native.Damage*.5))+1);
    }
    if(mode==4) Set(c.Model.Target,"Health",1);
    // Each case replaces the encounter directly; discard feedback belonging to the prior fixture.
    hud.GetType().GetField("impactAge",flags).SetValue(hud,2f);
    hud.GetType().GetField("spreadAge",flags).SetValue(hud,2f);
    ((TMPro.TMP_Text)hud.GetType().GetField("impactLabel",flags).GetValue(hud)).gameObject.SetActive(false);
    foreach(var label in (TMPro.TMP_Text[])hud.GetType().GetField("spreadLabels",flags).GetValue(hud)) label.gameObject.SetActive(false);
    foreach(var label in (TMPro.TMP_Text[])hud.GetType().GetField("allyEffectLabels",flags).GetValue(hud)) label.gameObject.SetActive(false);
    var ages=(float[])hud.GetType().GetField("allyEffectAges",flags).GetValue(hud);
    for(int i=0;i<ages.Length;i++) ages[i]=2;
    c.Stage.SetParty(c.Model.Palette,c.Model.Party); c.Stage.SetEncounter(c.Model); refresh.Invoke(c,null);
    var badges=(RectTransform[])hud.GetType().GetField("stackBadges",flags).GetValue(hud);
    var original=c.Model.Enemies.Select(Paint).ToArray();
    var lastPaint=(string[])original.Clone();
    var hp=c.Model.Enemies.Select(e=>e.Health).ToArray();
    string failure=null; int contacts=0,secondary=0,hidden=0,fullPreviews=0; bool captured=false,stalled=false;
    var fullAt=Enumerable.Repeat(-1d,hp.Length).ToArray();
    var burstSeen=new bool[hp.Length]; int consumed=0;
    var stackTexts=(TMPro.TMP_Text[])hud.GetType().GetField("stackLabels",flags).GetValue(hud);
    if(mode==6)
    {
        string text=System.Text.RegularExpressions.Regex.Replace(stackTexts[0].text,"<[^>]*>","");
        if(text.Contains("→") || !text.Contains("빨강 40%") || !text.Contains("노랑 10%") || text.IndexOf("파랑 20%")>=text.IndexOf("노랑 10%") || text.LastIndexOf("파랑 20%")<=text.IndexOf("노랑 10%")) throw new Exception("HUD must preserve R40/B20/Y10/B20 without arrows or merging");
        stackTexts[0].ForceMeshUpdate();
        if(stackTexts[0].isTextOverflowing) throw new Exception("Ordered paint entries are clipped");
        ((RectTransform)hud.GetType().GetField("pausePanel",flags).GetValue(hud)).gameObject.SetActive(false);
        ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-11-30/ordered-paint-percentages.png");
        await Task.Delay(100);
    }
    var fills=(UnityEngine.UI.Image[])hud.GetType().GetField("paintFills",flags).GetValue(hud);
    void Observe()
    {
        for(int i=0;i<hp.Length;i++)
        {
            bool hit=c.Model.Enemies[i].Health<hp[i];
            var paint=Paint(c.Model.Enemies[i]);
            if(paint!=lastPaint[i] && !hit) failure="paint changed outside a recipient hit";
            if(hit)
            {
                contacts++; if(i>0) secondary++;
                if(i==0 && hp.Length>1 && secondary==0 && Paint(c.Model.Enemies[1])!=original[1]) failure="secondary paint changed at primary hit";
                if(c.Stage.IsStackHidden(i))
                {
                    hidden++;
                    if(mode==3 && hidden==1) ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-11-30/burst-after-full-stack.png");
                    if(!burstSeen[i])
                    {
                        if(fullAt[i]<0) failure=$"first burst did not show a full gauge: mode={mode}, target={i}";
                        consumed++; burstSeen[i]=true; fullAt[i]=-1;
                    }
                    else if(c.Stage.TryGetStackPreview(i,out _,out _)) failure="follow-up burst refilled the gauge";
                    if(badges[i].gameObject.activeSelf) failure="burst gauge was visible during recipient effect";
                    var visuals=(IList)c.Stage.GetType().GetField("paintVisuals",flags).GetValue(c.Stage);
                    var ring=(Transform)visuals[i].GetType().GetField("Ring").GetValue(visuals[i]);
                    if(ring.gameObject.activeSelf) failure="world stack ring visible during burst";
                }
                if(!c.Model.Enemies[i].Alive && badges[i].gameObject.activeSelf) failure="dead target redisplayed stacks";
                hp[i]=c.Model.Enemies[i].Health;
            }
            lastPaint[i]=paint;
        }
    }
    c.Changed+=Observe;
    try
    {
        c.Model.BeginTiming(); c.Stage.BeginPlayerSwing(c.Model.SelectedPainter.Color,c.Model.Intent,0);
        c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
        c.GetType().GetField("timingStarted",flags).SetValue(c,Time.unscaledTimeAsDouble);
        c.SetPaused(false); c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});
        if(!c.Model.Enemies.Select(Paint).SequenceEqual(original)) throw new Exception("paint applied before effects started");
        double deadline=UnityEditor.EditorApplication.timeSinceStartup+22;
        while(c.Model.Phase==BattlePhase.Resolving || c.Model.Phase==BattlePhase.Timing)
        {
            if(failure!=null) throw new Exception(failure);
            if(fullPreviews==0 && contacts==0)
            {
                var drops=(List<Transform>)c.Stage.GetType().GetField("droplets",flags).GetValue(c.Stage);
                var accents=(Dictionary<string,Transform>)c.Stage.GetType().GetField("reactionAccents",flags).GetValue(c.Stage);
                if(drops.Exists(drop=>drop.gameObject.activeSelf) || accents.Values.Any(accent=>accent.gameObject.activeSelf))
                    throw new Exception("Reaction particles appeared before the first full gauge");
            }
            if(mode==5 && !stalled && c.Stage.TryGetStackPreview(0,out _,out float growing) && growing<1)
            { stalled=true; System.Threading.Thread.Sleep(350); } // Deliberate test-only long frame.
            for(int targetIndex=0;targetIndex<hp.Length;targetIndex++) if(burstSeen[targetIndex])
                if(c.Stage.TryGetStackPreview(targetIndex,out _,out _) || !c.Stage.IsStackHidden(targetIndex) || badges[targetIndex].gameObject.activeSelf)
                    throw new Exception("Gauge reappeared before all effects finished");
            for(int targetIndex=0;targetIndex<hp.Length;targetIndex++) if(c.Stage.TryGetStackPreview(targetIndex,out var preview,out float fill) && fill>=.9999f && fills[targetIndex].rectTransform.anchorMax.x>=.9999f && badges[targetIndex].gameObject.activeSelf && fullAt[targetIndex]<0)
            { fullAt[targetIndex]=Time.unscaledTimeAsDouble; fullPreviews++;
                if(stackTexts[targetIndex].text!="100% / 100%") throw new Exception("Full gauge changed into a color/effect name");
                if(mode==3 && !captured) { captured=true; ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-11-30/full-stack-first.png"); }
            }
            if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("stack timing timeout");
            await Task.Delay(4);
        }
        if(failure!=null) throw new Exception(failure);
        if(contacts<1 || hidden<1) throw new Exception("recipient burst was not exercised");
        if(fullPreviews!=burstSeen.Count(seen=>seen)) throw new Exception("Expected one full-gauge preview per recipient, not per chain effect");
        if(chain && hidden!=(mode==6 ? 4 : 3)) throw new Exception("The complete planned chain must still fire");
        if(mode==5 && !stalled) throw new Exception("long-frame condition was not exercised");
        int recipient=chain || mode==4 ? 0 : 1;
        var target=c.Model.Enemies[recipient];
        if(mode==2 || mode==4)
        {
            if(target.Alive || badges[recipient].gameObject.activeSelf) throw new Exception("lethal recipient should finish without a stack gauge");
        }
        else
        {
            if(!target.Alive || c.Stage.IsStackHidden(recipient) || badges[recipient].gameObject.activeSelf!=(target.PaintPercent>0)) throw new Exception("survivor should show a gauge only for positive remaining paint");
            if(mode==0 && Math.Abs(target.PaintPercent-15)>.001) throw new Exception("direct spread should deliver fifteen paint");
            if(mode==1 && (Math.Abs(target.PaintPercent)>.001 || badges[recipient].gameObject.activeSelf)) throw new Exception("zero remaining paint should hide the survivor gauge");
            if(chain && Math.Abs(target.PaintPercent-20)>.001) throw new Exception("chain should show only twenty overflow after its last effect");
        }
        report.Add($"mode={mode}, contacts={contacts}, secondary={secondary}, hidden-at-contact={hidden}, full-before-burst={fullPreviews}, consumed-before-hit={consumed}, long-frame={stalled}, alive={target.Alive}, final-paint={target.PaintPercent}, gauge-visible={badges[recipient].gameObject.activeSelf}");
    }
    finally { c.Changed-=Observe; c.SetPaused(true); }
}
bool wasEnabled=c.enabled;
try
{
    c.enabled=false;
    for(int mode=0;mode<7;mode++) await Case(mode);
    return new {result="PASS: one first full preview per recipient, no name replacement/refill/early overflow, ordered repeated-color percentages, complete chains then final overflow, lethal/zero hidden and long-frame case",cases=report.ToArray()};
}
finally { c.enabled=wasEnabled; c.SetPaused(true); }
