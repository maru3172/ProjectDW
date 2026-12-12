using System;
using System.Collections.Generic;

namespace ProjectDW.Combat
{
    // Resolution plans the complete action; playback delivers each recipient's values once.
    public sealed class CombatImpactPlayback
    {
        readonly CombatModel model;
        readonly int[] enemyHealth,allyHealth,allyShield,allyCharge;
        readonly EnemyEffectState[] enemyEffects;
        IReadOnlyList<TurnResult> steps;
        bool[] targets;
        bool[][] splashes,allies;
        StrikeImpact contact;
        bool contactApplied;
        int strikeDamageApplied,strikePartsDelivered,strikePartCount;
        double strikePaintApplied;
        public bool StrikeComplete => steps!=null && (contact!=null ? contactApplied : targets[0]);
        bool[] contactSplashes,contactAllies;

        public CombatImpactPlayback(CombatModel model)
        {
            this.model=model;
            enemyHealth=new int[model.Enemies.Count];
            enemyEffects=new EnemyEffectState[model.Enemies.Count];
            allyHealth=new int[model.Painters.Count]; allyShield=new int[allyHealth.Length]; allyCharge=new int[allyHealth.Length];
            for(int i=0;i<enemyHealth.Length;i++)
            { enemyHealth[i]=model.Enemies[i].Health; enemyEffects[i]=new EnemyEffectState(model.Enemies[i]); }
            for(int i=0;i<allyHealth.Length;i++)
            { allyHealth[i]=model.Painters[i].Health; allyShield[i]=model.Painters[i].Shield; allyCharge[i]=model.Painters[i].Charge; }
        }

        public void Defer(TurnResult result,bool costsAlreadyPaid=false)
        {
            if(steps!=null) throw new InvalidOperationException("Impact plan already deferred.");
            contact=result.Contact;
            contactSplashes=new bool[contact?.Result.Splashes.Count ?? 0];contactAllies=new bool[contact?.Result.Allies.Count ?? 0];
            steps=result.Steps.Count>0 ? result.Steps : new[]{result};
            targets=new bool[steps.Count]; splashes=new bool[steps.Count][]; allies=new bool[steps.Count][];
            for(int i=0;i<steps.Count;i++)
            { splashes[i]=new bool[steps[i].Splashes.Count]; allies[i]=new bool[steps[i].Allies.Count]; }
            for(int i=0;i<enemyHealth.Length;i++)
            { model.Enemies[i].Health=enemyHealth[i]; enemyEffects[i].ApplyTo(model.Enemies[i]); }
            for(int i=0;i<allyHealth.Length;i++)
            {
                var painter=model.Painters[i]; painter.Health=allyHealth[i]; painter.Shield=allyShield[i];
                painter.Charge=!costsAlreadyPaid && result.Source==AttackSource.Skill && result.ActorIndex==i ? Math.Max(0,allyCharge[i]-painter.Definition.SkillCost) : allyCharge[i];
            }
        }

        public bool ApplyStrikePart(int part,int count,out TurnResult fragment)
        {
            fragment=default;
            if(steps==null || StrikeComplete || count<1 || count>3 || part!=strikePartsDelivered || part>=count || strikePartCount!=0 && strikePartCount!=count)return false;
            var strike=contact?.Result ?? steps[0];if(strike.Reaction!=null)return false;
            strikePartCount=count;
            var target=model.Enemies[strike.TargetIndex];if(!target.Alive)return false;
            int cumulative=(int)((long)strike.Outgoing*(part+1)/count);
            int damage=cumulative-strikeDamageApplied;
            double cumulativePaint=strike.IncomingPercent*(part+1)/count;
            double paint=cumulativePaint-strikePaintApplied;
            target.Health=Math.Max(0,target.Health-damage);
            strikeDamageApplied=cumulative;strikePaintApplied=cumulativePaint;strikePartsDelivered++;
            bool complete=part==count-1 || !target.Alive;
            if(complete)
            {
                strike.TargetEffects?.ApplyTo(target);
                if(contact!=null)contactApplied=true;else targets[0]=true;
            }
            else if(paint>0)target.AddPaint(strike.Actor,paint);
            fragment=strike.WithStrikeSlice(damage,paint);return true;
        }
        internal bool AdoptDeliveredStrike()
        {
            if(steps==null || StrikeComplete)return false;
            var strike=contact?.Result ?? steps[0];strike.TargetEffects?.ApplyTo(model.Enemies[strike.TargetIndex]);
            if(contact!=null)contactApplied=true;else targets[0]=true;return true;
        }
        public bool ApplyContact()
        {
            if(steps==null || contact==null || contactApplied)return false;
            contactApplied=true;
            var strike=contact.Result;var target=model.Enemies[strike.TargetIndex];
            target.Health=Math.Max(0,target.Health-(strike.Outgoing-strikeDamageApplied));strike.TargetEffects?.ApplyTo(target);
            return true;
        }
        public bool ApplyContactSplash(int index)
        {
            if(!contactApplied || contact==null || index<0 || index>=contactSplashes.Length || contactSplashes[index])return false;
            contactSplashes[index]=true;var splash=contact.Result.Splashes[index];var target=model.Enemies[splash.TargetIndex];
            target.Health=Math.Max(0,target.Health-splash.Damage);splash.Effects?.ApplyTo(target);return true;
        }
        public bool ApplyContactAlly(int painterIndex)
        {
            if(!contactApplied || contact==null)return false;
            for(int i=0;i<contact.Result.Allies.Count;i++)
            {
                var ally=contact.Result.Allies[i];if(ally.PainterIndex!=painterIndex || contactAllies[i])continue;
                contactAllies[i]=true;var painter=model.Painters[painterIndex];
                painter.Health=Math.Min(PainterState.MaxHealth,painter.Health+ally.Healing);painter.Shield+=ally.Shield;painter.GainCharge(ally.Charge);return true;
            }
            return false;
        }
        public bool ApplyTarget(int step)
        {
            if(steps==null || contact!=null && !contactApplied || step<0 || step>=steps.Count || targets[step]) return false;
            targets[step]=true;
            var hit=steps[step]; var target=model.Enemies[hit.TargetIndex];
            target.Health=Math.Max(0,target.Health-(hit.Outgoing-(step==0 && contact==null ? strikeDamageApplied : 0)));
            hit.TargetEffects?.ApplyTo(target);
            return true;
        }

        public bool ApplySplash(int step,int splash)
        {
            if(steps==null || step<0 || step>=steps.Count || splash<0 || splash>=splashes[step].Length || splashes[step][splash]) return false;
            splashes[step][splash]=true;
            var hit=steps[step].Splashes[splash]; var target=model.Enemies[hit.TargetIndex];
            target.Health=Math.Max(0,target.Health-hit.Damage);
            hit.Effects?.ApplyTo(target);
            return true;
        }

        public bool ApplyAlly(int step,int painterIndex)
        {
            if(steps==null || step<0 || step>=steps.Count) return false;
            for(int i=0;i<steps[step].Allies.Count;i++)
            {
                var impact=steps[step].Allies[i]; if(impact.PainterIndex!=painterIndex || allies[step][i]) continue;
                allies[step][i]=true;
                var painter=model.Painters[painterIndex];
                painter.Health=Math.Min(PainterState.MaxHealth,painter.Health+impact.Healing);
                painter.Shield+=impact.Shield; painter.GainCharge(impact.Charge);
                return true;
            }
            return false;
        }
    }

    // Each input receives its own share; end-of-action effects still use the original rule engine.
    public sealed class ComboAttackPlayback
    {
        readonly CombatModel model;
        readonly TurnResult[] strikes=new TurnResult[3];
        CombatModel baseline;
        int painter=-1,target=-1,next,damage,gradeSum;
        double paint,threshold;
        bool skill,begun;
        public int HitCount { get; private set; }
        public int Delivered => next;
        public bool Complete { get; private set; }
        public TimingGrade FirstGrade { get; private set; }
        public TurnResult LastHit { get; private set; }
        public TurnResult Result { get; private set; }
        public CombatImpactPlayback Delivery { get; private set; }
        string[] chainBefore=Array.Empty<string>();
        public ComboAttackPlayback(CombatModel model){this.model=model;}
        public bool TryBegin(TimingGrade first,bool useSkill,out TurnResult initial)
        {
            initial=default;if(begun || model.Phase!=BattlePhase.Timing || first<TimingGrade.Miss || first>TimingGrade.Perfect || model.SelectedPainterIndex<0)return false;
            painter=model.SelectedPainterIndex;target=model.TargetIndex;skill=useSkill;FirstGrade=first;
            baseline=model.CaptureAttackState(target);HitCount=model.Painters[painter].Definition.AttackHits;
            for(int i=0;i<3;i++){var plan=baseline.PreviewCombo(painter,skill,(TimingGrade)i,target);strikes[i]=plan.Contact?.Result ?? plan.Steps[0];}
            chainBefore=model.ChainSnapshot();
            var rewind=new CombatImpactPlayback(model);
            if(!model.TryResolve(first,out initial,skill ? AttackSource.Skill : AttackSource.Timed))return false;
            rewind.Defer(initial);begun=true;return true;
        }
        public bool ApplyHit(int part,TimingGrade grade,out TurnResult fragment)
        {
            fragment=default;
            if(!begun || Complete || part!=next || part>=HitCount || grade<TimingGrade.Miss || grade>TimingGrade.Perfect || !model.Enemies[target].Alive)return false;
            var strike=strikes[(int)grade];
            int amount=(int)((long)strike.Outgoing*(part+1)/HitCount)-(int)((long)strike.Outgoing*part/HitCount);
            double dose=strike.IncomingPercent*(part+1)/HitCount-strike.IncomingPercent*part/HitCount;
            var victim=model.Enemies[target];victim.Health=Math.Max(0,victim.Health-amount);if(victim.Alive && dose>0)victim.AddPaint(strike.Actor,dose);
            damage+=amount;paint+=dose;threshold+=(skill ? 45 : grade==TimingGrade.Miss ? 10 : 30)/(double)HitCount;gradeSum+=(int)grade;next++;
            fragment=strike.WithStrikeSlice(amount,dose);LastHit=fragment;
            if(next==HitCount || !victim.Alive)
            {
                var aggregate=(TimingGrade)(gradeSum/next);
                Result=baseline.PreviewCombo(painter,skill,aggregate,target,damage,paint,threshold);
                Delivery=new CombatImpactPlayback(model);Delivery.Defer(Result,true);Delivery.AdoptDeliveredStrike();Complete=true;
                model.RestoreChain(chainBefore,Result);
            }
            return true;
        }
        public MixReaction PendingReaction => model.Enemies[target].Alive && model.Enemies[target].PaintPercent>=100 ? model.CurrentPaintReaction(target,model.Painters[painter].Color) : null;
    }
}
