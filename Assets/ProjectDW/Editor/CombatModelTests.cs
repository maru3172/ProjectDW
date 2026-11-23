// Dependency-free regression checks for paint concentration and reaction rules.
using System;
using System.Linq;
using System.Threading.Tasks;
using ProjectDW.Combat;
using ProjectDW.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectDW.Editor
{
    public static class CombatModelTests
    {
        [MenuItem("ProjectDW/Run Combat Rules Tests")]
        public static string RunAll()
        {
            int passed=0; TurnResult lastCounter=default;
            void Check(bool condition,string name) { if(!condition) throw new InvalidOperationException(name); passed++; }
            bool Near(double a,double b) => Math.Abs(a-b)<.0001;
            CombatModel Fresh(MapId map=MapId.MistForest) { var m=new CombatModel(); Check(m.SetMap(map) && m.StartBattle(),"start chosen map"); return m; }
            TurnResult Hit(CombatModel m,Pigment color,TimingGrade grade=TimingGrade.Miss,AttackSource source=AttackSource.Timed)
            {
                m.CancelLastColor(); Check(m.ToggleColor(color) && m.Selected.Count==1 && m.BeginTiming(),"select and attack individually");
                Check(m.TryResolve(grade,out var result,source),"resolve impact");
                Check(!m.TryResolve(grade,out _) && !m.ApplyEnemyAction(),"impact once and no premature enemy damage");
                Check(m.CompletePlayerAction(),"finish player animation"); return result;
            }
            void Enemies(CombatModel m,TimingGrade defense)
            {
                for(int count=0;m.Phase==BattlePhase.Enemy && count<4;count++)
                {
                    int[] hp=m.Painters.Select(p=>p.Health).ToArray(); int target=m.DefenderIndex;
                    bool can=m.CanDefend, ranged=m.Intent.Ranged; int incoming=m.IncomingDamage, enemy=m.ActingEnemy.Health;
                    Check(!m.CompleteResolution() && m.ApplyEnemyAction(defense),"enemy impact required");
                    Check(!m.ApplyEnemyAction(defense),"enemy hit once");
                    for(int p=0;p<hp.Length;p++) Check(m.Painters[p].Health==hp[p]-(p==target && !(can && defense!=TimingGrade.Miss) ? Math.Min(hp[p],incoming) : 0),"only intended painter loses health");
                    if(can && defense!=TimingGrade.Miss && !ranged)
                    {
                        Check(!m.CompleteResolution() && m.ApplyCounter(out lastCounter),"counter waits for contact");
                        Check(lastCounter.Source==AttackSource.Counter && lastCounter.Strength==PaintStrength.Weak && lastCounter.IncomingPercent==10,"perfect parry counter still deposits only ten percent");
                        Check(m.ActingEnemy.Health==Math.Max(0,enemy-lastCounter.Outgoing),"counter damage on actual attacker");
                    }
                    else Check(!m.ApplyCounter(),"ranged block never counters");
                    Check(!m.ApplyCounter() && m.CompleteResolution(),"finish enemy action once");
                }
            }
            void WaitParty(CombatModel m,TimingGrade defense=TimingGrade.Perfect)
            {
                foreach(var p in m.Painters)
                {
                    if(!m.CanAct(p.Color)) continue;
                    m.CancelLastColor(); Check(m.ToggleColor(p.Color) && m.Wait() && m.CompletePlayerAction(),"wait per painter");
                }
                Enemies(m,defense);
            }
            void Fight(CombatModel m,bool stopAtBoss=false)
            {
                for(int step=0;step<150 && !m.Finished && !(stopAtBoss && m.IsBossRound);step++)
                {
                    if(m.Phase==BattlePhase.RoundCleared) { Check(m.AdvanceRound(),"next round"); continue; }
                    if(m.Phase==BattlePhase.Enemy) { Enemies(m,TimingGrade.Perfect); continue; }
                    Hit(m,m.Painters.First(p=>m.CanAct(p.Color)).Color,TimingGrade.Perfect);
                }
                Check(stopAtBoss ? m.IsBossRound : m.Phase==BattlePhase.Won,"reach requested boss or victory");
            }
            CombatModel ChargedBoss(Pigment color)
            {
                var m=Fresh();
                if(color==Pigment.White) { m=new CombatModel(); m.SetFormation(new[]{Pigment.Red,Pigment.Yellow,Pigment.White}); m.StartBattle(); }
                Fight(m,true);
                for(int i=0;i<3;i++) { Hit(m,color,TimingGrade.Miss,AttackSource.Skill); WaitParty(m,TimingGrade.Miss); }
                Check(m.Target.Paint==color && Near(m.Target.PaintPercent,90),"three strong doses build ninety percent without triggering");
                return m;
            }
            var setup=new CombatModel();
            Check(!setup.SetFormation(new[]{Pigment.Red,Pigment.Red,Pigment.Blue}) && !setup.ToggleColor((Pigment)99) && !setup.BeginTiming(),"reject invalid setup and phase");
            var normal=Fresh(); var weak=Hit(normal,Pigment.Red,TimingGrade.Perfect,AttackSource.Normal);
            Check(weak.Outgoing==6 && weak.Strength==PaintStrength.Weak && weak.IncomingPercent==10 && normal.Target.PaintPercent==10,"normal attack applies ten percent without timing bonus");
            var timed=Fresh(); var strong=Hit(timed,Pigment.Red,TimingGrade.Good);
            Check(strong.Strength==PaintStrength.Strong && strong.IncomingPercent==30 && timed.Target.PaintPercent==30,"successful timing applies thirty percent");
            var skill=Fresh(); Check(Hit(skill,Pigment.Red,TimingGrade.Miss,AttackSource.Skill).Strength==PaintStrength.Strong && skill.Target.PaintPercent==30,"skill applies strong concentration");
            var m=Fresh(); Hit(m,Pigment.Red); WaitParty(m,TimingGrade.Miss); Hit(m,Pigment.Red);
            Check(m.Target.PaintPercent==20 && m.Enemies[1].Paint==null,"same color accumulates density only on its target");
            var orange=Hit(m,Pigment.Yellow);
            Check(orange.Recipe==CombatModel.Recipes[0] && orange.ConsumedPercent==30 && Near(orange.Reaction.BaseRatio,2.0/3) && orange.Outgoing==14,"different color immediately reacts at actual concentration");
            Check(m.Enemies[0].Paint==null && m.Enemies[0].PaintPercent==0,"reaction consumes all paint without residual color");
            var counter=Fresh(); WaitParty(counter);
            Check(counter.Enemies[0].Paint==null && counter.Enemies[1].Paint==Pigment.Yellow && counter.Enemies[1].PaintPercent==10 && counter.TargetIndex==0,"counter paints attacker, not selected target");
            var same=Fresh(); same.SelectTarget(1); Hit(same,Pigment.Yellow); same.SelectTarget(0); WaitParty(same);
            Check(same.Enemies[1].PaintPercent==20 && lastCounter.Reaction==null,"same-color counter adds weak concentration");
            var opposite=Fresh(); opposite.SelectTarget(1); Hit(opposite,Pigment.Blue); opposite.SelectTarget(0); WaitParty(opposite);
            Check(lastCounter.Recipe==CombatModel.Recipes[1] && lastCounter.Outgoing==10 && opposite.Enemies[1].PaintPercent==0 && !lastCounter.Stopped,"counter can react but cannot cancel a completed attack retroactively");
            foreach(var recipe in CombatModel.Recipes)
            {
                var half=CombatModel.EvaluateReaction(recipe.First,50,recipe.Second,50);
                var small=CombatModel.EvaluateReaction(recipe.First,10,recipe.Second,10);
                Check(half.Recipe==recipe && Near(half.BaseRatio,.5) && Near(half.Fullness,1),"all six equal-ratio combinations supported");
                Check(half.Echoes.Count==2 && Near(half.Echoes[0].Power,half.Echoes[1].Power) && half.Echoes.All(e=>e.Power<=.0375001),"fifty-fifty triggers two equally faint native echoes plus mix");
                Check(half.Damage>=small.Damage && half.Healing>=small.Healing && half.Shield>=small.Shield,"greater accumulated concentration strengthens the effect");
                foreach(var echo in half.Echoes)
                {
                    var native=CombatModel.NativeEffects[(int)echo.Color];
                    Check(echo.Damage<=Math.Max(1,(int)Math.Floor(native.Damage*.15)) && echo.Healing<=Math.Max(1,(int)Math.Floor(native.Healing*.15)) && echo.Shield<=Math.Max(1,(int)Math.Floor(native.Shield*.15)),"mixed native echoes remain far below full saturation strength");
                }
            }
            var rb=CombatModel.EvaluateReaction(Pigment.Red,50,Pigment.Blue,50);
            var br=CombatModel.EvaluateReaction(Pigment.Blue,50,Pigment.Red,50);
            Check(rb.Recipe==br.Recipe && br.Damage>rb.Damage && rb.ExposureBonus>br.ExposureBonus,"same purple result responds differently to finishing color");
            var redHeavy=CombatModel.EvaluateReaction(Pigment.Red,80,Pigment.Blue,20);
            var blueHeavy=CombatModel.EvaluateReaction(Pigment.Blue,80,Pigment.Red,20);
            Check(redHeavy.Damage>blueHeavy.Damage && blueHeavy.GuardPenetration>redHeavy.GuardPenetration,"color ratio redistributes damage and penetration");
            Check(redHeavy.Echoes[0].Power>redHeavy.Echoes[1].Power && redHeavy.Echoes.Sum(e=>e.Power)>rb.Echoes.Sum(e=>e.Power),"dominant native echo grows while balanced pair stays faintest overall");
            var overflow=CombatModel.EvaluateReaction(Pigment.Red,90,Pigment.Blue,30);
            Check(overflow.TotalPercent==120 && overflow.Fullness==1 && Near(overflow.BaseRatio,.75),"mix normalizes ratios and caps fullness without losing composition");
            Check(CombatModel.EvaluateReaction(Pigment.Red,60,Pigment.Red,30)==null,"same color below one hundred does not trigger");
            foreach(Pigment color in Enum.GetValues(typeof(Pigment)))
            {
                var pure=CombatModel.EvaluateReaction(color,90,color,30);
                var native=CombatModel.NativeEffects[(int)color];
                Check(pure.IsPure && pure.TotalPercent==100 && pure.Echoes.Count==0 && pure.Damage==native.Damage && pure.Healing==native.Healing && pure.Shield==native.Shield,"each native saturation is full-strength once, with no echo recursion or overflow");
            }
            var red=ChargedBoss(Pigment.Red); var saturated=Hit(red,Pigment.Red);
            Check(saturated.Reaction.IsPure && saturated.Strength==PaintStrength.Weak && saturated.Reaction.Damage==20 && red.Target.PaintPercent==0,"weak hit finishing one hundred still triggers full red saturation");
            var redCounter=ChargedBoss(Pigment.Red); WaitParty(redCounter);
            Check(lastCounter.Source==AttackSource.Counter && lastCounter.IncomingPercent==10 && lastCounter.Reaction.IsPure && lastCounter.Reaction.Damage==20 && redCounter.Target.PaintPercent==0,"counter can finish native saturation at contact");
            var yellow=ChargedBoss(Pigment.Yellow); var ward=Hit(yellow,Pigment.Yellow,TimingGrade.Miss,AttackSource.Skill);
            Check(ward.Shielded==20 && yellow.Painters[1].Shield==20,"native yellow produces full shield");
            var white=ChargedBoss(Pigment.White); var heal=Hit(white,Pigment.White,TimingGrade.Miss,AttackSource.Skill);
            Check(heal.Reaction.Healing==10 && heal.Healed>0 && white.Painters[2].Health<=24,"native white full heal respects health cap");
            var blue=ChargedBoss(Pigment.Blue); var wave=Hit(blue,Pigment.Blue,TimingGrade.Miss,AttackSource.Skill);
            Check(wave.Stopped && wave.DamageReduced==9 && blue.Target.DamageReduction==9,"native blue fully suppresses the prepared attack");
            var support=CombatModel.EvaluateReaction(Pigment.Yellow,50,Pigment.White,50);
            Check(support.Shield>0 && support.Healing==1 && support.Echoes.Count==2,"cream mix includes faint native white heal and yellow shield");
            var loss=Fresh(); for(int i=0;i<40 && !loss.Finished;i++) WaitParty(loss,TimingGrade.Miss);
            Check(loss.Phase==BattlePhase.Lost && loss.Restart(false) && loss.Round==1 && loss.Painters.All(p=>p.Health==24) && loss.Enemies.All(e=>e.PaintPercent==0),"individual deaths and clean retry");
            foreach(var map in Expeditions.Maps) { var run=Fresh(map.Id); Fight(run); Check(run.Enemies[0].Name==map.Boss && run.Restart(false) && run.Map==map.Id && run.Enemies.Count==2,"all maps, boss and retry destination"); }
            var invalid=Fresh(); invalid.ToggleColor(Pigment.Red); invalid.BeginTiming();
            Check(!invalid.TryResolve(TimingGrade.Perfect,out _,AttackSource.Counter) && invalid.Target.PaintPercent==0,"player API cannot forge a counter");
            bool rejected=false; try { CombatModel.EvaluateReaction(Pigment.Red,double.NaN,Pigment.Blue,10); } catch(ArgumentOutOfRangeException) { rejected=true; }
            Check(rejected && CombatModel.Judge(double.NaN)==TimingGrade.Miss && CombatModel.JudgeDefense(CombatModel.EnemyContactSeconds)==TimingGrade.Perfect,"invalid concentration and timing handled");
            return $"PASS: {passed} assertions; percentage doses, 100% native saturation, immediate blends, ratios/finishers, two faint echoes, counter paint, support/control, all maps/rounds/retry.";
        }
        public static async Task<string> PlayThrough()
        {
            if(!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode required.");
            async Task Until(Func<bool> condition,string label,double timeout=12)
            {
                double end=EditorApplication.timeSinceStartup+timeout;
                while(!condition()) { if(EditorApplication.timeSinceStartup>end) throw new InvalidOperationException(label); await Task.Delay(8); }
            }
            int attacks=0, ranged=0, melee=0;
            foreach(var map in Expeditions.Maps)
            {
                var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();
                if(!formation) throw new InvalidOperationException("Formation required.");
                formation.ChooseMap(map.Id); formation.EnterBattle();
                CombatController c=null;
                await Until(()=> (c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose,"battle handoff");
                if(c.Model.Map!=map.Id || SceneManager.GetActiveScene().name!=map.Scene || c.Stage.EnemyCount!=2) throw new InvalidOperationException("Independent map not loaded.");
                if(GameObject.Find("Battle journal") || GameObject.Find("Mix selection") || GameObject.Find("Intent") || GameObject.Find("Title")) throw new InvalidOperationException("Removed battle UI is still present.");
                var model=c.Model;
                for(int step=0;step<70 && !model.Finished;step++)
                {
                    if(model.Phase==BattlePhase.RoundCleared)
                    {
                        int round=model.Round; c.Proceed();
                        if(model.Round!=round+1 || c.Stage.EnemyCount!=(model.Round==3?1:3)) throw new InvalidOperationException("Round transition failed.");
                        continue;
                    }
                    if(model.Phase!=BattlePhase.Choose) throw new InvalidOperationException("Not ready for painter.");
                    if(model.Selected.Count==0) c.ChooseColor(model.Painters.First(p=>model.CanAct(p.Color)).Color);
                    var actor=model.Selected[0];
                    int turn=model.Turn;
                    c.Proceed();
                    // Pause must freeze the painter's timing window.
                    if(attacks==0)
                    {
                        c.SetPaused(true); double frozen=c.TimingElapsed; await Task.Delay(120);
                        if(Math.Abs(c.TimingElapsed-frozen)>.005) throw new InvalidOperationException("Pause changed timing.");
                        c.SetPaused(false);
                    }
                    await Until(()=>c.TimingElapsed>=CombatModel.TargetSeconds-.025,"attack timing"); c.Proceed(); attacks++;
                    double animationDeadline=EditorApplication.timeSinceStartup+16;
                    while(model.Phase==BattlePhase.Timing || model.Phase==BattlePhase.Resolving || model.Phase==BattlePhase.Enemy)
                    {
                        if(EditorApplication.timeSinceStartup>animationDeadline) throw new InvalidOperationException("Attack presentation stalled.");
                        if(c.AwaitingDefenseInput)
                        {
                            bool isRanged=model.Intent.Ranged;
                            var defender=model.Defender;
                            var enemy=model.ActingEnemy;
                            int hp=defender.Health, enemyHp=enemy.Health;
                            await Until(()=>c.EnemyElapsed>=CombatModel.EnemyContactSeconds-.025 || !c.AwaitingDefenseInput,"defense timing");
                            if(c.AwaitingDefenseInput) c.Proceed();
                            await Until(()=>model.Phase!=BattlePhase.Enemy || model.ActingEnemy!=enemy,"enemy presentation");
                            if(defender.Health!=hp) throw new InvalidOperationException("Defense hit wrong health.");
                            if(isRanged) { ranged++; if(enemy.Health!=enemyHp) throw new InvalidOperationException("Ranged block countered."); }
                            else { melee++; if(enemy.Health>=enemyHp) throw new InvalidOperationException("Melee counter missing."); }
                        }
                        await Task.Delay(8);
                    }
                    if(model.Phase==BattlePhase.Choose && model.Turn==turn && model.CanAct(actor)) throw new InvalidOperationException("Painter acted twice in one turn.");
                }
                if(model.Phase!=BattlePhase.Won || !GameObject.Find("End screen")) throw new InvalidOperationException("Boss victory missing.");
                c.Proceed();
                if(model.Round!=1 || model.Painters.Any(p=>p.Health!=24) || model.Enemies.Any(e=>e.PaintPercent!=0)) throw new InvalidOperationException("Retry leaked state.");
                c.ReturnToFormation();
                await Until(()=>UnityEngine.Object.FindAnyObjectByType<FormationScreen>() && GameObject.Find("Map selection"),"return to maps");
            }
            if(ranged==0 || melee==0) throw new InvalidOperationException("Defense types were not both exercised.");
            return $"PASS: three independent live maps, 9 rounds, 3 bosses, {attacks} attacks, {ranged} ranged blocks, {melee} melee counters, minimal HUD, pause/retry/map return.";
        }
    }
}
