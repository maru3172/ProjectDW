using System;
using System.Collections.Generic;
using ProjectDW.Editor;
var results=new List<string>();
void Run(string name,Func<string> test){try{results.Add(name+": "+test());}catch(Exception e){results.Add(name+": FAIL: "+e.Message);}}
Run("timingDefense",CombatModelTests.RunTimingDefense);Run("perhit",CombatImpactPlaybackTests.RunPerHitTiming);Run("links",SharedActionTacticsTests.RunCharacterLinks);Run("parts",CombatImpactPlaybackTests.RunAttackParts);Run("tactics",SharedActionTacticsTests.RunAll);Run("model",CombatModelTests.RunAll);Run("delivery",CombatImpactPlaybackTests.RunAll);Run("regional",RegionalCombatTests.RunAll);Run("skills",PlayerTurnSkillTests.RunAll);Run("concentration",ConcentrationFeedbackTests.RunAll);Run("trails",HealthDamageTrailTests.RunAll);
System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-12/ActionFeel/Runs/Regression-Results-Step4.txt",results);
return string.Join("\n",results);