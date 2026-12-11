using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
var current=UnityEngine.Object.FindAnyObjectByType<CombatController>();if(current)current.ReturnToFormation();
double deadline=UnityEditor.EditorApplication.timeSinceStartup+20;while(!UnityEngine.Object.FindAnyObjectByType<FormationScreen>()){if(UnityEditor.EditorApplication.timeSinceStartup>deadline)throw new Exception("formation return timeout");await Task.Delay(15);}
var rows=new List<string>{"map,seed,outcome,remainingHp,resolvedPlayerInputs"};
try{return await ProjectDW.Editor.CombatModelTests.PlayThrough(c=>{rows.Add($"{c.Model.Map},{c.Model.EncounterSeed},{c.Model.Phase},{c.Model.PlayerHealth},{c.ResolvedTurns}");System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/CharacterAttacks/ActionBody/Bot-BossResults.csv",rows);});}
finally{System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-11/CharacterAttacks/ActionBody/Bot-BossResults.csv",rows);}
