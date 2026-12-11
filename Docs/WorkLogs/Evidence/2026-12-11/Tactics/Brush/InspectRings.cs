using System;
using System.Reflection;
using System.Linq;
using UnityEngine;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();if(!c)return "no controller";var stage=c.Stage;if(!stage)return "no stage";
return string.Join("\n",stage.GetType().GetFields(BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).Where(f=>new[]{"heroes","painterHealthRings","painterHealthArcs","painterHealthMeshes","painterDamageRings","painterSelections","coverLinks","floorPaint","stackPreviews"}.Contains(f.Name)).Select(f=>f.Name+"="+(f.GetValue(stage)==null ? "NULL" : f.GetValue(stage).ToString())));
