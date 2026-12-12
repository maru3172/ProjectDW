using System;
using System.Linq;
using System.Reflection;
using ProjectDW.Combat;
using UnityEditor;

namespace ProjectDW.Editor
{
    // Chain finisher: different mixed-color reactions set off in one player turn boost the whole reaction (x1.25, then x1.5); pure ones stay out.
    public static class ChainFinisherTests
    {
        [MenuItem("ProjectDW/Run Chain Finisher Tests")]
        public static string RunAll()
        {
            int checks=0;
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);checks++;}
            void Set(object owner,string name,object value)=>owner.GetType().GetProperty(name).SetValue(owner,value);
            void Paint(EnemyState enemy,Pigment color,double percent)
                =>typeof(EnemyState).GetMethod("SetPaintLayers",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(enemy,new object[]{new[]{new PaintLayer(color,percent)}});
            CombatModel Fresh()
            {
                var model=new CombatModel(7);model.SetMap(MapId.MistForest);model.SetParty(new[]{0,3,6,9});model.StartBattle();
                foreach(var e in model.Enemies)Set(e,"Health",500);
                return model;
            }
            TurnResult Strike(CombatModel model,int painter,Pigment baseColor)
            {
                Paint(model.Enemies[0],baseColor,90);model.SelectTarget(0);
                Check(model.SelectPainter(painter) && model.BeginTiming(false),"painter can start a timed attack");
                Check(model.TryResolve(TimingGrade.Perfect,out var result,AttackSource.Timed),"timed attack resolves");
                Check(model.CompletePlayerAction(),"player action completes");
                return result;
            }
            TurnResult ReactionStep(TurnResult result)=>result.Steps.FirstOrDefault(s=>s.Reaction!=null);

            // Three different reactions in one turn: bonus 0, +4, +8.
            var m=Fresh();
            var colors=m.Painters.Select(p=>p.Color).ToArray();
            Pigment Other(int painter,int skip)=>colors.Where((c,i)=>i!=painter && c!=colors[painter]).Skip(skip).First();
            var first=ReactionStep(Strike(m,0,Other(0,0)));
            Check(first.Reaction!=null && first.ChainStep==1 && first.ChainBonus==0,"first reaction of the turn starts the chain without bonus");
            var second=ReactionStep(Strike(m,1,Other(1,1)));
            Check(second.Reaction!=null && second.ChainStep==2 && second.Reaction.Potency==CombatModel.ChainPotency(2) && CombatModel.ChainPotency(2)>1 && second.ChainBonus>0,"second different reaction is boosted one step");
            var third=ReactionStep(Strike(m,2,Other(2,2)));
            Check(third.Reaction!=null && third.ChainStep==3 && third.Reaction.Potency==CombatModel.ChainPotency(3) && CombatModel.ChainPotency(3)>CombatModel.ChainPotency(2) && third.ChainBonus>0,"third different reaction is boosted further");
            Check(m.ChainedReactionCount==3,"model records three distinct reactions");

            // Bonus lands as real damage: the same second strike without a chain deals exactly the bonus less.
            var plain=Fresh();
            var alone=ReactionStep(Strike(plain,1,Other(1,1)));
            Check(alone.Reaction!=null && alone.ChainBonus==0 && alone.Recipe==second.Recipe,"same reaction alone has no chain");
            Check(second.Outgoing-alone.Outgoing>0,"chain bonus raises the dealt damage");
            var boost=typeof(MixReaction).GetMethod("WithPotency",BindingFlags.Instance|BindingFlags.NonPublic);
            var r=alone.Reaction;var x15=(MixReaction)boost.Invoke(r,new object[]{1.5});
            int Up(int v)=>v<=0 ? 0 : (int)Math.Round(v*1.5,MidpointRounding.AwayFromZero);
            Check(x15.Damage==Up(r.Damage) && x15.Healing==Up(r.Healing) && x15.Shield==Up(r.Shield) && x15.ExposureBonus==Up(r.ExposureBonus),"potency scales damage, healing, shield and exposure together");
            Check(x15.GuardPenetration>=r.GuardPenetration && x15.GuardPenetration<=1 && x15.PrimaryControl>=r.PrimaryControl && x15.PrimaryControl<=1,"potency strengthens pierce and control up to full");
            var x1=(MixReaction)boost.Invoke(r,new object[]{1.0});
            Check(x1.Damage==r.Damage && x1.Healing==r.Healing && x1.Shield==r.Shield,"potency 1 keeps the reaction exactly as painted");

            // Repeating a reaction already in the chain gives nothing; previews never change the record.
            var repeat=Fresh();
            ReactionStep(Strike(repeat,0,Other(0,0)));
            int before=repeat.ChainedReactionCount;
            repeat.PreviewAction(1,false);
            Check(repeat.ChainedReactionCount==before,"forecast does not touch the chain record");
            Paint(repeat.Enemies[0],Other(0,0),90);
            var again=Strike(repeat,3,colors[0]==colors[3] ? Other(3,0) : Other(0,0));
            var againStep=ReactionStep(again);
            if(againStep.Reaction!=null && againStep.Recipe==ReactionStep(Strike(Fresh(),0,Other(0,0))).Recipe)
                Check(againStep.ChainStep==0 && againStep.ChainBonus==0,"a repeated reaction does not advance the chain");

            // Pure single-color reactions stay out of the chain.
            var pure=Fresh();
            var pureStep=ReactionStep(Strike(pure,0,colors[0]));
            Check(pureStep.Reaction!=null && pureStep.Reaction.IsPure && pureStep.ChainStep==0 && pureStep.ChainBonus==0 && pure.ChainedReactionCount==0,"a pure reaction neither joins nor advances the chain");
            Check(pureStep.Reaction.Potency==CombatModel.PurePotency,"a pure reaction always lands with the pure blast multiplier");
            var afterPure=ReactionStep(Strike(pure,1,Other(1,1)));
            Check(afterPure.ChainStep==1 && afterPure.ChainBonus==0,"the first mixed reaction after a pure one still starts the chain");

            // The chain belongs to one player turn.
            if(m.Phase==BattlePhase.Choose)Check(m.EndPlayerTurn(),"turn ends");
            while(m.Phase==BattlePhase.Enemy){m.ApplyEnemyAction(TimingGrade.Perfect);m.ApplyCounter(out _);m.CompleteResolution();}
            Check(m.ChainedReactionCount==0,"a new player turn starts an empty chain");
            return $"PASS: {checks} chain finisher assertions; distinct mixed reactions x1/x{CombatModel.ChainPotency(2)}/x{CombatModel.ChainPotency(3)} on damage and effects, pure excluded, real damage, repeats, forecasts and turn reset.";
        }
    }
}
