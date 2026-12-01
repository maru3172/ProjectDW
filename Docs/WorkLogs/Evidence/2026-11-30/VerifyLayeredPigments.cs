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
double startup=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
    var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); if(f && !c) f.EnterBattle();
    if(UnityEditor.EditorApplication.timeSinceStartup>startup) throw new Exception("Battle startup timeout");
    await Task.Delay(12);
}
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
void Set(object owner,string property,object value)=>owner.GetType().GetProperty(property).SetValue(owner,value);
void Layers(int index,params PaintLayer[] layers)=>c.Model.Enemies[index].GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.Enemies[index],new object[]{layers});
var refresh=c.GetType().GetMethod("Refresh",flags);
object Read(object owner,string field)=>owner.GetType().GetField(field).GetValue(owner);
IList Visuals()=>(IList)c.Stage.GetType().GetField("paintVisuals",flags).GetValue(c.Stage);
IList Marks(int enemy)=>(IList)Read(Visuals()[enemy],"Marks");
Transform Root(object mark)=>(Transform)Read(mark,"Root");
Color ColorOf(object mark)=>((Material)Read(mark,"Material")).GetColor("_BaseColor");
float Light(Color color)=>color.r*.2126f+color.g*.7152f+color.b*.0722f;
int Active(int enemy)=>Marks(enemy).Cast<object>().Count(mark=>Root(mark).gameObject.activeInHierarchy);
async Task Photo(string name)
{
    ((RectTransform)hud.GetType().GetField("pausePanel",flags).GetValue(hud)).gameObject.SetActive(false);
    ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-11-30/"+name+".png"); await Task.Delay(100);
}
bool wasEnabled=c.enabled;
try
{
    c.enabled=false; c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    Set(c.Model,"Phase",BattlePhase.Setup); c.Model.SetParty(new[]{0,3,6,9});
    c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
    Set(c.Model,"Round",2); c.Model.GetType().GetMethod("ResetRound",flags).Invoke(c.Model,null);
    Set(c.Model,"Phase",BattlePhase.Choose); c.Model.SelectPainter(0);
    for(int i=0;i<3;i++) Layers(i,new PaintLayer(Pigment.Red,10*(i+1)),new PaintLayer(Pigment.Yellow,10*(i+1)),new PaintLayer(Pigment.Blue,10*(i+1)));
    c.Stage.SetParty(c.Model.Palette,c.Model.Party); c.Stage.SetEncounter(c.Model); refresh.Invoke(c,null);
    c.SetPaused(false); await Task.Delay(850);
    for(int i=0;i<3;i++) if(Active(i)!=3) throw new Exception("All three applied pigments must be visible independently");
    var areas=new float[3]; var lights=new float[3];
    for(int i=0;i<3;i++) { areas[i]=Root(Marks(i)[0]).localScale.x; lights[i]=Light(ColorOf(Marks(i)[0])); }
    if(!(areas[0]<areas[1] && areas[1]<areas[2] && lights[0]>lights[1] && lights[1]>lights[2])) throw new Exception("More pigment did not expand and darken monotonically");
    await Photo("organic-pigments-10-20-30");
    Layers(0,new PaintLayer(Pigment.Red,10)); refresh.Invoke(c,null); await Task.Delay(450);
    float lowArea=Root(Marks(0)[0]).localScale.x,lowLight=Light(ColorOf(Marks(0)[0]));
    await Photo("organic-red-10");
    Layers(0,new PaintLayer(Pigment.Red,25),new PaintLayer(Pigment.Red,35)); refresh.Invoke(c,null); await Task.Delay(550);
    float highArea=Root(Marks(0)[0]).localScale.x,highLight=Light(ColorOf(Marks(0)[0]));
    if(Active(0)!=1 || Math.Abs((float)Read(Marks(0)[0],"Amount")-.6f)>.001 || highArea<=lowArea || highLight>=lowLight) throw new Exception("Repeated pigment did not combine into a denser independent mark");
    await Photo("organic-red-60");
    Layers(1,Enumerable.Range(0,7).Select(i=>new PaintLayer((Pigment)i,10)).ToArray()); refresh.Invoke(c,null); await Task.Delay(650);
    if(Active(1)!=7) throw new Exception("Seven pigment identities were not visible");
    foreach(var mark in Marks(1)) if(((Material)Read(mark,"Material")).IsKeywordEnabled("_EMISSION")) throw new Exception("Pigment should remain matte");
    await Photo("organic-seven-pigments");
    c.SetPaused(true); var frozen=Root(Marks(0)[0]).localScale; await Task.Delay(100);
    if(Root(Marks(0)[0]).localScale!=frozen) throw new Exception("Paused pigment moved");
    c.SetPaused(false); Layers(0); Set(c.Model.Enemies[2],"Health",0); refresh.Invoke(c,null); await Task.Delay(500);
    if(Active(0)!=0 || Active(2)!=0) throw new Exception("Removed paint or dead recipient retained pigment marks");
    var old=Marks(1).Cast<object>().Select(Root).ToArray(); c.Stage.SetEncounter(c.Model); await Task.Delay(100);
    if(old.Any(root=>root && root.gameObject.activeInHierarchy)) throw new Exception("Old pigment marks survived encounter rebuild");
    return new {result="PASS: independent 3/7 pigment marks; amount combines repeated colors, expands and darkens smoothly; pause, removal, death and encounter cleanup",areas,lights,lowArea,highArea,lowLight,highLight};
}
finally { c.enabled=wasEnabled; c.SetPaused(true); }
