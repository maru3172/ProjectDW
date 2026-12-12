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
            for(int i=0;i<CombatModel.TurnActionLimit;i++) { counter.SelectPainter(i); Check(counter.Wait() && counter.CompletePlayerAction(),"prepare counter enemy phase"); }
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
                Check(result.Contact!=null && result.Contact.Result.Outgoing==basic && result.Steps[0].Outgoing==(int)Math.Round(20*CombatModel.PurePotency,MidpointRounding.AwayFromZero),"base timing damage and pure-color damage are independent");
                Check(result.Outgoing==basic+(int)Math.Round(20*CombatModel.PurePotency,MidpointRounding.AwayFromZero) && !result.Steps[0].Critical,"the total includes one basic hit and the automatic reaction adds no Perfect label");
                playback.Defer(result);Check(model.Target.Health==190,"damage is deferred until physical contact");
                Check(playback.ApplyContact() && model.Target.Health==190-basic && model.Target.PaintPercent==100,"basic damage and full paint arrive together before the color effect");
                Check(!playback.ApplyContact(),"the full-gauge basic hit cannot be delivered twice");
                Check(playback.ApplyTarget(0) && model.Target.Health==190-basic-(int)Math.Round(20*CombatModel.PurePotency,MidpointRounding.AwayFromZero),"the color burst applies only its own later damage");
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
                    Check(result.Steps[0].Reaction!=null && result.Steps[0].Outgoing==(int)Math.Round(20*CombatModel.PurePotency,MidpointRounding.AwayFromZero),"color effect follows and excludes skill damage");
                    Check(playback.ApplyTarget(0) && model.Target.Health==190-skill-(int)Math.Round(20*CombatModel.PurePotency,MidpointRounding.AwayFromZero) && model.Target.PaintPercent==15,"only the color effect consumes saturation and leaves overflow");
                }
            }
            return $"PASS: {passed} impact delivery assertions across {scenarios} scenarios; no early HP/support, independent recipients, idempotent contacts, exact final rules, lethal chains.";
        }

        [MenuItem("ProjectDW/Run Character Attack Parts Tests")]
        public static string RunAttackParts()
        {
            int checks=0,scenarios=0;
            void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);checks++;}
            void Set(object o,string name,object value)=>o.GetType().GetProperty(name).SetValue(o,value);
            string State(CombatModel m)=>string.Join(";",m.Enemies.Select(e=>$"{e.Health}/{e.Burn}/{e.BurnTurns}/{e.Stopped}/{e.ExposureBonus}/{e.DamageReduction}/{e.IceArmor}/{e.CounterReady}/"+string.Join(",",e.PaintLayers.Select(p=>$"{p.Color}:{p.Percent:R}"))))+"|"+string.Join(";",m.Painters.Select(p=>$"{p.Health}/{p.Shield}/{p.Charge}"));
            CombatModel Fresh(int id)
            {var m=new CombatModel();m.SetParty(new[]{id,(id+1)%18,(id+2)%18,(id+3)%18});m.StartBattle();foreach(var e in m.Enemies)Set(e,"Health",500);foreach(var p in m.Painters){Set(p,"Health",10);Set(p,"Charge",100);}return m;}
            foreach(int id in Enumerable.Range(0,18))foreach(var grade in new[]{TimingGrade.Miss,TimingGrade.Good,TimingGrade.Perfect})foreach(bool skill in new[]{false,true})foreach(double start in new[]{0d,70d,90d})
            {
                scenarios++;var m=Fresh(id);if(start>0)m.Enemies[0].GetType().GetMethod("SetPaintLayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(m.Enemies[0],new object[]{new[]{new PaintLayer(Pigment.Blue,start)}});
                var playback=new CombatImpactPlayback(m);m.SelectPainter(0);m.BeginTiming(skill);Check(m.TryResolve(grade,out var result,skill ? AttackSource.Skill : AttackSource.Timed),"resolve a character attack");string expected=State(m);playback.Defer(result);
                var strike=result.Contact?.Result ?? result.Steps[0];int count=PainterRoster.Get(id).AttackHits;
                Check(count>=1 && count<=3,"profile hit count is bounded");
                Check(!playback.ApplyStrikePart(-1,count,out _) && !playback.ApplyStrikePart(count,count,out _),"invalid part is rejected");
                int damage=0;double paint=0;
                for(int part=0;part<count;part++)
                {
                    int hp=m.Target.Health;double gauge=m.Target.PaintPercent;
                    Check(playback.ApplyStrikePart(part,count,out var fragment),"next hit arrives once");damage+=fragment.Outgoing;paint+=fragment.IncomingPercent;
                    Check(m.Target.Health==hp-fragment.Outgoing,"HP changes on this hit");
                    Check(!playback.ApplyStrikePart(part,count,out _),"duplicate hit cannot repeat damage or paint");
                    if(part<count-1)
                    {
                        Check(Math.Abs(m.Target.PaintPercent-gauge-fragment.IncomingPercent)<.000001,"paint changes simultaneously on intermediate hit");
                        Check(!playback.StrikeComplete && !playback.ApplyStrikePart(part+1,count==3 ? 2 : 3,out _),"part count cannot change midway");
                        if(result.Contact!=null)Check(!playback.ApplyTarget(0),"colour reaction cannot overtake unfinished attack");
                    }
                }
                Check(playback.StrikeComplete && damage==strike.Outgoing && Math.Abs(paint-strike.IncomingPercent)<.000001,"slices conserve total damage and paint");
                Check(m.ActionsRemaining==2,"multiple hits consume only one shared action");
                if(result.Contact!=null)
                {
                    foreach(var ally in strike.Allies)playback.ApplyContactAlly(ally.PainterIndex);
                    for(int i=0;i<strike.Splashes.Count;i++)playback.ApplyContactSplash(i);
                }
                for(int i=0;i<result.Steps.Count;i++)
                {
                    playback.ApplyTarget(i);
                    for(int n=0;n<result.Steps[i].Splashes.Count;n++)playback.ApplySplash(i,n);
                    foreach(var ally in result.Steps[i].Allies)playback.ApplyAlly(i,ally.PainterIndex);
                }
                Check(State(m)==expected,"final state mismatch id="+id+" grade="+grade+" skill="+skill+" paint="+start+" expected="+expected+" actual="+State(m));
            }
            foreach(int health in new[]{1,5,9})
            {
                var m=Fresh(2);Set(m.Target,"Health",health);var p=new CombatImpactPlayback(m);m.SelectPainter(0);m.BeginTiming();m.TryResolve(TimingGrade.Perfect,out var result);p.Defer(result);int delivered=0;
                for(int i=0;i<3;i++){if(!p.ApplyStrikePart(i,3,out _))break;delivered++;if(!m.Target.Alive)break;}
                Check(!m.Target.Alive && delivered==(health+3)/4 && p.StrikeComplete,"kill happens on its actual hit, not after the combo");
                Check(!p.ApplyStrikePart(delivered,3,out _),"remaining hits are cancelled after death");
            }
            var physical=Fresh(2);var physicalPlayback=new CombatImpactPlayback(physical);var onlyDamage=new TurnResult(null,TimingGrade.Perfect,11,0,0,false,false,source:AttackSource.Timed,incomingPercent:0,actorIndex:0);physicalPlayback.Defer(onlyDamage);
            int total=0;for(int part=0;part<3;part++){Check(physicalPlayback.ApplyStrikePart(part,3,out var fragment),"zero-paint contact supports physical-only future attack");total+=fragment.Outgoing;Check(physical.Target.PaintPercent==0,"physical-only contact never adds pigment");}
            Check(total==11 && physical.Target.Health==489,"physical-only integer remainder is conserved");
            Check(PainterRoster.All.Select(p=>p.AttackMotion).Distinct().Count()==5 && PainterRoster.All.Select(p=>p.AttackHits).Distinct().Count()==3,"roster has five motions and three hit counts independent of colour");
            return $"PASS: {checks} character attack assertions across {scenarios} plans; 18 painters, three grades, basic/skill, three paint states; per-hit HP/paint, conservation, exact final rules, duplicate/order rejection, early lethal cancellation and zero-paint physical support.";
        }

        [MenuItem("ProjectDW/Run Per Hit Timing Tests")]
        public static string RunPerHitTiming()
        {
            int checks=0,scenarios=0,uniform=0;
            void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);checks++;}
            void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
            string State(CombatModel m)=>string.Join(";",m.Enemies.Select(e=>$"{e.Health}/{e.Burn}/{e.BurnTurns}/{e.Stopped}/{e.ExposureBonus}/{e.DamageReduction}/{e.IceArmor}/{e.CounterReady}/"+string.Join(",",e.PaintLayers.Select(p=>$"{p.Color}:{Math.Round(p.Percent,8)}"))))+"|"+string.Join(";",m.Painters.Select(p=>$"{p.Health}/{p.Shield}/{p.Charge}"));
            CombatModel Fresh(int id,MapId map,double paint,bool skill)
            {
                var m=new CombatModel();m.SetParty(new[]{id,(id+1)%18,(id+2)%18,(id+3)%18});m.SetMap(map);m.StartBattle();
                foreach(var e in m.Enemies)Set(e,"Health",500);foreach(var p in m.Painters){Set(p,"Health",10);Set(p,"Charge",17);Set(p,"Shield",3);}Set(m.Painters[0],"Charge",skill ? 100 : 0);
                if(paint>0)m.Target.GetType().GetMethod("SetPaintLayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(m.Target,new object[]{new[]{new PaintLayer(Pigment.Blue,paint)}});return m;
            }
            void Deliver(ComboAttackPlayback combo)
            {
                var r=combo.Result;var p=combo.Delivery;
                if(r.Contact!=null){foreach(var a in r.Contact.Result.Allies)p.ApplyContactAlly(a.PainterIndex);for(int n=0;n<r.Contact.Result.Splashes.Count;n++)p.ApplyContactSplash(n);}
                for(int i=0;i<r.Steps.Count;i++){p.ApplyTarget(i);for(int n=0;n<r.Steps[i].Splashes.Count;n++)p.ApplySplash(i,n);foreach(var a in r.Steps[i].Allies)p.ApplyAlly(i,a.PainterIndex);}
            }
            foreach(int id in Enumerable.Range(0,18))foreach(var map in new[]{MapId.MistForest,MapId.Snowfield,MapId.Village})foreach(bool skill in new[]{false,true})foreach(double paint in new[]{0d,70d,90d})
            {
                int count=PainterRoster.Get(id).AttackHits,patterns=(int)Math.Pow(3,count);
                for(int pattern=0;pattern<patterns;pattern++)
                {
                    scenarios++;var grades=Enumerable.Range(0,count).Select(i=>(TimingGrade)(pattern/(int)Math.Pow(3,i)%3)).ToArray();var m=Fresh(id,map,paint,skill);
                    var expected=grades.All(g=>g==grades[0]) ? m.PreviewAction(0,skill,grades[0]) : null;
                    var hp=m.Target.Health;double gauge=m.Target.PaintPercent;var combo=new ComboAttackPlayback(m);m.SelectPainter(0);m.BeginTiming(skill);
                    Check(combo.TryBegin(grades[0],skill,out _),"begin a timed combo once");
                    Check(m.Target.Health==hp && m.Target.PaintPercent==gauge && m.ActionsRemaining==2 && m.Painters[0].Charge==(skill ? 50 : 0),"only one action/skill cost precedes real hits");
                    Check(!combo.TryBegin(grades[0],skill,out _) && !combo.ApplyHit(-1,grades[0],out _) && !combo.ApplyHit(count,grades[0],out _),"duplicate begin and invalid hit rejected");
                    int damage=0;double dose=0;
                    for(int part=0;part<count;part++)
                    {
                        int old=m.Target.Health;double ink=m.Target.PaintPercent;
                        Check(combo.ApplyHit(part,grades[part],out var hit),"each requested grade is independently delivered");
                        damage+=hit.Outgoing;dose+=hit.IncomingPercent;
                        Check(hit.Grade==grades[part] && m.Target.Health==old-hit.Outgoing,"current hit grade and HP are independent of first input");
                        if(part<count-1)Check(Math.Abs(m.Target.PaintPercent-ink-hit.IncomingPercent)<.000001 && !combo.Complete,"current paint waits for no future input");
                        Check(!combo.ApplyHit(part,grades[part],out _),"duplicate input cannot redeliver a hit");
                    }
                    Check(combo.Complete && combo.Result.Grade==(TimingGrade)(grades.Sum(g=>(int)g)/count) && m.ActionsRemaining==2,"aggregate grade and one-action budget are deterministic");
                    Check((combo.Result.Contact?.Result ?? combo.Result.Steps[0]).Outgoing==damage,"final direct damage cannot repeat or erase delivered hits");
                    Deliver(combo);Check(!combo.ApplyHit(count-1,TimingGrade.Perfect,out _),"completed combo rejects extra hits");
                    if(expected!=null){uniform++;Check(State(m)==State(expected),"same-grade combo matches legacy full action id="+id+" skill="+skill+" paint="+paint+" map="+map+" grade="+grades[0]+" expected="+State(expected)+" actual="+State(m));}
                }
            }
            var mixed=Fresh(5,MapId.MistForest,0,false);mixed.SelectPainter(0);mixed.BeginTiming();var sequence=new ComboAttackPlayback(mixed);sequence.TryBegin(TimingGrade.Perfect,false,out _);
            var inputs=new[]{TimingGrade.Perfect,TimingGrade.Miss,TimingGrade.Good};var damages=new int[3];for(int i=0;i<3;i++){sequence.ApplyHit(i,inputs[i],out var h);damages[i]=h.Outgoing;}Deliver(sequence);
            Check(damages.SequenceEqual(new[]{4,2,3}) && mixed.Target.Health==491 && Math.Abs(mixed.Target.PaintPercent-23.3333333333333)<.000001,"Perfect/Miss/Good produces4/2/3 damage and individual paint shares");
            Check(mixed.Painters[0].Charge==10 && mixed.Painters.Skip(1).All(p=>p.Charge==17),"one Perfect does not award a full Perfect passive to the whole combo");
            foreach(int health in new[]{1,5,9})
            {
                var m=Fresh(2,MapId.MistForest,90,false);Set(m.Target,"Health",health);var victim=m.Target;m.SelectPainter(0);m.BeginTiming();var q=new ComboAttackPlayback(m);q.TryBegin(TimingGrade.Perfect,false,out _);
                int hits=0;while(!q.Complete){Check(q.ApplyHit(hits,TimingGrade.Perfect,out _),"lethal hit applies");hits++;}
                Check(!victim.Alive && hits==(health+3)/4 && q.Result.Reaction==null && !q.ApplyHit(hits,TimingGrade.Perfect,out _),"death cancels remaining input/hits and unplayed reactions");Deliver(q);
            }
            foreach(var painter in PainterRoster.All)
            {
                double t=painter.AttackContactSeconds;Check(CombatModel.JudgeAt(t,t)==TimingGrade.Perfect && CombatModel.JudgeAt(t-CombatModel.PerfectWindow-.00001,t)==TimingGrade.Good && CombatModel.JudgeAt(t+CombatModel.GoodWindow+.001,t)==TimingGrade.Miss,"motion's own contact time is judged fairly");
            }
            Check(PainterRoster.All.Select(p=>p.AttackContactSeconds).Distinct().Count()==5,"five motion-specific first contact timings");
            return $"PASS: {checks} per-hit assertions across {scenarios} grade sequences; {uniform} same-grade cases equal legacy rules; mixed grades, single cost, exact direct delivery, early death, passive/charge and motion timing.";
        }
    }
}
