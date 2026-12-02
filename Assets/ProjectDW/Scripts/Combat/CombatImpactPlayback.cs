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

        public void Defer(TurnResult result)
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
                painter.Charge=result.Source==AttackSource.Skill && result.ActorIndex==i ? Math.Max(0,allyCharge[i]-painter.Definition.SkillCost) : allyCharge[i];
            }
        }

        public bool ApplyContact()
        {
            if(steps==null || contact==null || contactApplied)return false;
            contactApplied=true;
            var strike=contact.Result;var target=model.Enemies[strike.TargetIndex];
            target.Health=Math.Max(0,target.Health-strike.Outgoing);strike.TargetEffects?.ApplyTo(target);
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
            target.Health=Math.Max(0,target.Health-hit.Outgoing);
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
}
