using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;

var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
var hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>();
if(!c || !hud) throw new Exception("Battle scene required");
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
var refresh=c.GetType().GetMethod("Refresh",flags);
var report=new List<string>();
int checks=0;
void Check(bool condition,string message) { if(!condition) throw new Exception(message); checks++; }
void Set(object owner,string property,object value) => owner.GetType().GetProperty(property).SetValue(owner,value);
void Prepare(int actor,int round,bool hurt)
{
    c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    Set(c.Model,"Phase",BattlePhase.Setup);
    c.Model.SetParty(new[]{actor,(actor+1)%18,(actor+2)%18,(actor+3)%18});
    c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
    Set(c.Model,"Round",round); c.Model.GetType().GetMethod("ResetRound",flags).Invoke(c.Model,null);
    Set(c.Model,"Phase",BattlePhase.Choose); c.Model.SelectPainter(0);
    Set(c,"FocusedColor",0); Set(c,"ActivePainterIndex",-1);
    c.GetType().GetField("usingSkill",flags).SetValue(c,false);
    if(hurt) foreach(var painter in c.Model.Painters) Set(painter,"Health",8);
    c.Stage.SetParty(c.Model.Palette,c.Model.Party); c.Stage.SetEncounter(c.Model); refresh.Invoke(c,null);
}
async Task Case(string name,int actor,int round,PaintLayer[] layers,bool splash,bool support)
{
    Prepare(actor,round,support);
    c.Model.Target.GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.Target,new object[]{layers});
    refresh.Invoke(c,null);
    var initial=c.Model.Enemies.Select(e=>e.Health).ToArray();
    var lastHp=(int[])initial.Clone();
    var lastAlly=c.Model.Painters.Select(p=>p.Health).ToArray();
    int mainHits=0,spreadHits=0,heals=0;
    string failure=null;
    void Observe()
    {
        var trails=(HealthDamageTrail[])hud.GetType().GetField("enemyHealthTrails",flags).GetValue(hud);
        for(int e=0;e<lastHp.Length;e++)
        {
            int hp=c.Model.Enemies[e].Health;
            if(hp<lastHp[e])
            {
                var stroke=(LineRenderer)c.Stage.GetType().GetField("stroke",flags).GetValue(c.Stage);
                if(e==0)
                {
                    mainHits++;
                    if(layers.Length>0)
                    {
                        var accents=(Dictionary<string,Transform>)c.Stage.GetType().GetField("reactionAccents",flags).GetValue(c.Stage);
                        if(!accents.Values.Any(t=>t && t.gameObject.activeInHierarchy)) failure="main HP changed without active recipient effect";
                    }
                    else if(stroke.positionCount==0) failure="basic HP changed before contact stroke";
                    if(splash && mainHits==1 && c.Model.Enemies[1].Health!=initial[1]) failure="splash HP changed at primary target impact";
                }
                else { spreadHits++; if(stroke.positionCount==0) failure="splash HP changed outside its arrival"; }
                if(Math.Abs(trails[e].CurrentFraction-hp/(double)c.Model.Enemies[e].MaxHealth)>.0001 || !trails[e].HasTrail)
                    failure="recipient HP trail did not start with damage";
                lastHp[e]=hp;
            }
        }
        for(int p=0;p<lastAlly.Length;p++)
        {
            int hp=c.Model.Painters[p].Health;
            if(hp>lastAlly[p])
            {
                heals++;
                if(!GameObject.Find("Healing bloom "+p)) failure="healing applied before recipient bloom";
                lastAlly[p]=hp;
            }
        }
    }
    c.Changed+=Observe;
    try
    {
        c.Model.BeginTiming(); c.Stage.BeginPlayerSwing(c.Model.SelectedPainter.Color,c.Model.Intent,0);
        c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);
        c.GetType().GetField("timingStarted",flags).SetValue(c,Time.unscaledTimeAsDouble);
        c.SetPaused(false);
        c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});
        if(layers.Length>0) Check(c.Model.Enemies.Select(e=>e.Health).SequenceEqual(initial),"effect HP must remain before delivery");
        double deadline=UnityEditor.EditorApplication.timeSinceStartup+18;
        while(c.Model.Phase==BattlePhase.Resolving || c.Model.Phase==BattlePhase.Timing)
        {
            if(failure!=null) throw new Exception(failure);
            if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("impact animation stalled");
            await Task.Delay(4);
        }
        if(failure!=null) throw new Exception(failure);
        Check(mainHits>0,"expected contact damage");
        if(splash) Check(spreadHits>0,"expected independent splash damage");
        if(support) Check(heals>0,"expected recipient healing");
        report.Add($"{name}: main={mainHits}, splash={spreadHits}, healing recipients={heals}");
    }
    finally { c.Changed-=Observe; c.SetPaused(true); }
}
bool wasEnabled=c.enabled; c.enabled=false;
try {
await Case("basic contact",0,1,Array.Empty<PaintLayer>(),false,false);
await Case("three sequential effects + healing",9,3,new[]{new PaintLayer(Pigment.Red,30),new PaintLayer(Pigment.Blue,30),new PaintLayer(Pigment.Yellow,30)},false,true);
await Case("saturation spread",0,1,new[]{new PaintLayer(Pigment.Red,90)},true,false);
} finally { c.enabled=wasEnabled; c.SetPaused(true); }
((RectTransform)hud.GetType().GetField("pausePanel",flags).GetValue(hud)).gameObject.SetActive(false);
return new {result="PASS: recipient effects deliver actual HP and start health trails at their own contact", checks, cases=report.ToArray()};
