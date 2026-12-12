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
            int passed=0;
            void Check(bool condition,string name) { if(!condition) throw new InvalidOperationException(name); passed++; }
            bool Near(double a,double b) => Math.Abs(a-b)<.0001;
            void Set(object obj,string property,object value) => obj.GetType().GetProperty(property).SetValue(obj,value);
            CombatModel Fresh(params int[] ids)
            {
                var m=new CombatModel(); if(ids.Length>0) Check(m.SetParty(ids),"valid four-painter roster");
                Check(m.StartBattle(),"start battle"); return m;
            }
            void Paint(CombatModel m,int index,Pigment color,double percent)
            { Set(m.Enemies[index],"Paint",(Pigment?)color); Set(m.Enemies[index],"PaintPercent",percent); Set(m.Enemies[index],"Health",190); }
            TurnResult Hit(CombatModel m,int slot,TimingGrade grade=TimingGrade.Good,AttackSource source=AttackSource.Timed)
            {
                Check(m.SelectPainter(slot) && m.BeginTiming(source==AttackSource.Skill),"select individual party slot");
                Check(m.TryResolve(grade,out var result,source),"resolve one impact");
                Check(!m.TryResolve(grade,out _),"impact cannot resolve twice"); return result;
            }
            void Finish(CombatModel m) => Check(m.CompletePlayerAction(),"complete player presentation");
            var turnCounter=Fresh(0,3,6,9);
            Check(turnCounter.BattleTurn==0 && turnCounter.Turn==0,"battle starts on displayed turn one");
            for(int round=1;round<=3;round++)
            {
                int start=turnCounter.BattleTurn;
                string openingIntent=turnCounter.IsBossRound ? CombatModel.EnemyIntents[0].Name : "잉크 튀기기";
                Check(turnCounter.Turn==0 && turnCounter.Intent.Name==openingIntent,"round-local enemy pattern still restarts");
                for(int slot=0;slot<CombatModel.TurnActionLimit;slot++)
                {
                    Check(turnCounter.SelectPainter(slot) && turnCounter.Wait(),"prepare completed player turn");
                    Finish(turnCounter);
                }
                if(turnCounter.Phase==BattlePhase.Choose) Check(turnCounter.EndPlayerTurn(),"close player turn");
                while(turnCounter.Phase==BattlePhase.Enemy)
                {
                    Check(turnCounter.BattleTurn==start,"each enemy action retains the current turn");
                    Check(turnCounter.ApplyEnemyAction(TimingGrade.Miss) && turnCounter.CompleteResolution(),"complete enemy action");
                }
                Check(turnCounter.BattleTurn==start+1 && turnCounter.Turn==1,"only next player turn increments both counters");
                for(int enemy=0;enemy<turnCounter.Enemies.Count;enemy++) Set(turnCounter.Enemies[enemy],"Health",enemy==0 ? 1 : 0);
                Check(turnCounter.SelectTarget(0),"select last live enemy"); Hit(turnCounter,0); Finish(turnCounter);
                Check(turnCounter.BattleTurn==start+1,"round or battle finish preserves the last turn");
                if(round<3)
                {
                    Check(turnCounter.AdvanceRound() && turnCounter.BattleTurn==start+2 && turnCounter.Turn==0,"new round continues the battle count without changing enemy cadence");
                }
            }
            Check(turnCounter.Phase==BattlePhase.Won && turnCounter.BattleTurn==5,"three rounds finish on displayed turn six");
            Check(!turnCounter.AdvanceRound() && turnCounter.BattleTurn==5,"finished battle cannot add another turn");
            Check(turnCounter.Restart(false) && turnCounter.BattleTurn==0,"retry resets the battle counter");
            Set(turnCounter,"BattleTurn",7); Set(turnCounter,"Phase",BattlePhase.Lost);
            Check(turnCounter.BattleTurn==7 && turnCounter.Restart(true) && turnCounter.BattleTurn==0,"loss retains count until returning to formation");
            Check(PainterRoster.All.Count==18 && PainterRoster.All.Select(p=>p.Id).Distinct().Count()==18,"eighteen distinct characters");
            Check(PainterRoster.All.Select(p=>p.Passive).Distinct().Count()==18 && PainterRoster.All.All(p=>!string.IsNullOrEmpty(p.SkillName) && !string.IsNullOrEmpty(p.PassiveDescription)),"every character has a distinct passive and named skill");
            var setup=new CombatModel();
            Check(!setup.SetParty(new[]{0,1,2}) && !setup.SetParty(new[]{0,0,3,6}) && !setup.SetParty(new[]{0,1,2,99}),"reject short, duplicated and invalid formations");
            Check(setup.Party.Count==4 && setup.Palette.Count==4,"default four-painter team");
            Check(setup.SetParty(new[]{0,1,2,9}) && setup.StartBattle(),"same-color characters may be fielded together");
            var first=Hit(setup,0); Finish(setup);
            Check(!setup.CanAct(0) && setup.CanAct(1) && setup.CanAct(2) && setup.ActionsRemaining==2,"same-color painters have independent action budgets");
            var second=Hit(setup,1); Check(second.ActorIndex==1 && second.Reaction==null && setup.Target.PaintPercent==60,"second red painter accumulates same target to sixty percent");
            Finish(setup); Check(!setup.SelectPainter(0) && setup.SelectPainter(2),"spent painter cannot act twice");
            Check(!setup.SetParty(new[]{0,3,6,9}) && !setup.SelectTarget(-1),"phase and target validation");
            var normal=Fresh(2,3,7,11); var weak=Hit(normal,0,TimingGrade.Perfect,AttackSource.Normal);
            Check(weak.Outgoing==CombatModel.BaseDamage && weak.IncomingPercent==10 && weak.Strength==PaintStrength.Weak,"ordinary hit is a weak ten-percent dab without an early color effect");
            var timed=Fresh(2,3,7,11); Check(Hit(timed,0).IncomingPercent==30,"timed hit fills thirty percent");
            var skill=Fresh(2,3,7,11); skill.SelectPainter(0); skill.BeginTiming();
            Check(!skill.TryResolve(TimingGrade.Perfect,out _,AttackSource.Skill) && skill.Target.PaintPercent==0,"uncharged skill rejected without changing paint");
            Set(skill.Painters[0],"Charge",100);
            Check(skill.TryResolve(TimingGrade.Perfect,out var skillHit,AttackSource.Skill) && skill.Painters[0].Charge==100-skill.Painters[0].Definition.SkillCost && skillHit.IncomingPercent==45 && skillHit.Splashes.Count==0,"single-target charged skill pays its fixed cost without spreading");
            foreach(var recipe in CombatModel.Recipes)
            {
                var half=CombatModel.EvaluateReaction(recipe.First,50,recipe.Second,50);
                var small=CombatModel.EvaluateReaction(recipe.First,10,recipe.Second,10);
                Check(half.Recipe==recipe && Near(half.BaseRatio,.5) && Near(half.Fullness,1),"all twenty-one fifty-fifty recipes");
                Check(small==null,"every mixture waits until one hundred percent");
                Check(half.Echoes.Count==2 && half.Echoes.All(e=>e.Power<=.0375001),"two faint native echoes");
            }
            var rb=CombatModel.EvaluateReaction(Pigment.Red,50,Pigment.Blue,50);
            var br=CombatModel.EvaluateReaction(Pigment.Blue,50,Pigment.Red,50);
            Check(br.Damage>rb.Damage && rb.ExposureBonus>br.ExposureBonus,"finishing color changes the same recipe's result");
            var heavy=CombatModel.EvaluateReaction(Pigment.Red,80,Pigment.Blue,20);
            var light=CombatModel.EvaluateReaction(Pigment.Blue,80,Pigment.Red,20);
            Check(heavy.Damage>light.Damage && light.GuardPenetration>heavy.GuardPenetration,"actual ratio controls effect allocation");
            Check(CombatModel.EvaluateReaction(Pigment.Red,60,Pigment.Red,30)==null,"same-color accumulation waits for one hundred");
            foreach(Pigment color in Enum.GetValues(typeof(Pigment)))
            {
                var pure=CombatModel.EvaluateReaction(color,90,color,30); var native=CombatModel.NativeEffects[(int)color];
                Check(pure.IsPure && pure.TotalPercent==100 && pure.Echoes.Count==0 && pure.Damage==native.Damage,"pure saturation caps at one hundred without recursive echoes");
            }
            var ruby=Fresh(0,3,7,11); Paint(ruby,0,Pigment.Blue,70); var rubyHit=Hit(ruby,0);
            var rose=Fresh(2,3,7,11); Paint(rose,0,Pigment.Blue,70); var roseHit=Hit(rose,0);
            Check(rubyHit.Outgoing==roseHit.Outgoing+4 && rubyHit.PassiveTriggered=="불씨","Ruby amplifies mixed reaction by four");
            Check(rose.Painters.Skip(1).All(p=>p.Charge==8),"Rose relays eight charge to other living allies");
            var danbi=Fresh(1,3,7,11); Paint(danbi,0,Pigment.Yellow,70); Paint(danbi,1,Pigment.Blue,80); var overflow=Hit(danbi,0);
            Check(overflow.Splashes.Count==1 && overflow.Splashes[0].Reaction!=null && danbi.Enemies[1].Paint==Pigment.Red && Near(danbi.Enemies[1].PaintPercent,5),"spread independently bursts at one hundred and keeps five percent overflow");
            Check(overflow.Splashes[0].Reaction.FinishPercent==20 && overflow.PassiveTriggered=="넘치는 열정","Danbi spreads twenty-five and consumes only twenty");
            foreach(var recipe in CombatModel.Recipes)
            {
                var ids=new[]{PainterRoster.DefaultId(recipe.Second)}.Concat(PainterRoster.All.Select(p=>p.Id).Where(id=>id!=PainterRoster.DefaultId(recipe.Second)).Take(3)).ToArray();
                var check=Fresh(ids); int slot=0; Paint(check,0,recipe.First,90);
                var result=Hit(check,slot,TimingGrade.Miss,AttackSource.Normal);
                Check(result.Recipe==recipe && (result.Splashes.Count>0)==recipe.Spreads,"only designated mixtures damage surrounding enemies, even at high concentration");
            }
            for(int id=0;id<PainterRoster.All.Count;id++)
            {
                var check=Fresh(id,(id+1)%12,(id+2)%12,(id+3)%12); Set(check.Painters[0],"Charge",100);
                var result=Hit(check,0,TimingGrade.Good,AttackSource.Skill);
                Check((result.Splashes.Count>0)==PainterRoster.Get(id).AreaSkill,"only designated specialist skills are area attacks");
            }
            var nativeYellow=Fresh(); Paint(nativeYellow,0,Pigment.Yellow,90); Hit(nativeYellow,1,TimingGrade.Miss,AttackSource.Normal);
            Check(nativeYellow.Painters.All(p=>p.Shield==(int)Math.Round(20*CombatModel.PurePotency,MidpointRounding.AwayFromZero)) && nativeYellow.Enemies[1].Paint==null,"yellow saturation protects the full party without hitting neighbors");
            var nativeWhite=Fresh(); foreach(var p in nativeWhite.Painters) Set(p,"Health",10); Paint(nativeWhite,0,Pigment.White,90); Hit(nativeWhite,3,TimingGrade.Miss,AttackSource.Normal);
            Check(nativeWhite.Painters.All(p=>p.Health==Math.Min(PainterState.MaxHealth,10+(int)Math.Round(10*CombatModel.PurePotency,MidpointRounding.AwayFromZero)+2)) && nativeWhite.Enemies[1].Paint==null,"white saturation heals all four plus Soi's passive without spread");
            var nativeBlue=Fresh(); Paint(nativeBlue,0,Pigment.Blue,90); var blueHit=Hit(nativeBlue,2,TimingGrade.Miss,AttackSource.Normal);
            Check(blueHit.Stopped && blueHit.Splashes.Count==0 && nativeBlue.Enemies[1].DamageReduction==0,"blue saturation suppresses exactly one enemy");
            var noah=Fresh(); Paint(noah,0,Pigment.Yellow,30); Check(Hit(noah,1).IncomingPercent==45 && noah.Target.PaintPercent==75,"Noah fills an existing matching color fifteen faster");
            var yuna=Fresh(2,4,7,11); Paint(yuna,0,Pigment.Red,70); Hit(yuna,1);
            Check(yuna.Painters.All(p=>p.Shield>=3) && yuna.Painters.Where((p,i)=>i!=1).All(p=>p.Shield==3),"Yuna reaction shields all four living allies");
            var raon=Fresh(2,5,7,11); Hit(raon,1,TimingGrade.Perfect);
            Check(raon.Painters[1].Charge==25 && raon.Painters.Where((p,i)=>i!=1).All(p=>p.Charge==5),"Raon perfect charges the whole party");
            var miru=Fresh(); Check(Hit(miru,2).IncomingPercent==40,"Miru's timed hit deposits forty percent");
            var haeon=Fresh(2,3,7,11); Paint(haeon,0,Pigment.Red,70); Hit(haeon,2);
            Check(haeon.Enemies[0].DamageReduction>=3 && haeon.Enemies[1].DamageReduction==0,"Haeon reaction weakens only its target");
            var ian=Fresh(2,3,8,11); var ripple=Hit(ian,2);
            Check(ripple.IncomingPercent==45 && ripple.Splashes.Count==0,"Ian lays down forty-five percent on an empty target without area damage");
            var below=Fresh(2,3,7,11); Paint(below,0,Pigment.Red,10); Check(Hit(below,2).Splashes.Count==0,"purple remains single target at low concentration");
            var soi=Fresh(); foreach(var p in soi.Painters) Set(p,"Health",19); Paint(soi,0,Pigment.Red,70); Hit(soi,3);
            Check(soi.Painters.Take(3).All(p=>p.Health==21),"Soi's reaction heals the other three painters");
            var luna=Fresh(2,3,7,10); Paint(luna,0,Pigment.Yellow,70); Hit(luna,3);
            Check(luna.Painters[3].Charge==45,"Luna earns fifteen extra charge from mixing");
            var monet=Fresh(2,3,7,11); Set(monet.Painters[3],"Charge",100); Hit(monet,3,TimingGrade.Good,AttackSource.Skill);
            Check(monet.Painters[3].Charge==100-monet.Painters[3].Definition.SkillCost+25,"Monet pays the skill cost and recovers twenty-five charge");
            var pureModel=Fresh(2,3,7,11); Paint(pureModel,0,Pigment.Red,90); var saturation=Hit(pureModel,0,TimingGrade.Miss,AttackSource.Normal);
            Check(saturation.Reaction.IsPure && saturation.Splashes.Count==1 && pureModel.Target.Paint==null && pureModel.Enemies[1].Paint==Pigment.Red && pureModel.Enemies[1].PaintPercent==15,"one-hundred-percent burst consumes target paint and spreads a new dab");
            Check(pureModel.Painters[0].Charge==40,"saturation rewards additional charge");
            Check(Enum.GetValues(typeof(Pigment)).Length==7 && CombatModel.Recipes.Count==21 && CombatModel.NativeEffects.Count==7,"seven base colors and every unordered two-color pair");
            foreach(Pigment a in Enum.GetValues(typeof(Pigment))) foreach(Pigment b in Enum.GetValues(typeof(Pigment)))
                if(a!=b) Check(CombatModel.FindRecipe(a,b)!=null && CombatModel.FindRecipe(a,b)==CombatModel.FindRecipe(b,a),"complete symmetric seven-color recipe lookup");
            var amber=Fresh(12,3,7,11); Paint(amber,0,Pigment.Orange,90); var burn=Hit(amber,0,TimingGrade.Miss,AttackSource.Normal);
            Check(burn.Reaction.IsPure && amber.Target.Burn==(int)Math.Round(8*CombatModel.PurePotency,MidpointRounding.AwayFromZero)+2 && amber.Target.BurnTurns==2 && burn.Splashes.Count==0,"orange saturation applies two stronger burn ticks, not an area explosion");
            var sprout=Fresh(14,3,7,11); Set(sprout.Painters[0],"Health",5); Paint(sprout,0,Pigment.Green,90); var absorb=Hit(sprout,0,TimingGrade.Miss,AttackSource.Normal);
            Check(sprout.Painters[0].Health==Math.Min(PainterState.MaxHealth,5+(int)Math.Round(12*CombatModel.PurePotency,MidpointRounding.AwayFromZero)+3) && sprout.Painters[0].Shield==(int)Math.Round(8*CombatModel.PurePotency,MidpointRounding.AwayFromZero) && absorb.Splashes.Count==0,"green saturation restores the caster plus Sprout passive");
            var violet=Fresh(16,3,7,11); Paint(violet,0,Pigment.Purple,90); var mark=Hit(violet,0,TimingGrade.Miss,AttackSource.Normal);
            Check(violet.Target.ExposureBonus==(int)Math.Round(12*CombatModel.PurePotency,MidpointRounding.AwayFromZero)+4 && mark.Splashes.Count==0,"purple saturation and Engrave build a single-target weak spot");
            var alchemy=Fresh(17,3,7,11); Paint(alchemy,0,Pigment.White,70); var residue=Hit(alchemy,0);
            Check(alchemy.Target.Paint==Pigment.Purple && alchemy.Target.PaintPercent>=10 && residue.Reaction!=null,"Alchemy keeps its finishing pigment after a mixture");
            var regen=Fresh(14,3,7,11); Paint(regen,0,Pigment.Yellow,70); foreach(var ally in regen.Painters) Set(ally,"Health",10); Hit(regen,0);
            Check(regen.Painters.All(p=>p.Health>10),"lime mixture heals the party without requiring white pigment");
            var mint=Fresh(14,3,7,11); Paint(mint,0,Pigment.White,70); Hit(mint,0);
            Check(mint.Painters[0].Shield>0,"mint grants a shield without requiring yellow pigment");
            var dead=Fresh(2,3,7,11); Set(dead.Painters[1],"Health",0); Paint(dead,0,Pigment.Blue,70); Hit(dead,0);
            Check(dead.Painters[1].Charge==0 && !dead.CanAct(1),"dead allies receive neither charge nor turns");
            var multi=Fresh(2,5,7,11);
            Set(multi.Target,"Health",190);
            Set(multi.Painters[3],"Health",5);
            Hit(multi,0); Finish(multi);
            var blueLayer=Hit(multi,2); Finish(multi);
            Check(blueLayer.Reaction==null && multi.Target.PaintLayers.Select(l=>l.Color).SequenceEqual(new[]{Pigment.Red,Pigment.Blue}) && Near(multi.Target.PaintPercent,60),"two colors accumulate without an early burst");
            Hit(multi,1); Finish(multi);
            Check(Near(multi.Target.PaintPercent,90) && multi.Target.PaintLayers.Count==3,"three colors remain queued below one hundred");
            while(multi.Phase==BattlePhase.Enemy) { Check(multi.ApplyEnemyAction(TimingGrade.Miss) && multi.CompleteResolution(),"carry the ninety-percent sequence into the next turn"); }
            Check(multi.SelectPainter(3),"choose white for chain preview");
            var forecast=multi.PreviewReactions();
            Check(forecast.Count==3 && Near(multi.Target.PaintPercent,90) && multi.Target.PaintLayers.Count==3,"preview lists all three steps without mutating paint");
            var sequence=Hit(multi,3);
            Check(sequence.Steps.Count==3 && sequence.Steps.Select(s=>s.Reaction.BaseColor).SequenceEqual(new[]{Pigment.Red,Pigment.Blue,Pigment.Yellow}) && sequence.Steps.Select(s=>s.Reaction.FinishColor).SequenceEqual(new[]{Pigment.Blue,Pigment.Yellow,Pigment.White}),"red-blue-yellow-white resolves RB then BY then YW in arrival order");
            Check(sequence.Steps[0].Reaction.RemainingPaint.Select(l=>l.Color).SequenceEqual(new[]{Pigment.Blue,Pigment.Yellow,Pigment.White}) && sequence.Steps[1].Reaction.RemainingPaint.Select(l=>l.Color).SequenceEqual(new[]{Pigment.Yellow,Pigment.White}),"each detonation removes only the leading layer before the next pair");
            Check(sequence.ConsumedPercent==100 && Near(multi.Target.PaintPercent,20) && multi.Target.PaintLayers.Count==1 && multi.Target.Paint==Pigment.White,"one gauge consumed, exact incoming-color overflow starts next gauge");
            Check(sequence.Outgoing==(sequence.Contact?.Result.Outgoing ?? 0)+sequence.Steps.Sum(s=>s.Outgoing) && sequence.Steps.Select(s=>s.Reaction.ContributionPercent).SequenceEqual(new[]{60d,60d,40d}) && sequence.Steps[2].Shielded>0 && sequence.Healed>0,"each chained pair uses its original share of the consumed full gauge for damage, support and echoes");
            Check(sequence.Contact!=null && sequence.Contact.Result.IncomingPercent==30 && sequence.Steps.All(s=>s.IncomingPercent==0) && multi.ActionsRemaining==2,"basic contact adds paint once and each later reaction spends no extra action");
            var triple=Fresh(2,5,7,11); Paint(triple,0,Pigment.Red,40); Hit(triple,2); Finish(triple); var twoBursts=Hit(triple,1);
            Check(twoBursts.Steps.Count==2 && twoBursts.Steps[0].Recipe==CombatModel.FindRecipe(Pigment.Red,Pigment.Blue) && twoBursts.Steps[1].Recipe==CombatModel.FindRecipe(Pigment.Blue,Pigment.Yellow) && triple.Target.PaintLayers.Count==0,"exact one hundred with three colors produces exactly RB then BY, with no final pure-color burst");
            var pureOverflow=Fresh(0,2,7,11); Paint(pureOverflow,0,Pigment.Red,90); var over=Hit(pureOverflow,1);
            Check(over.Reaction.IsPure && Near(pureOverflow.Target.PaintPercent,20) && pureOverflow.Target.Paint==Pigment.Red,"single-color burst also carries excess twenty percent forward");
            var repeat=Fresh(0,2,7,11); Set(repeat.Target,"Health",190); Hit(repeat,0); Finish(repeat); Hit(repeat,2); Finish(repeat); Hit(repeat,1); Finish(repeat);
            while(repeat.Phase==BattlePhase.Enemy)Check(repeat.ApplyEnemyAction(TimingGrade.Miss) && repeat.CompleteResolution(),"carry repeated-color layers through the shared-action boundary");
            var repeatChain=Hit(repeat,3);
            Check(repeatChain.Steps.Count==3 && repeatChain.Steps[0].Reaction.BaseColor==Pigment.Red && repeatChain.Steps[1].Reaction.BaseColor==Pigment.Blue && repeatChain.Steps[1].Reaction.FinishColor==Pigment.Red,"same color separated by another color retains its place in the queue");
            foreach(Pigment color in Enum.GetValues(typeof(Pigment)))
            {
                int id=PainterRoster.DefaultId(color);
                var build=Fresh(new[]{id}.Concat(PainterRoster.All.Select(p=>p.Id).Where(other=>other!=id).Take(3)).ToArray());
                foreach(var ally in build.Painters) Set(ally,"Health",10);
                var dab=Hit(build,0);
                Check(build.Target.PaintPercent>0 && build.Target.PaintPercent<100 && dab.Reaction==null && dab.Steps.Count==1,"paint builds below one hundred without a reaction");
                Check(dab.Outgoing==CombatModel.BaseDamage+3 && dab.Healed==0 && dab.Shielded==0 && dab.Splashes.Count==0 && build.Target.Burn==0 && build.Target.ExposureBonus==0 && build.Target.DamageReduction==0 && build.Painters.All(p=>p.Health==10 && p.Shield==0),"basic pigment effects wait for a full gauge");
            }
            CombatModel ChainTarget(int health)
            {
                var m=Fresh(2,5,7,11);
                var layers=new[]{new PaintLayer(Pigment.Red,30),new PaintLayer(Pigment.Blue,30),new PaintLayer(Pigment.Yellow,30)};
                typeof(EnemyState).GetMethod("SetPaintLayers",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(m.Target,new object[]{layers});
                Set(m.Target,"Health",health); foreach(var ally in m.Painters) Set(ally,"Health",5);
                return m;
            }
            var surviving=ChainTarget(190); var fullChain=Hit(surviving,3);
            Check(fullChain.Steps.Count==3,"living target receives all chained pairs");
            var firstKill=ChainTarget(1); var firstLast=Hit(firstKill,3);
            Check(!firstKill.Target.Alive && firstLast.Steps.Count==1 && firstLast.Steps[0].Reaction==null && firstLast.Contact==null && firstLast.Outgoing==firstLast.Steps[0].Outgoing,"a lethal basic contact does not create post-death color reactions");
            Check(firstKill.Painters.All(p=>p.Health==5 && p.Shield==0) && firstLast.Splashes.Count==0,"canceled yellow-white reaction grants no healing, shields or spread");
            var middleKill=ChainTarget((fullChain.Contact?.Result.Outgoing ?? 0)+fullChain.Steps[0].Outgoing+1); var middleLast=Hit(middleKill,3);
            Check(!middleKill.Target.Alive && middleLast.Steps.Count==2 && middleLast.Steps[1].Reaction!=null && middleLast.Steps.All(s=>s.Recipe!=CombatModel.FindRecipe(Pigment.Yellow,Pigment.White)),"lethal middle reaction plays and the remaining pair is canceled");
            bool rejected=false; try { CombatModel.EvaluateReaction(Pigment.Red,double.NaN,Pigment.Blue,10); } catch(ArgumentOutOfRangeException) { rejected=true; }
            Check(rejected && CombatModel.Judge(double.NaN)==TimingGrade.Miss && CombatModel.JudgeDefense(CombatModel.EnemyContactSeconds)==TimingGrade.Perfect,"invalid inputs and defense timing");
            foreach(int shield in new[]{0,3,50}) foreach(var defense in new[]{TimingGrade.Miss,TimingGrade.Perfect})
            {
                var ward=Fresh();
                for(int i=0;i<CombatModel.TurnActionLimit;i++) { ward.SelectPainter(i); ward.Wait(); ward.CompletePlayerAction(); }
                var recipient=ward.Defender; Set(recipient,"Shield",shield);
                int hp=recipient.Health,raw=ward.IncomingBeforeShield;
                Check(raw>0 && ward.CanDefend,"shielded hits retain the defense opportunity");
                int absorbed=defense==TimingGrade.Miss ? Math.Min(shield,raw) : 0;
                Check(ward.IncomingDamage==Math.Max(0,raw-shield),"shield preview shows only HP overflow");
                Check(ward.ApplyEnemyAction(defense),"shielded enemy action resolves");
                Check(recipient.Shield==shield-absorbed && recipient.Health==hp-(defense==TimingGrade.Miss ? raw-absorbed : 0),"shield consumes only absorbed damage, perfect defense preserves it");
                Check(!ward.ApplyEnemyAction(defense) && recipient.Shield==shield-absorbed,"shield absorption cannot apply twice");
            }
            // Drive complete expeditions with every roster, exercising four actions, enemy phases, counters, round cleanup and retries.
            foreach(var roster in new[]{new[]{0,3,6,9},new[]{1,4,7,10},new[]{2,5,8,11},new[]{12,13,14,16},new[]{15,17,0,6}}) foreach(var map in Expeditions.Maps)
            {
                var run=new CombatModel(); run.SetParty(roster); run.SetMap(map.Id); run.StartBattle();
                for(int step=0;step<400 && !run.Finished;step++)
                {
                    if(run.Phase==BattlePhase.RoundCleared) { Check(run.AdvanceRound(),"advance round"); continue; }
                    if(run.Phase==BattlePhase.Enemy)
                    {
                        var defender=run.Defender; int hp=defender.Health; bool melee=run.CanDefend && !run.Intent.Ranged;
                        Check(run.ApplyEnemyAction(TimingGrade.Perfect) && defender.Health==hp,"perfect defense preserves defender health");
                        if(melee && run.ActingEnemy.Alive) { Check(run.ApplyCounter(out var counter) && counter.IncomingPercent==10 && counter.ActorIndex==run.DefenderIndex,"counter keeps weak dose and exact defender identity"); }
                        Check(run.CompleteResolution(),"complete enemy action"); continue;
                    }
                    if(run.ActionsRemaining==0) { Check(run.EndPlayerTurn(),"end turn without spending the remaining skill resource"); continue; }
                    int slot=Enumerable.Range(0,4).First(i=>run.CanAct(i));
                    var result=Hit(run,slot,TimingGrade.Perfect,run.Painters[slot].SkillReady ? AttackSource.Skill : AttackSource.Timed); Finish(run);
                }
                Check(run.Phase==BattlePhase.Won && run.Round==3,"every roster clears every map and boss");
                Check(run.Restart(false) && run.Painters.Count==4 && run.Painters.All(p=>p.Health==24 && p.Charge==0) && run.Enemies.All(e=>e.PaintPercent==0),"retry clears health, paint and charge state");
            }
            var loss=Fresh();
            for(int step=0;step<300 && !loss.Finished;step++)
            {
                if(loss.Phase==BattlePhase.Enemy) { loss.ApplyEnemyAction(); loss.CompleteResolution(); }
                else { loss.SelectPainter(Enumerable.Range(0,4).First(i=>loss.CanAct(i))); loss.Wait(); loss.CompletePlayerAction(); }
            }
            Check(loss.Phase==BattlePhase.Lost,"all-four-painter defeat reaches loss");
            return $"PASS: {passed} assertions; four independent slots, 18 passives, seven native pigments, 21 ratios, charge/skills, saturation, spread/chains, counters, 15 expeditions and retries.";
        }
        public static string RunTimingDefense()
        {
            int checks=0;
            void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);checks++;}
            void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
            foreach(var actor in PainterRoster.All)
            {
                var times=new System.Collections.Generic.List<double>{actor.AttackContactSeconds};
                for(int part=1;part<actor.AttackHits;part++)times.Add(actor.FollowupContactSeconds(part));
                foreach(double target in times)foreach(int side in new[]{-1,1})
                {
                    Check(CombatModel.JudgeAt(target+side*CombatModel.PerfectWindow,target)==TimingGrade.Perfect,"floating-point rounding cannot exclude the exact Perfect boundary");
                    Check(CombatModel.JudgeAt(target+side*.080,target)==TimingGrade.Perfect,"all basic/skill/combo profiles accept80ms as Perfect");
                    Check(CombatModel.JudgeAt(target+side*.150,target)==TimingGrade.Good,"all attack profiles accept150ms as Good");
                    Check(CombatModel.JudgeAt(target+side*.200,target)==TimingGrade.Miss,"clearly off-beat attack still misses");
                }
            }
            foreach(int side in new[]{-1,1})
            {
                Check(CombatModel.JudgeDefense(CombatModel.EnemyContactSeconds+side*.080)==TimingGrade.Perfect,"defense uses the same wider Perfect window");
                Check(CombatModel.JudgeDefense(CombatModel.EnemyContactSeconds+side*.150)==TimingGrade.Good,"defense uses the same wider Good window");
            }
            Check(CombatModel.JudgeAt(double.NaN,1)==TimingGrade.Miss && CombatModel.JudgeAt(1,double.NaN)==TimingGrade.Miss && CombatModel.JudgeAt(1,0)==TimingGrade.Miss,"invalid clock inputs remain rejected");
            foreach(var map in Expeditions.Maps)foreach(int id in Enumerable.Range(0,18))foreach(bool ranged in new[]{true,false})foreach(var grade in new[]{TimingGrade.Miss,TimingGrade.Good,TimingGrade.Perfect})foreach(int initialCharge in new[]{0,95,100})
            {
                var m=new CombatModel();m.SetParty(new[]{id,(id+1)%18,(id+2)%18,(id+3)%18});m.SetMap(map.Id);m.StartBattle();
                foreach(var e in m.Enemies)Set(e,"Health",500);
                int safety=0;
                while(!(m.Phase==BattlePhase.Enemy && m.CanDefend && m.Intent.Ranged==ranged))
                {
                    if(++safety>90)throw new InvalidOperationException("no matching defense opportunity");
                    if(m.Phase==BattlePhase.Choose)m.EndPlayerTurn();
                    else if(m.Phase==BattlePhase.Enemy){m.ApplyEnemyAction(TimingGrade.Good);m.ApplyCounter(out _);m.CompleteResolution();}
                    else throw new InvalidOperationException("unexpected setup phase "+m.Phase);
                }
                foreach(var e in m.Enemies){Set(e,"Health",500);Set(e,"Burn",0);Set(e,"BurnTurns",0);Set(e,"ExposureBonus",0);Set(e,"Stopped",e!=m.ActingEnemy);}
                var enemy=m.ActingEnemy;var defender=m.Defender;Set(defender,"Charge",initialCharge);Set(defender,"Health",24);Set(defender,"Shield",3);
                var layers=enemy.GetType().GetMethod("SetPaintLayers",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);layers.Invoke(enemy,new object[]{Array.Empty<PaintLayer>()});
                int hp=defender.Health,shield=defender.Shield,actions=m.ActionsRemaining,raw=m.IncomingBeforeShield;
                Check(m.ApplyEnemyAction(grade),"defense contact resolves");
                int bonus=grade==TimingGrade.Perfect ? ranged ? 15 : 10 : 0;
                Check(defender.Charge==Math.Min(100,initialCharge+bonus),"accurate defense grants bounded resource once at contact");
                Check(defender.Health==hp-(grade==TimingGrade.Miss ? Math.Max(0,raw-shield) : 0) && defender.Shield==(grade==TimingGrade.Miss ? Math.Max(0,shield-raw) : shield),"Good and Perfect still preserve full HP and shield");
                int awarded=defender.Charge;Check(!m.ApplyEnemyAction(grade) && defender.Charge==awarded,"duplicate defense cannot grant resources twice");
                bool counter=m.ApplyCounter(out var result);
                Check(counter==(!ranged && grade!=TimingGrade.Miss),"only successful melee defenses counter");
                if(counter)
                {
                    Check(result.Outgoing==(grade==TimingGrade.Perfect ? 12 : 6) && result.IncomingPercent==10 && !result.Critical,"perfect parry doubles base counter without stronger paint or attack critical");
                    Check(defender.Charge==Math.Min(100,initialCharge+bonus+10),"existing counter charge is added once after defense bonus");
                }
                awarded=defender.Charge;Check(!m.ApplyCounter(out _) && defender.Charge==awarded && m.ActionsRemaining==actions,"duplicate/invalid counters cannot pay charge or shared actions");
                Check(m.CompleteResolution(),"defense chain completes");
                Check(!m.ApplyCounter(out _),"counter grade cannot leak to next enemy");
            }
            var stopped=new CombatModel();stopped.StartBattle();stopped.EndPlayerTurn();Set(stopped.ActingEnemy,"Stopped",true);var ally=stopped.Defender;Set(ally,"Charge",0);
            Check(stopped.ApplyEnemyAction(TimingGrade.Perfect) && ally.Charge==0 && !stopped.ApplyCounter(),"no reward for a stopped enemy's non-attack");
            var guard=new CombatModel();guard.StartBattle();Set(guard,"Phase",BattlePhase.RoundCleared);guard.AdvanceRound();guard.EndPlayerTurn();
            while(guard.Phase==BattlePhase.Enemy && !guard.Intent.Guard){guard.ApplyEnemyAction(TimingGrade.Good);guard.ApplyCounter();guard.CompleteResolution();}
            Check(guard.Phase==BattlePhase.Enemy && guard.Intent.Guard,"guard scenario exists");var guarded=guard.Defender;Set(guarded,"Charge",0);
            Check(guard.ApplyEnemyAction(TimingGrade.Perfect) && guarded.Charge==0 && !guard.ApplyCounter(),"no farming charge from a guard stance");
            return $"PASS: {checks} timing/defense assertions; all18 attack/skill/combo windows,3maps,grade/resource caps,full defense,double counter,once-only rewards,no-action cost and no non-attack rewards.";
        }

        public static async Task<string> PlayThrough(Action<CombatController> onVictory=null)
        {
            if(!EditorApplication.isPlaying) throw new InvalidOperationException("Play Mode required.");
            async Task Until(Func<bool> condition,string label,double timeout=12)
            {
                double end=EditorApplication.timeSinceStartup+timeout;
                while(!condition()) { if(EditorApplication.timeSinceStartup>end) throw new InvalidOperationException(label); await Task.Delay(8); }
            }
            int attacks=0, ranged=0, melee=0,comboInputs=0;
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
                    if(model.Selected.Count==0) c.ChoosePainter(Enumerable.Range(0,4).First(i=>model.CanSelectPainter(i)));
                    var actor=model.SelectedPainterIndex;
                    int turn=model.Turn;
                    bool usedSkill=model.SelectedPainter.SkillReady;
                    if(usedSkill) c.UseSkill(); else c.Proceed();
                    // Pause must freeze the painter's timing window.
                    if(attacks==0)
                    {
                        c.SetPaused(true); double frozen=c.TimingElapsed; await Task.Delay(120);
                        if(Math.Abs(c.TimingElapsed-frozen)>.005) throw new InvalidOperationException("Pause changed timing.");
                        c.SetPaused(false);
                    }
                    await Until(()=>c.AttackElapsed>=c.AttackTargetSeconds-.025,"attack timing"); c.Proceed(); attacks++;
                    double animationDeadline=EditorApplication.timeSinceStartup+16;
                    while(model.Phase==BattlePhase.Timing || model.Phase==BattlePhase.Resolving || model.Phase==BattlePhase.Enemy)
                    {
                        if(EditorApplication.timeSinceStartup>animationDeadline) throw new InvalidOperationException("Attack presentation stalled.");
                        if(model.Phase==BattlePhase.Resolving && c.AwaitingAttackInput && c.AttackElapsed>=c.AttackTargetSeconds-.025){c.Proceed();comboInputs++;}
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
                    if(!usedSkill && model.Phase==BattlePhase.Choose && model.Turn==turn && model.CanAct(actor)) throw new InvalidOperationException("Painter acted twice in one turn.");
                }
                if(model.Phase!=BattlePhase.Won || !GameObject.Find("End screen")) throw new InvalidOperationException("Boss victory missing.");
                onVictory?.Invoke(c);
                c.Proceed();
                if(model.Round!=1 || model.Painters.Any(p=>p.Health!=24) || model.Enemies.Any(e=>e.PaintPercent!=0)) throw new InvalidOperationException("Retry leaked state.");
                c.ReturnToFormation();
                await Until(()=>UnityEngine.Object.FindAnyObjectByType<FormationScreen>() && GameObject.Find("Map selection"),"return to maps");
            }
            if(ranged==0 || melee==0) throw new InvalidOperationException("Defense types were not both exercised.");
            return $"PASS: three independent live maps, 9 rounds, 3 bosses, {attacks} attacks, {comboInputs} follow-up inputs, {ranged} ranged blocks, {melee} melee counters, minimal HUD, pause/retry/map return.";
        }
    }
}
