using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;

var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
if(!c) throw new Exception("Battle required");
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
void Set(object owner,string property,object value) => owner.GetType().GetProperty(property).SetValue(owner,value);
var allies=(IList)c.Stage.GetType().GetField("allyEffects",flags).GetValue(c.Stage);
var enemies=(IList)c.Stage.GetType().GetField("paintVisuals",flags).GetValue(c.Stage);
Transform Read(object owner,string field) => (Transform)owner.GetType().GetField(field).GetValue(owner);
var indicators=new List<Transform>{Read(allies[0],"Ward"),Read(allies[1],"Charge"),Read(enemies[0],"Guarding"),Read(enemies[0],"Burning"),Read(enemies[0],"Binding"),Read(enemies[0],"Fracture")};
bool wasEnabled=c.enabled;
try
{
    c.enabled=false; c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    Set(c.Model,"Phase",BattlePhase.Choose);
    Set(c.Model.Painters[0],"Shield",0); Set(c.Model.Painters[1],"Charge",0); Set(c.Model,"Turn",1);
    Set(c.Model.Target,"Burn",0); Set(c.Model.Target,"BurnTurns",0); Set(c.Model.Target,"DamageReduction",0); Set(c.Model.Target,"ExposureBonus",0);
    c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
    // Charge gain feedback lasts .65s, then the .2s status fade must finish.
    c.SetPaused(false); await Task.Delay(1000);
    foreach(var effect in indicators) if(effect.gameObject.activeSelf) throw new Exception("Expired status remained: "+effect.name);
    c.SetPaused(true);
    c.Model.GetType().GetMethod("ResetRound",flags).Invoke(c.Model,null);
    c.Stage.SetEncounter(c.Model);
    foreach(var effect in indicators) if(effect && effect.name!="Painter ward 0" && effect.name!="Charge blessing 1" && effect.gameObject.activeInHierarchy)
        throw new Exception("Old encounter indicator remained after rebuild");
    return "PASS: all six status indicators faded out after expiry; previous encounter decorations are inactive after rebuild.";
}
finally { c.enabled=wasEnabled; c.SetPaused(true); }
