using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using ProjectDW.Combat;
using ProjectDW.UI;
var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); f.EnterBattle();
CombatController c=null; double end=EditorApplication.timeSinceStartup+12;
while((c=UnityEngine.Object.FindAnyObjectByType<CombatController>())==null || c.Model.Phase!=BattlePhase.Choose) { if(EditorApplication.timeSinceStartup>end) throw new Exception("handoff"); await Task.Delay(8); }
void Set(object o,string p,object v) => o.GetType().GetProperty(p).SetValue(o,v);
foreach(var painter in c.Model.Painters) Set(painter,"Health",10);
Set(c.Model.Painters[3],"Charge",100); c.ChoosePainter(3); c.UseSkill();
while(c.TimingElapsed<CombatModel.TargetSeconds-.025) { if(EditorApplication.timeSinceStartup>end) throw new Exception("timing"); await Task.Delay(8); }
c.Proceed();
while(c.ResolvedTurns==0) { if(EditorApplication.timeSinceStartup>end) throw new Exception("hit"); await Task.Delay(8); }
await Task.Delay(120);
var blooms=c.Stage.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Healing bloom") && t.gameObject.activeInHierarchy).ToArray();
if(blooms.Length!=4 || c.Model.Painters.Any(p=>p.Health<=10)) throw new Exception("Team heal visuals or amounts missing");
c.Stage.SetPaused(true);
return new { VisibleHealingBlooms=blooms.Length, Health=c.Model.Painters.Select(p=>p.Health).ToArray(), SkillCharge=c.Model.Painters[3].Charge };
