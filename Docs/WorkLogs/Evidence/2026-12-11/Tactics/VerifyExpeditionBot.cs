using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
var current=UnityEngine.Object.FindAnyObjectByType<CombatController>();if(current)current.ReturnToFormation();
double deadline=UnityEditor.EditorApplication.timeSinceStartup+20;while(!UnityEngine.Object.FindAnyObjectByType<FormationScreen>()){if(UnityEditor.EditorApplication.timeSinceStartup>deadline)throw new Exception("formation return timeout");await Task.Delay(15);}
var rows=new List<string>{"map,seed,outcome,seconds,observedHpLost,remainingHp,resolvedPlayerInputs"};var task=ProjectDW.Editor.CombatModelTests.PlayThrough();
CombatController active=null;int lost=0;int[] hp=null;double started=0;bool recorded=false;
try
{
 while(!task.IsCompleted)
 {
  var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
  if(c && c.Model.Painters.Count>0)
  {
   if(!object.ReferenceEquals(c,active)){active=c;hp=c.Model.Painters.Select(p=>p.Health).ToArray();lost=0;started=UnityEditor.EditorApplication.timeSinceStartup;recorded=false;}
   for(int i=0;i<hp.Length;i++){lost+=Math.Max(0,hp[i]-c.Model.Painters[i].Health);hp[i]=c.Model.Painters[i].Health;}
   if(!recorded && c.Model.Finished){recorded=true;rows.Add($"{c.Model.Map},{c.Model.EncounterSeed},{c.Model.Phase},{UnityEditor.EditorApplication.timeSinceStartup-started:F3},{lost},{c.Model.PlayerHealth},{c.ResolvedTurns}");System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/Tactics/Bot-BossResults.csv",rows);}
  }
  await Task.Delay(8);
 }
 return await task;
}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/Tactics/Bot-BossResults.csv",rows);}