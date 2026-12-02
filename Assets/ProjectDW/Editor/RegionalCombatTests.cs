using System;
using System.Linq;
using ProjectDW.Combat;
using UnityEditor;

namespace ProjectDW.Editor
{
    public static class RegionalCombatTests
    {
        [MenuItem("ProjectDW/Run Regional Combat Tests")]
        public static string RunAll()
        {
            int passed=0;
            void Check(bool condition,string reason) {if(!condition) throw new InvalidOperationException(reason);passed++;}
            void Set(object owner,string name,object value) => owner.GetType().GetProperty(name).SetValue(owner,value);
            CombatModel Fresh(MapId map)
            {
                var model=new CombatModel(); Check(model.SetMap(map) && model.SetParty(new[]{0,3,6,9}) && model.StartBattle(),"start regional scenario");
                foreach(var enemy in model.Enemies) Set(enemy,"Health",190);
                return model;
            }
            (TurnResult result,CombatImpactPlayback playback) Hit(CombatModel model,int target=0,int painter=0,TimingGrade grade=TimingGrade.Good,AttackSource source=AttackSource.Timed)
            {
                if(source==AttackSource.Skill) Set(model.Painters[painter],"Charge",100);
                Check(model.SelectTarget(target) && model.SelectPainter(painter) && model.BeginTiming(source==AttackSource.Skill),"select regional target/action");
                var playback=new CombatImpactPlayback(model);
                Check(model.TryResolve(grade,out var result,source),"plan regional impact");playback.Defer(result);
                return (result,playback);
            }
            void NextTurn(CombatModel model)
            {
                foreach(var painter in model.Painters) Set(painter,"Health",24);
                foreach(var enemy in model.Enemies) {Set(enemy,"Health",190);Set(enemy,"Burn",0);Set(enemy,"BurnTurns",0);}
                if(model.Phase==BattlePhase.Resolving) Check(model.CompletePlayerAction(),"finish presentation before turn advance");
                for(int slot=0;slot<4 && model.Phase==BattlePhase.Choose;slot++) if(model.CanAct(slot))
                {Check(model.SelectPainter(slot) && model.Wait() && model.CompletePlayerAction(),"spend remaining ordinary actions");}
                if(model.Phase==BattlePhase.Choose) Check(model.EndPlayerTurn(),"explicitly end a charged turn");
                int budget=8;
                while(model.Phase==BattlePhase.Enemy && budget-->0)
                    Check(model.ApplyEnemyAction() && model.CompleteResolution(),"complete regional enemy phase");
                Check(model.Phase==BattlePhase.Choose,"next player turn must arrive");
            }

            var forest=Fresh(MapId.MistForest);
            Check(forest.Enemies[0].Trait==EnemyTrait.None && forest.Enemies[1].Trait==EnemyTrait.BriarGuard && forest.Enemies[1].CounterReady,"only the special forest enemy telegraphs a counter");
            Check(!forest.CanEnemyRiposte(1,0),"counter cannot apply during player choice");
            var attack=Hit(forest,1);
            Check(forest.Enemies[1].CounterReady && forest.Painters[0].Health==24,"planning/defer must preserve visible stance and player health");
            Check(attack.playback.ApplyTarget(0) && forest.CanEnemyRiposte(1,0),"ordinary surviving hit permits the telegraphed riposte");
            Set(forest.Painters[0],"Shield",3);int turn=forest.BattleTurn,actions=forest.ActionsRemaining;
            Check(forest.ApplyEnemyRiposte(1,0,out int damage,out int absorbed) && damage==2 && absorbed==3,"counter consumes shield before health at contact");
            Check(forest.Painters[0].Health==22 && forest.Painters[0].Shield==0 && !forest.Enemies[1].CounterReady,"counter updates only its recipient and consumes stance");
            Check(!forest.ApplyEnemyRiposte(1,0,out _,out _) && forest.BattleTurn==turn && forest.ActionsRemaining==actions,"one riposte cannot repeat, spend another action, or advance turns");
            Check(forest.Painters.Skip(1).All(p=>p.Health==24),"counter never damages unrelated allies");
            NextTurn(forest);Check(forest.Turn==1 && !forest.Enemies[1].CounterReady,"stance is not armed every turn");
            NextTurn(forest);Check(forest.Turn==2 && !forest.Enemies[1].CounterReady,"second quiet turn retains no hidden counter");
            NextTurn(forest);Check(forest.Turn==3 && forest.Enemies[1].CounterReady,"third-turn cycle visibly rearms stance");

            foreach(bool skill in new[]{false,true})
            {
                var burst=Fresh(MapId.MistForest);Set(burst.Enemies[1],"Paint",(Pigment?)Pigment.Red);Set(burst.Enemies[1],"PaintPercent",90d);
                var plan=Hit(burst,1,source:skill ? AttackSource.Skill : AttackSource.Timed);
                Check(plan.result.Reaction!=null && burst.Enemies[1].CounterReady,"a planned burst must not remove the telegraph before contact");
                if(plan.result.Contact!=null)Check(plan.playback.ApplyContact() && burst.Enemies[1].CounterReady,"ordinary contact does not prematurely cancel a stance reserved for the later color burst");
                Check(plan.playback.ApplyTarget(0) && !burst.Enemies[1].CounterReady && !burst.CanEnemyRiposte(1,0),"100 percent reaction cancels riposte only on delivered impact");
                Check(burst.Painters[0].Health==24,"a cancelled stance deals no early damage");
            }
            foreach(string blocked in new[]{"dead enemy","stopped enemy","dead painter"})
            {
                var guarded=Fresh(MapId.MistForest);var plan=Hit(guarded,1);plan.playback.ApplyTarget(0);
                if(blocked=="dead enemy") Set(guarded.Enemies[1],"Health",0);
                else if(blocked=="stopped enemy") Set(guarded.Enemies[1],"Stopped",true);
                else Set(guarded.Painters[0],"Health",0);
                Check(!guarded.ApplyEnemyRiposte(1,0,out _,out _),blocked+" must not perform a riposte");
            }
            var fullyShielded=Fresh(MapId.MistForest);var shieldedHit=Hit(fullyShielded,1);shieldedHit.playback.ApplyTarget(0);Set(fullyShielded.Painters[0],"Shield",8);
            Check(fullyShielded.ApplyEnemyRiposte(1,0,out damage,out absorbed) && damage==0 && absorbed==5 && fullyShielded.Painters[0].Shield==3 && fullyShielded.Painters[0].Health==24,"full shield riposte preserves health and leaves the exact remainder");
            var lethal=Fresh(MapId.MistForest);var lethalHit=Hit(lethal,1);lethalHit.playback.ApplyTarget(0);
            foreach(var painter in lethal.Painters) Set(painter,"Health",0);Set(lethal.Painters[0],"Health",3);
            Check(lethal.ApplyEnemyRiposte(1,0,out damage,out _) && damage==3 && lethal.CompletePlayerAction() && lethal.Phase==BattlePhase.Lost,"last ally dying to a riposte must end the battle");
            Check(lethal.Restart(false) && lethal.BattleTurn==0 && lethal.Enemies[1].CounterReady,"retry restores initial regional telegraphs");

            var snow=Fresh(MapId.Snowfield);
            Check(snow.Enemies.All(e=>e.Trait==EnemyTrait.FrostArmor && e.IceArmor==4),"snow enemies start with visible armor four");
            var cold=Hit(snow,grade:TimingGrade.Miss,source:AttackSource.Normal);
            var warm=Fresh(MapId.MistForest);var warmHit=Hit(warm,grade:TimingGrade.Miss,source:AttackSource.Normal);
            Check(cold.result.Outgoing==Math.Max(1,warmHit.result.Outgoing-4),"ordinary snow hit pays armor reduction");
            Check(snow.Enemies[0].IceArmor==4,"defer retains armor until the hit lands");cold.playback.ApplyTarget(0);
            Check(snow.Enemies[0].IceArmor==0 && snow.Enemies[1].IceArmor==4,"only the contacted enemy loses its armor");
            NextTurn(snow);Check(snow.Enemies.All(e=>e.IceArmor==4),"armor returns at the next actual player turn");
            var perfectSnow=Fresh(MapId.Snowfield);var exact=Hit(perfectSnow,grade:TimingGrade.Perfect);
            var perfectForest=Fresh(MapId.MistForest);var plain=Hit(perfectForest,grade:TimingGrade.Perfect);
            Check(exact.result.Outgoing==plain.result.Outgoing,"perfect timing bypasses the first armor reduction");
            exact.playback.ApplyTarget(0);Check(perfectSnow.Enemies[0].IceArmor==0,"perfect contact visibly breaks armor");
            var burstSnow=Fresh(MapId.Snowfield);Set(burstSnow.Enemies[0],"Paint",(Pigment?)Pigment.Red);Set(burstSnow.Enemies[0],"PaintPercent",90d);
            var burstForest=Fresh(MapId.MistForest);Set(burstForest.Enemies[0],"Paint",(Pigment?)Pigment.Red);Set(burstForest.Enemies[0],"PaintPercent",90d);
            var coldBurst=Hit(burstSnow);var warmBurst=Hit(burstForest);
            Check(coldBurst.result.Steps[0].Outgoing==warmBurst.result.Steps[0].Outgoing && coldBurst.result.Contact.Result.Outgoing==Math.Max(1,warmBurst.result.Contact.Result.Outgoing-4),"the triggering basic hit pays armor before the separate 100 percent burst bypasses it");

            foreach(var grade in new[]{TimingGrade.Good,TimingGrade.Perfect})
            {
                var area=new CombatModel();
                Check(area.SetMap(MapId.Snowfield) && area.SetParty(new[]{1,3,6,9}) && area.StartBattle(),"start snow area-skill scenario");
                foreach(var enemy in area.Enemies) Set(enemy,"Health",190);
                var spread=Hit(area,grade:grade,source:AttackSource.Skill);
                Check(spread.result.Splashes.Count==1 && spread.result.Splashes[0].Damage==(grade==TimingGrade.Perfect ? 11 : 7),"secondary armor uses the same perfect/ordinary rule as the primary target");
                Check(area.Enemies[1].IceArmor==4 && area.Enemies[1].Health==190,"secondary armor and HP remain deferred");
                Check(spread.playback.ApplyTarget(0) && area.Enemies[1].IceArmor==4,"primary contact cannot prematurely break a secondary shield");
                Check(spread.playback.ApplySplash(0,0) && area.Enemies[1].IceArmor==0,"secondary armor breaks at its own splash contact");
                Check(area.Enemies[1].Health==190-spread.result.Splashes[0].Damage,"secondary health receives the armor-adjusted amount once");
            }
            var village=Fresh(MapId.Village);
            Check(village.Enemies[0].Trait==EnemyTrait.BellKeeper && village.Enemies[1].Trait==EnemyTrait.None,"village visibly identifies one support enemy");
            int supported=village.IntentFor(1).Damage;Set(village.Enemies[0],"Health",0);
            Check(village.IntentFor(1).Damage==supported-2,"killing the bell support removes damage from another enemy");
            Set(village.Enemies[0],"Health",190);Set(village.Enemies[0],"Stopped",true);
            Check(village.IntentFor(1).Damage==supported-2,"stopping the bell support also breaks the rally");
            Set(village.Enemies[0],"Stopped",false);Check(village.IntentFor(1).Damage==supported && village.IntentFor(1).Description.Contains("+2"),"intent and preview damage report the same restored rally");
            foreach(var map in Expeditions.Maps)
            {
                var model=Fresh(map.Id);
                for(int round=2;round<=3;round++) {Set(model,"Phase",BattlePhase.RoundCleared);Check(model.AdvanceRound(),"advance regional encounter");}
                Check(model.Enemies[0].Trait==(map.Id==MapId.MistForest ? EnemyTrait.BriarGuard : map.Id==MapId.Snowfield ? EnemyTrait.FrostArmor : EnemyTrait.BellKeeper),"boss retains its region's gameplay identity");
                Check(model.Intent.Guard && model.Intent.Damage==0,"regional support must not turn a guard tell into hidden damage");
                Check(!string.IsNullOrEmpty(model.Location.Strategy),"formation must have a regional strategy description");
            }
            var species=new System.Collections.Generic.HashSet<EnemySpecies>();
            foreach(var map in Expeditions.Maps)
            {
                var model=Fresh(map.Id);Set(model,"Phase",BattlePhase.RoundCleared);model.AdvanceRound();
                Check(model.Enemies.Select(e=>e.Species).Distinct().Count()==3,"each region's second wave has three different creatures");
                Check(model.Enemies.Select(e=>e.Name).Distinct().Count()==3,"creature names identify their actual species");
                for(int i=0;i<3;i++){Check(model.Enemies[i].Species==EnemyRoster.At(map.Id,i,3),"encounter uses its regional roster");species.Add(model.Enemies[i].Species);}
                Check(model.Enemies.Select((e,i)=>model.IntentFor(i).Name).Distinct().Count()==3,"different creatures telegraph distinct attacks");
            }
            Check(species.Count==9,"regions never reuse the same nine ordinary creature species");
            foreach(var source in new[]{AttackSource.Timed,AttackSource.Skill})
            {
                var damageByGrade=new System.Collections.Generic.List<int>();
                foreach(var grade in new[]{TimingGrade.Miss,TimingGrade.Good,TimingGrade.Perfect})
                {
                    var model=Fresh(MapId.MistForest);var result=Hit(model,grade:grade,source:source).result;
                    Check(result.Critical==(grade==TimingGrade.Perfect),"only the maximum timing grade is a critical");damageByGrade.Add(result.Outgoing);
                }
                Check(damageByGrade[2]>damageByGrade[1] && damageByGrade[1]>damageByGrade[0],"critical timing has the highest actual attack damage");
            }
            Check(!new TurnResult(null,TimingGrade.Perfect,1,0,0,false,false,source:AttackSource.Counter).Critical,"automatic counters do not masquerade as attack-timing criticals");
            return $"PASS: {passed} regional assertions; telegraphed one-shot counters, delivered state, shield spill, death/retry, periodic stance, frost timing, bell priority, three bosses.";
        }
    }
}
