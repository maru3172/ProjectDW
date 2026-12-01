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
if(!c || !hud) throw new Exception("Battle required");
var flags=BindingFlags.Instance|BindingFlags.NonPublic;
void Set(object owner,string property,object value) => owner.GetType().GetProperty(property).SetValue(owner,value);
bool wasEnabled=c.enabled;
int received=0,counters=0;
string failure=null;
Action observe=null;
try
{
    c.enabled=false; c.SetPaused(true); c.StopAllCoroutines(); c.Stage.StopAllCoroutines();
    Set(c.Model,"Phase",BattlePhase.Setup); c.Model.SetParty(new[]{0,3,6,9});
    c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);
    Set(c.Model,"Phase",BattlePhase.Choose);
    c.Stage.SetParty(c.Model.Palette,c.Model.Party); c.Stage.SetEncounter(c.Model);
    c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
    for(int i=0;i<4;i++) { c.Model.SelectPainter(i); c.Model.Wait(); c.Model.CompletePlayerAction(); }
    var hp=c.Model.Painters.Select(p=>p.Health).ToArray();
    var enemies=c.Model.Enemies.Select(e=>e.Health).ToArray();
    observe=() =>
    {
        for(int p=0;p<hp.Length;p++) if(c.Model.Painters[p].Health<hp[p])
        {
            received++;
            bool striking=(bool)c.Stage.GetType().GetField("playingEnemyAction",flags).GetValue(c.Stage);
            if(!striking || c.EnemyElapsed<.58) failure="ally HP changed before enemy contact";
            var rings=(IList)c.Stage.GetType().GetField("painterDamageRings",flags).GetValue(c.Stage);
            var trail=(HealthDamageTrail)rings[p].GetType().GetField("State").GetValue(rings[p]);
            if(!trail.HasTrail) failure="incoming damage did not start ally health trail";
            hp[p]=c.Model.Painters[p].Health;
        }
        for(int e=0;e<enemies.Length;e++) if(c.Model.Enemies[e].Health<enemies[e])
        {
            counters++;
            var accents=(Dictionary<string,Transform>)c.Stage.GetType().GetField("reactionAccents",flags).GetValue(c.Stage);
            if(!accents.Values.Any(t=>t && t.gameObject.activeInHierarchy)) failure="counter damage preceded recipient effect";
            enemies[e]=c.Model.Enemies[e].Health;
        }
    };
    c.Changed+=observe; c.SetPaused(false);
    var routine=(IEnumerator)c.GetType().GetMethod("Present",flags).Invoke(c,new object[]{default(TurnResult),false,null});
    c.StartCoroutine(routine);
    bool prepared=false; double deadline=UnityEditor.EditorApplication.timeSinceStartup+15;
    while(c.Model.Phase==BattlePhase.Enemy)
    {
        if(c.AwaitingDefenseInput && !c.Model.Intent.Ranged)
        {
            if(!prepared)
            {
                c.Model.ActingEnemy.GetType().GetMethod("SetPaintLayers",flags).Invoke(c.Model.ActingEnemy,new object[]{new[]{new PaintLayer(c.Model.Defender.Color,90)}});
                prepared=true;
            }
            c.GetType().GetField("defenseGrade",flags).SetValue(c,TimingGrade.Perfect);
        }
        if(failure!=null) throw new Exception(failure);
        if(UnityEditor.EditorApplication.timeSinceStartup>deadline) throw new Exception("Enemy/counter animation timeout");
        await Task.Delay(4);
    }
    if(failure!=null) throw new Exception(failure);
    if(received<1 || counters<1) throw new Exception("Incoming hit or counter was not exercised");
    return new {result="PASS: incoming damage applies at enemy contact and starts ally trail; parried saturation counter applies at its own recipient effect", received,counters};
}
finally { if(observe!=null) c.Changed-=observe; c.enabled=wasEnabled; c.SetPaused(true); }
