using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;
using TMPro;
using UnityEngine;
CombatController c=null; BattleHud h=null;
double deadline=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
    var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); if(formation && !c) formation.EnterBattle();
    if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Battle startup timeout");
    await Task.Delay(12);
}
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
object Read(object owner,string name)=>owner.GetType().GetField(name,flags).GetValue(owner);
void Set(object owner,string name,object value)=>owner.GetType().GetProperty(name).SetValue(owner,value);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
Transform[] Rings(string name)=>((System.Collections.IEnumerable)Read(c.Stage,name)).Cast<Transform>().ToArray();
int checks=0;
void Check(bool condition,string message){if(!condition) throw new Exception(message);checks++;}
async Task Photo(string name)
{
    ((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);
    h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);
    ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/Selection/"+name+".png"); await Task.Delay(120);
}
var sizes=new System.Collections.Generic.List<object>();
void Footprint(Transform ring,float previousRadius)
{
    var camera=c.Stage.StageCamera;
    var points=ring.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v=>camera.WorldToScreenPoint(ring.TransformPoint(v))).ToArray();
    var old=Enumerable.Range(0,64).Select(i=>{float a=i*Mathf.PI*2/64;return camera.WorldToScreenPoint(ring.parent.TransformPoint(new Vector3(Mathf.Cos(a)*previousRadius,.006f,Mathf.Sin(a)*previousRadius)));}).ToArray();
    float width=points.Max(p=>p.x)-points.Min(p=>p.x),oldWidth=old.Max(p=>p.x)-old.Min(p=>p.x);
    Check(width>oldWidth*1.15f,"Selection should be visibly wider: "+ring.name);
    Check(points.Min(p=>p.y)>=old.Min(p=>p.y)-.5f,"Selection should not grow down into foot labels: "+ring.name);
    Check(ring.Find("Selection highlight")!=null,"Selection needs a contrasting stroke inside the dark border");
    sizes.Add(new {ring=ring.name,width,oldWidth,frontY=points.Min(p=>p.y),oldFrontY=old.Min(p=>p.y)});
}
bool enabled=c.enabled;
try
{
    c.enabled=false;c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);
    Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetParty(new[]{0,3,6,9});
    c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.Choose);
    c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.SetPaused(false);Refresh();
    Check(((Canvas)Read(h,"canvas")).renderMode==RenderMode.ScreenSpaceOverlay,"World selection meshes must remain behind HUD text");
    for(int i=0;i<4;i++)
    {
        c.ChoosePainter(i);var rings=Rings("painterSelections");
        Check(rings.Count(r=>r.gameObject.activeInHierarchy)==1 && rings[i].gameObject.activeInHierarchy,"Only the selected living painter is outlined");
        Footprint(rings[i],.77f);
    }
    for(int i=0;i<c.Model.Enemies.Count;i++)
    {
        c.ChooseTarget(i);var rings=Rings("enemySelectionRings");
        Check(rings.Count(r=>r.gameObject.activeInHierarchy)==1 && rings[i].gameObject.activeInHierarchy,"Enemy outline follows target selection");
        Footprint(rings[i],.87f);
    }
    c.ChoosePainter(1);c.ChooseTarget(1);c.SetPaused(true);await Photo("Minions");
    Set(c.Model.Painters[1],"Shield",14);Set(c.Model.Enemies[1],"Paint",(Pigment?)Pigment.Blue);Set(c.Model.Enemies[1],"PaintPercent",60d);Refresh();
    await Photo("ShieldAndPaint");
    Check(((TMP_Text[])Read(h,"painterShieldLabels"))[1].text.Contains("14"),"Shield number stays present beside selection");
    Set(c.Model,"Phase",BattlePhase.Enemy);Set(c.Model,"DefenderIndex",2);c.Model.GetType().GetField("enemyCursor",flags).SetValue(c.Model,0);Refresh();
    Check(Rings("painterSelections")[2].gameObject.activeInHierarchy && Rings("enemySelectionRings")[0].gameObject.activeInHierarchy && !Rings("enemySelectionRings")[1].gameObject.activeSelf,"Enemy phase must mark the acting enemy and defender");
    await Photo("EnemyAndDefender");
    Set(c.Model.Enemies[0],"Health",0);Refresh();Check(!Rings("enemySelectionRings")[0].gameObject.activeSelf,"Dead enemies have no selection outline");
    Set(c.Model,"Phase",BattlePhase.RoundCleared);Refresh();Check(Rings("painterSelections").All(r=>!r.gameObject.activeSelf) && Rings("enemySelectionRings").All(r=>!r.gameObject.activeSelf),"Round clear hides all selection outlines");
    c.SetPaused(false);c.Proceed();Check(c.Model.Round==2 && Rings("enemySelectionRings").Length==3,"Three-enemy round creates exactly three selection outlines");
    c.ChooseTarget(2);Check(Rings("enemySelectionRings")[2].gameObject.activeInHierarchy,"Third target selection works");await Photo("ThreeEnemies");
    Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Proceed();
    Check(c.Model.IsBossRound && Rings("enemySelectionRings").Length==1 && Rings("enemySelectionRings")[0].gameObject.activeInHierarchy,"Boss must have a visible target outline");
    await Photo("Boss");
    Set(c.Model,"Phase",BattlePhase.Won);Refresh();Check(Rings("painterSelections").All(r=>!r.gameObject.activeSelf) && Rings("enemySelectionRings").All(r=>!r.gameObject.activeSelf),"Battle finish hides all selection outlines");
    c.Restart(false);
    Check(c.Model.Round==1 && Rings("enemySelectionRings").Length==2,"Retry recreates minion selections");
    Check(c.Stage.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Target outline")==2,"Boss selection must be retired before reusing the first enemy root");
    return new {result="PASS: selection visibility, tracking and HUD separation",checks,screen=new {Screen.width,Screen.height},footprints=sizes};
}
finally{c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=enabled;c.SetPaused(true);}


