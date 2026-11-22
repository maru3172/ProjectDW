// File: Assets/ProjectDW/Editor/CombatModelTests.cs
// Target: Unity Editor 6000.6.10f1 / Windows x64. Dependency-free automated rules checks.
using System;
using System.Threading.Tasks;
using ProjectDW.Combat;
using ProjectDW.UI;
using UnityEditor;
using UnityEngine;

namespace ProjectDW.Editor
{
    public static class CombatModelTests
    {
        [MenuItem("ProjectDW/Run Combat Rules Tests")]
        public static string RunAll()
        {
            int passed=0;
            void Check(bool condition,string name) { if(!condition) throw new InvalidOperationException("[ProjectDW Test] "+name); passed++; }
            TurnResult Attack(CombatModel model,int recipe,TimingGrade grade=TimingGrade.Miss)
            {
                Check(model.SelectRecipe(CombatModel.Recipes[recipe]),"select available recipe");
                Check(model.BeginTiming(),"begin timing");
                Check(model.TryResolve(grade,out var result),"resolve once");
                Check(!model.TryResolve(grade,out _),"reject duplicate resolution");
                Check(!model.ApplyEnemyAction(), "enemy damage cannot apply during the player hit");
                Check(model.CompletePlayerAction(), "complete player presentation");
                if (model.Phase == BattlePhase.Enemy)
                {
                    int healthBeforeEnemyImpact = model.PlayerHealth;
                    Check(!model.CompleteResolution(), "enemy presentation cannot skip impact");
                    Check(model.ApplyEnemyAction(), "apply enemy damage at impact");
                    Check(model.PlayerHealth == Math.Max(0, healthBeforeEnemyImpact - result.Incoming), "enemy impact changes health once");
                    Check(!model.ApplyEnemyAction(), "reject duplicate enemy impact");
                    Check(model.CompleteResolution(), "complete enemy presentation");
                }
                else
                    Check(model.Phase == BattlePhase.Won && !model.ApplyEnemyAction(), "defeated enemy cannot retaliate");
                return result;
            }
            var m=new CombatModel();
            Check(m.Phase==BattlePhase.Setup && m.Palette.Count==3,"initial palette");
            Check(!m.ToggleColor(Pigment.White),"palette limited to three");
            Check(!m.ToggleColor((Pigment)100),"invalid pigment rejected");
            Check(!m.BeginTiming() && !m.TryResolve(TimingGrade.Perfect,out _),"phase validation");
            Check(m.StartBattle(),"start battle");
            Check(!m.ToggleColor(Pigment.White),"reserve color locked during combat");
            Check(m.SelectRecipe(CombatModel.Recipes[2]),"purple selection");
            Check(m.BeginTiming() && !m.ToggleColor(Pigment.Red),"palette locked during timing");
            Check(m.TryResolve(TimingGrade.Miss,out var purple) && purple.Outgoing==12 && purple.BrokeGuard,"purple breaks guard even on miss");
            m.CompletePlayerAction();
            m.ApplyEnemyAction();
            m.CompleteResolution();
            var green=Attack(m,1);
            Check(green.Outgoing==13 && green.Stopped && green.Incoming==0,"exposure +5 and charge blocked");
            Check(!m.Exposed,"exposure consumed once");
            Check(CombatModel.Judge(CombatModel.TargetSeconds)==TimingGrade.Perfect,"perfect timing");
            Check(CombatModel.Judge(CombatModel.TargetSeconds+.09)==TimingGrade.Good,"good timing");
            Check(CombatModel.Judge(double.NaN)==TimingGrade.Miss && CombatModel.Judge(CombatModel.EndSeconds)==TimingGrade.Miss,"invalid and late timing");
            Check(CombatModel.FindRecipe(Pigment.Red,Pigment.Red)==null,"same color cannot mix");
            Check(CombatModel.FindRecipe(Pigment.Blue,Pigment.Red)==CombatModel.Recipes[2],"mix order independent");
            var guard=new CombatModel(); guard.StartBattle();
            Check(Attack(guard,0).Outgoing==6,"guard rounds damage up");
            var win=new CombatModel(); win.StartBattle();
            for(int i=0;i<16 && !win.Finished;i++) Attack(win,win.Intent.Guard?2:win.Intent.Charge?1:0,TimingGrade.Perfect);
            Check(win.Phase==BattlePhase.Won,"normal strategy reaches win");
            Check(win.Restart(false) && win.EnemyHealth==67 && win.PlayerHealth==36 && win.Turn==0 && !win.Exposed,"retry resets all battle state");
            var lose=new CombatModel(); lose.StartBattle();
            for(int i=0;i<24 && !lose.Finished;i++) Attack(lose,lose.Intent.Charge?2:1);
            Check(lose.Phase==BattlePhase.Lost,"ignoring charge reaches loss");
            Check(lose.Restart(true) && lose.Phase==BattlePhase.Setup,"return to formation");
            var white=new CombatModel(); white.ToggleColor(Pigment.Yellow); white.ToggleColor(Pigment.White); white.StartBattle();
            Check(Attack(white,3).Healed==0,"healing cannot exceed max health");
            Attack(white,2); var healing=Attack(white,3);
            Check(healing.Healed==5 && white.PlayerHealth<=CombatModel.MaxPlayerHealth,"healing restores five after damage");
            var shield=new CombatModel(); shield.ToggleColor(Pigment.Red); shield.ToggleColor(Pigment.White); shield.StartBattle();
            Attack(shield,5); Check(Attack(shield,4).Incoming==6,"cream reduces charge by ten");
            Check(!shield.Restart(true),"restart unavailable during battle");
            Check(CombatModel.JudgeDefense(CombatModel.EnemyContactSeconds) == TimingGrade.Perfect, "enemy contact is the perfect timing");
            var defense = new CombatModel();
            Check(!defense.SetFormation(new[] { Pigment.Red, Pigment.Red, Pigment.Blue }), "duplicate formation rejected");
            Check(defense.SetFormation(new[] { Pigment.Red, Pigment.Blue, Pigment.White }), "custom formation accepted");
            defense.StartBattle();
            Attack(defense, 2);
            defense.SelectRecipe(CombatModel.Recipes[2]); defense.BeginTiming();
            defense.TryResolve(TimingGrade.Miss, out _); defense.CompletePlayerAction();
            Check(defense.CanDefend, "charge allows a parry");
            int life = defense.PlayerHealth, enemyLife = defense.EnemyHealth;
            Check(defense.ApplyEnemyAction(TimingGrade.Perfect) && defense.PlayerHealth == life, "parry prevents charge damage");
            Check(defense.EnemyHealth == enemyLife && !defense.CompleteResolution(), "enemy turn waits for counter contact");
            Check(defense.ApplyCounter() && defense.EnemyHealth == enemyLife - CombatModel.CounterDamage, "counter applies damage on contact");
            Check(!defense.ApplyCounter() && defense.CompleteResolution(), "counter damage applies once");
            defense.SelectRecipe(CombatModel.Recipes[2]); defense.BeginTiming();
            defense.TryResolve(TimingGrade.Miss, out _); defense.CompletePlayerAction();
            Check(defense.ApplyEnemyAction(TimingGrade.Good) && defense.PlayerHealth == life && !defense.ApplyCounter(), "ordinary parry blocks without a counter");
            return $"PASS: {passed} assertions, formation/recipes/guard/charge/healing/shield/timing/win/loss/restart.";
        }

        public static async Task<string> PlayThrough()
        {
            if(!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode is required.");
            var formation = UnityEngine.Object.FindAnyObjectByType<FormationScreen>();
            if (!formation || !GameObject.Find("Enemy dossier")) throw new InvalidOperationException("Fresh formation scene required.");
            formation.Toggle(Pigment.Yellow);
            formation.EnterBattle();
            if (!formation || formation.Formation.Palette.Count != 2) throw new InvalidOperationException("Wrong formation count.");
            formation.Toggle(Pigment.White);
            formation.EnterBattle();
            async Task Until(Func<bool> condition)
            {
                double deadline = EditorApplication.timeSinceStartup + 10;
                while (!condition())
                {
                    if (EditorApplication.timeSinceStartup > deadline) throw new InvalidOperationException("Scene or presentation stalled.");
                    await Task.Delay(12);
                }
            }
            CombatController controller = null;
            await Until(() => (controller = UnityEngine.Object.FindAnyObjectByType<CombatController>()) && controller.Model.Phase == BattlePhase.Choose);
            var model=controller.Model;
            if (!model.HasColor(Pigment.White) || model.HasColor(Pigment.Yellow) || GameObject.Find("Journal page"))
                throw new InvalidOperationException("Battle did not receive the custom party or still has the old battle panel.");
            async Task WaitForChoice()
            {
                double deadline=EditorApplication.timeSinceStartup+8;
                while(model.Phase==BattlePhase.Timing || model.Phase==BattlePhase.Resolving || model.Phase==BattlePhase.Enemy)
                {
                    if(EditorApplication.timeSinceStartup>deadline) throw new InvalidOperationException("Presentation stalled.");
                    await Task.Delay(30);
                }
            }
            for(int i=0;i<16 && !model.Finished;i++)
            {
                controller.ChooseRecipe(model.Intent.Guard ? 2 : 3);
                bool parryCharge = model.Intent.Charge;
                controller.Proceed();
                while (model.Phase == BattlePhase.Timing && controller.TimingElapsed < CombatModel.TargetSeconds - .03)
                    await Task.Delay(10);
                controller.Proceed();
                if (parryCharge)
                {
                    await Until(() => controller.AwaitingDefenseInput);
                    int life = model.PlayerHealth, enemyLife = model.EnemyHealth;
                    await Until(() => controller.EnemyElapsed >= CombatModel.EnemyContactSeconds - .035);
                    controller.Proceed();
                    await WaitForChoice();
                    if (model.PlayerHealth != life || model.EnemyHealth != Math.Max(0, enemyLife - CombatModel.CounterDamage))
                        throw new InvalidOperationException("The live perfect parry did not block damage and counter.");
                }
                await WaitForChoice();
                if (controller.AppliedPaint == null || !GameObject.Find("Paint on inkbeast") || !GameObject.Find("Enemy paint badge"))
                    throw new InvalidOperationException("Impact paint did not persist after the enemy phase.");
            }
            if(model.Phase!=BattlePhase.Won || !GameObject.Find("End screen")) throw new InvalidOperationException("Win screen failed.");
            controller.Restart(false);
            if(model.PlayerHealth!=36 || model.EnemyHealth!=67 || model.Turn!=0 || controller.AppliedPaint != null || GameObject.Find("Paint on inkbeast"))
                throw new InvalidOperationException("Restart state leaked.");
            for(int i=0;i<24 && !model.Finished;i++)
            {
                controller.ChooseRecipe(5); controller.Proceed(); await WaitForChoice();
            }
            if(model.Phase!=BattlePhase.Lost || !GameObject.Find("End screen")) throw new InvalidOperationException("Loss screen failed.");
            controller.Restart(true);
            await Until(() => (formation = UnityEngine.Object.FindAnyObjectByType<FormationScreen>()) && GameObject.Find("Enemy dossier"));
            if (!formation.Formation.HasColor(Pigment.White)) throw new InvalidOperationException("Returning to formation did not retain the party.");
            return "PASS: separate formation, party handoff, swing/paint, enemy attack/parry/counter, win/retry/loss/return.";
        }
    }
}
