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
double timeout=UnityEditor.EditorApplication.timeSinceStartup+10;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(hud=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup)
{
    var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); if(f && !c) f.EnterBattle();
    if(UnityEditor.EditorApplication.timeSinceStartup>timeout) throw new Exception("Battle startup timeout");
    await Task.Delay(12);
}
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
void Set(object owner,string property,object value) => owner.GetType().GetProperty(property).SetValue(owner,value);
bool wasEnabled=c.enabled;
try
{
    c.enabled=false; c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    Set(c.Model,"Phase",BattlePhase.Setup); c.Model.SetParty(new[]{0,3,6,9});
    c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
    Set(c.Model,"Round",3); c.Model.GetType().GetMethod("ResetRound",flags).Invoke(c.Model,null);
    Set(c.Model,"Phase",BattlePhase.Choose); c.Model.SelectPainter(0);
    Set(c.Model.Painters[0],"Shield",8); Set(c.Model.Painters[1],"Charge",100);
    Set(c.Model.Target,"Burn",3); Set(c.Model.Target,"BurnTurns",2);
    Set(c.Model.Target,"DamageReduction",3); Set(c.Model.Target,"ExposureBonus",8);
    c.Stage.SetParty(c.Model.Palette,c.Model.Party); c.Stage.SetEncounter(c.Model);
    c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
    c.SetPaused(false); await Task.Delay(350);
    var allies=(IList)c.Stage.GetType().GetField("allyEffects",flags).GetValue(c.Stage);
    var enemies=(IList)c.Stage.GetType().GetField("paintVisuals",flags).GetValue(c.Stage);
    Transform Read(object owner,string field) => (Transform)owner.GetType().GetField(field).GetValue(owner);
    var indicators=new List<Transform>{Read(allies[0],"Ward"),Read(allies[1],"Charge"),Read(enemies[0],"Guarding"),Read(enemies[0],"Burning"),Read(enemies[0],"Binding"),Read(enemies[0],"Fracture")};
    foreach(var effect in indicators)
    {
        if(!effect.gameObject.activeInHierarchy || effect.localScale.sqrMagnitude<.01) throw new Exception("Status not visible: "+effect.name);
        foreach(var renderer in effect.GetComponentsInChildren<MeshRenderer>(true))
            if(renderer.sharedMaterial.IsKeywordEnabled("_EMISSION")) throw new Exception("Status is emissive: "+effect.name);
    }
    var painterLabels=(TMP_Text[])hud.GetType().GetField("painterStatusLabels",flags).GetValue(hud);
    var shieldLabels=(TMP_Text[])hud.GetType().GetField("painterShieldLabels",flags).GetValue(hud);
    var enemyLabels=(TMP_Text[])hud.GetType().GetField("statusLabels",flags).GetValue(hud);
    if(!shieldLabels[0].text.Contains("보호막 8") || !painterLabels[1].text.Contains("스킬 준비")) throw new Exception("Ally status names missing");
    foreach(var name in new[]{"잔불","약화","약점","방어"}) if(!enemyLabels[0].text.Contains(name)) throw new Exception("Enemy status name missing");
    Canvas.ForceUpdateCanvases();
    foreach(var label in new[]{shieldLabels[0],painterLabels[1],enemyLabels[0]})
    {
        label.ForceMeshUpdate();
        if(label.isTextOverflowing || label.raycastTarget || !label.gameObject.activeInHierarchy) throw new Exception("Status label clipped, hidden or blocks input");
    }
    ((RectTransform)hud.GetType().GetField("pausePanel",flags).GetValue(hud)).gameObject.SetActive(false);
    return new {result="PASS: six clear matte indicators; readable status names, no clipping, no emission, nonblocking", indicators=indicators.ConvertAll(e=>e.name).ToArray()};
}
finally { c.enabled=wasEnabled; c.SetPaused(true); ((RectTransform)hud.GetType().GetField("pausePanel",flags).GetValue(hud)).gameObject.SetActive(false); }
