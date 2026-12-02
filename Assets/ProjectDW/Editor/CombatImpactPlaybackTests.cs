using System;
using System.Linq;
using System.Reflection;
using ProjectDW.Combat;
using UnityEditor;

namespace ProjectDW.Editor
{
    public static class CombatImpactPlaybackTests
    {
        [MenuItem("ProjectDW/Run Impact Delivery Tests")]
        public static string RunAll()
        {
            int passed=0,scenarios=0;
            void Check(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); passed++; }
            void Set(object owner,string property,object value) => owner.GetType().GetProperty(property).SetValue(owner,value);
            string Status(EnemyState enemy) => $"{enemy.Burn}/{enemy.BurnTurns}/{enemy.DamageReduction}/{enemy.ExposureBonus}/{enemy.Stopped}";
            string PaintState(EnemyState enemy) => string.Join("|",enemy.PaintLayers.Select(layer=>$"{layer.Color}:{layer.Percent:R}"));
            void Paint(EnemyState enemy,params PaintLayer[] layers) =>
                enemy.GetType().GetMethod("SetPaintLayers",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(enemy,new object[]{layers});
            CombatModel Fresh(int id)
            {
                var model=new CombatModel();
                model.SetParty(new[]{id,(id+1)%18,(id+2)%18,(id+3)%18}); model.StartBattle();
                foreach(var painter in model.Painters) { Set(painter,"Health",8); Set(painter,"Shield",3); Set(painter,"Charge",17); }
                foreach(var enemy in model.Enemies) Set(enemy,"Health",190);
                return model;
            }
            void Verify(CombatModel model,AttackSource source)
            {
                scenarios++;
                var beforeEnemy=model.Enemies.Select(e=>e.Health).ToArray();
                var beforeEffects=model.Enemies.Select(Status).ToArray();
                var beforePaint=model.Enemies.Select(PaintState).ToArray();
                var beforeHealth=model.Painters.Select(p=>p.Health).ToArray();
                var beforeShield=model.Painters.Select(p=>p.Shield).ToArray();
                var beforeCharge=model.Painters.Select(p=>p.Charge).ToArray();
                model.SelectPainter(0); Check(model.BeginTiming(source==AttackSource.Skill),"timing begins");
                var delivery=new CombatImpactPlayback(model);
                Check(model.TryResolve(TimingGrade.Perfect,out var result,source),"resolution plans action");
                var expectedEnemy=model.Enemies.Select(e=>e.Health).ToArray();
                var expectedEffects=model.Enemies.Select(Status).ToArray();
                var expectedPaint=model.Enemies.Select(PaintState).ToArray();
                var expectedHealth=model.Painters.Select(p=>p.Health).ToArray();
                var expectedShield=model.Painters.Select(p=>p.Shield).ToArray();
                var expectedCharge=model.Painters.Select(p=>p.Charge).ToArray();
                delivery.Defer(result);
                Check(model.Enemies.Select(e=>e.Health).SequenceEqual(beforeEnemy),"no enemy takes damage before its effect");
                Check(model.Enemies.Select(Status).SequenceEqual(beforeEffects),"debuffs do not appear before recipient impact");
                Check(model.Enemies.Select(PaintState).SequenceEqual(beforePaint),"paint stacks wait for each recipient impact");
                Check(model.Painters.Select(p=>p.Health).SequenceEqual(beforeHealth) && model.Painters.Select(p=>p.Shield).SequenceEqual(beforeShield),"support waits for recipient");
                for(int i=0;i<model.Painters.Count;i++)
                    Check(model.Painters[i].Charge==(source==AttackSource.Skill && i==0 ? beforeCharge[i]-model.Painters[i].Definition.SkillCost : beforeCharge[i]),"only skill cost is spent before arrival");
                if(result.Contact!=null)
                {
                    int health=model.Enemies[result.TargetIndex].Health;
                    Check(!delivery.ApplyTarget(0),"a full gauge effect cannot precede the basic attack");
                    Check(delivery.ApplyContact(),"basic attack is delivered before full-gauge effects");
                    Check(model.Enemies[result.TargetIndex].Health==Math.Max(0,health-result.Contact.Result.Outgoing),"the triggering basic attack has its own damage");
                    Check(!delivery.ApplyContact(),"basic contact is idempotent");
                    foreach(var ally in result.Contact.Result.Allies)
                    {Check(delivery.ApplyContactAlly(ally.PainterIndex),"contact support arrives");Check(!delivery.ApplyContactAlly(ally.PainterIndex),"contact support is idempotent");}
                    for(int s=0;s<result.Contact.Result.Splashes.Count;s++)
                    {Check(delivery.ApplyContactSplash(s),"contact splash arrives");Check(!delivery.ApplyContactSplash(s),"contact splash is idempotent");}
                }
                var steps=result.Steps;
                for(int s=0;s<steps.Count;s++)
                {
                    var step=steps[s]; var untouched=model.Enemies.Select(e=>e.Health).ToArray();
                    Check(delivery.ApplyTarget(s),"target receives one impact");
                    Check(model.Enemies[step.TargetIndex].Health==Math.Max(0,untouched[step.TargetIndex]-step.Outgoing),"exact main damage delivered");
                    for(int e=0;e<untouched.Length;e++) if(e!=step.TargetIndex)
                        Check(model.Enemies[e].Health==untouched[e],"splash recipient waits for its own arrival");
                    Check(!delivery.ApplyTarget(s),"duplicate target callback ignored");
                    for(int splash=0;splash<step.Splashes.Count;splash++)
                    {
                        var hit=step.Splashes[splash]; int health=model.Enemies[hit.TargetIndex].Health;
                        Check(delivery.ApplySplash(s,splash),"splash arrives");
                        Check(model.Enemies[hit.TargetIndex].Health==Math.Max(0,health-hit.Damage),"exact splash damage delivered");
                        Check(!delivery.ApplySplash(s,splash),"duplicate splash ignored");
                    }
                    foreach(var ally in step.Allies)
                    {
                        Check(delivery.ApplyAlly(s,ally.PainterIndex),"support arrives at its painter");
                        Check(!delivery.ApplyAlly(s,ally.PainterIndex),"duplicate support ignored");
                    }
                }
                Check(model.Enemies.Select(e=>e.Health).SequenceEqual(expectedEnemy),"delivered enemy HP equals planned rules");
                Check(model.Enemies.Select(Status).SequenceEqual(expectedEffects),"delivered debuffs equal planned rules");
                Check(model.Enemies.Select(PaintState).SequenceEqual(expectedPaint),"delivered paint and overflow equal planned rules");
                Check(model.Painters.Select(p=>p.Health).SequenceEqual(expectedHealth),"delivered healing equals planned rules");
                Check(model.Painters.Select(p=>p.Shield).SequenceEqual(expectedShield),"delivered shields equal planned rules");
                Check(model.Painters.Select(p=>p.Charge).SequenceEqual(expectedCharge),"delivered charge equals planned rules");
                Check(model.CompletePlayerAction(),"action completes after recipients");
            }
            for(int id=0;id<18;id++) Verify(Fresh(id),AttackSource.Timed);
            for(int id=0;id<18;id++)
            {
                var model=Fresh(id); Set(model.Painters[0],"Charge",100);
                Paint(model.Target,new PaintLayer(Pigment.Blue,35),new PaintLayer(Pigment.Yellow,35));
                Paint(model.Enemies[1],new PaintLayer(Pigment.White,90));
                Verify(model,AttackSource.Skill);
            }
            foreach(var recipe in CombatModel.Recipes)
            {
                var model=Fresh(PainterRoster.DefaultId(recipe.Second));
                Paint(model.Target,new PaintLayer(recipe.First,90)); Verify(model,AttackSource.Timed);
            }
            foreach(Pigment color in Enum.GetValues(typeof(Pigment)))
            {
                var model=Fresh(PainterRoster.DefaultId(color)); Paint(model.Target,new PaintLayer(color,90)); Verify(model,AttackSource.Timed);
            }
            foreach(int health in new[]{1,28,190})
            {
                var model=Fresh(9); Set(model.Target,"Health",health);
                Paint(model.Target,new PaintLayer(Pigment.Red,30),new PaintLayer(Pigment.Blue,30),new PaintLayer(Pigment.Yellow,30));
                Verify(model,AttackSource.Timed);
            }
            var counter=Fresh(0);
            for(int i=0;i<4;i++) { counter.SelectPainter(i); Check(counter.Wait() && counter.CompletePlayerAction(),"prepare counter enemy phase"); }
            while(counter.Intent.Ranged)
                Check(counter.ApplyEnemyAction(TimingGrade.Perfect) && counter.CompleteResolution(),"block ranged enemy before melee counter");
            Paint(counter.ActingEnemy,new PaintLayer(counter.Defender.Color,90));
            Check(counter.ApplyEnemyAction(TimingGrade.Perfect),"parry melee contact");
            int counterTarget=counter.Enemies.ToList().IndexOf(counter.ActingEnemy), counterHp=counter.ActingEnemy.Health;
            var counterBeforePaint=counter.Enemies.Select(PaintState).ToArray();
            var counterPlayback=new CombatImpactPlayback(counter);
            Check(counter.ApplyCounter(out var counterResult),"plan painted counter");
            var expectedCounterHealth=counter.Enemies.Select(e=>e.Health).ToArray();
            var expectedCounterPaint=counter.Enemies.Select(PaintState).ToArray();
            var expectedCounterCharge=counter.Painters.Select(p=>p.Charge).ToArray();
            counterPlayback.Defer(counterResult);
            Check(counter.Enemies[counterTarget].Health==counterHp,"counter effect waits at the enemy recipient");
            Check(counter.Enemies.Select(PaintState).SequenceEqual(counterBeforePaint),"counter paint waits for the enemy recipient");
            if(counterResult.Contact!=null)
            {
                Check(counterPlayback.ApplyContact(),"counter's basic contact precedes its full-gauge effect");
                foreach(var ally in counterResult.Contact.Result.Allies)counterPlayback.ApplyContactAlly(ally.PainterIndex);
                for(int s=0;s<counterResult.Contact.Result.Splashes.Count;s++)counterPlayback.ApplyContactSplash(s);
            }
            for(int i=0;i<counterResult.Steps.Count;i++)
            {
                counterPlayback.ApplyTarget(i);
                for(int s=0;s<counterResult.Steps[i].Splashes.Count;s++) counterPlayback.ApplySplash(i,s);
                foreach(var ally in counterResult.Steps[i].Allies) counterPlayback.ApplyAlly(i,ally.PainterIndex);
            }
            Check(counter.Enemies.Select(e=>e.Health).SequenceEqual(expectedCounterHealth),"counter delivery preserves final damage");
            Check(counter.Enemies.Select(PaintState).SequenceEqual(expectedCounterPaint),"counter preserves final overflow");
            Check(counter.Painters.Select(p=>p.Charge).SequenceEqual(expectedCounterCharge),"counter delivery preserves charge");
            Check(counter.CompleteResolution(),"enemy phase completes after delivered counter"); scenarios++;
            foreach(var grade in new[]{TimingGrade.Good,TimingGrade.Perfect})
            {
                var model=Fresh(0);Paint(model.Target,new PaintLayer(Pigment.Red,70));
                model.SelectPainter(0);Check(model.BeginTiming(),"prepare full gauge basic contact");var playback=new CombatImpactPlayback(model);
                Check(model.TryResolve(grade,out var result),"plan a saturation-triggering basic hit");
                int basic=grade==TimingGrade.Perfect ? 12 : 9;
                Check(result.Contact!=null && result.Contact.Result.Outgoing==basic && result.Steps[0].Outgoing==20,"base timing damage and pure-color damage are independent");
                Check(result.Outgoing==basic+20 && !result.Steps[0].Critical,"the total includes one basic hit and the automatic reaction adds no Perfect label");
                playback.Defer(result);Check(model.Target.Health==190,"damage is deferred until physical contact");
                Check(playback.ApplyContact() && model.Target.Health==190-basic && model.Target.PaintPercent==100,"basic damage and full paint arrive together before the color effect");
                Check(!playback.ApplyContact(),"the full-gauge basic hit cannot be delivered twice");
                Check(playback.ApplyTarget(0) && model.Target.Health==190-basic-20,"the color burst applies only its own later damage");
            }
            foreach(double paint in new[]{0d,70d})
            foreach(var grade in new[]{TimingGrade.Good,TimingGrade.Perfect})
            {
                var model=Fresh(0);Set(model.Painters[0],"Charge",100);
                if(paint>0)Paint(model.Target,new PaintLayer(Pigment.Red,paint));
                model.SelectPainter(0);Check(model.BeginTiming(true),"prepare skill contact");var playback=new CombatImpactPlayback(model);
                Check(model.TryResolve(grade,out var result,AttackSource.Skill),"plan skill before color reaction");
                int skill=grade==TimingGrade.Perfect ? 24 : 21;
                var strike=result.Contact?.Result ?? result.Steps[0];
                Check(strike.Reaction==null && strike.Outgoing==skill,"skill damage remains an independent skill impact");
                playback.Defer(result);Check(model.Target.Health==190 && model.Target.PaintPercent==paint,"skill HP and paint both wait for its own impact");
                Check(result.Contact!=null ? playback.ApplyContact() : playback.ApplyTarget(0),"deliver skill once");
                Check(model.Target.Health==190-skill && model.Target.PaintPercent==paint+45,"skill HP and paint change in the same callback");
                if(result.Contact!=null)
                {
                    Check(result.Steps[0].Reaction!=null && result.Steps[0].Outgoing==20,"color effect follows and excludes skill damage");
                    Check(playback.ApplyTarget(0) && model.Target.Health==190-skill-20 && model.Target.PaintPercent==15,"only the color effect consumes saturation and leaves overflow");
                }
            }
            return $"PASS: {passed} impact delivery assertions across {scenarios} scenarios; no early HP/support, independent recipients, idempotent contacts, exact final rules, lethal chains.";
        }
    }
}
