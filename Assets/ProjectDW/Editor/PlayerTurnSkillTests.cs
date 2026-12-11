using System;
using System.Linq;
using System.Reflection;
using ProjectDW.Combat;
using UnityEditor;

namespace ProjectDW.Editor
{
    public static class PlayerTurnSkillTests
    {
        [MenuItem("ProjectDW/Run Independent Skill Tests")]
        public static string RunAll()
        {
            int checks=0;
            void Check(bool condition,string reason) { if(!condition) throw new InvalidOperationException(reason); checks++; }
            void Set(object owner,string name,object value)=>owner.GetType().GetProperty(name).SetValue(owner,value);
            CombatModel Fresh(int id=0)
            {
                var model=new CombatModel();
                Check(model.SetParty(new[]{id}.Concat(Enumerable.Range(0,18).Where(other=>other!=id).Take(3)).ToArray()) && model.StartBattle(),"prepare a living party");
                return model;
            }
            void ClearPaint(CombatModel model)
            {
                foreach(var enemy in model.Enemies)
                {
                    Set(enemy,"Health",190);
                    enemy.GetType().GetMethod("SetPaintLayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(enemy,new object[]{Array.Empty<PaintLayer>()});
                }
            }
            TurnResult Cast(CombatModel model,int slot)
            {
                int actions=model.ActionsRemaining,charge=model.Painters[slot].Charge;
                bool acted=model.HasActed(slot);
                Check(model.CanUseSkill(slot) && model.SelectPainter(slot) && model.BeginTiming(true),"ready skill starts independently of the ordinary action");
                Check(model.TryResolve(TimingGrade.Good,out var hit,AttackSource.Skill),"skill resolves");
                int returned=hit.Allies.Where(a=>a.PainterIndex==slot).Sum(a=>a.Charge);
                Check(model.Painters[slot].Charge==charge-model.Painters[slot].Definition.SkillCost+returned,"only the fixed cost is spent; existing charge effects remain separate");
                Check(model.ActionsRemaining==actions-1 && model.HasActed(slot)==acted,"skill consumes one shared action and preserves the ordinary acted flag");
                Check(model.CompletePlayerAction(),"complete skill after its effects");
                return hit;
            }
            void Ordinary(CombatModel model,int slot)
            {
                int actions=model.ActionsRemaining;
                Check(model.SelectPainter(slot) && model.BeginTiming() && model.TryResolve(TimingGrade.Good,out _),"ordinary action still resolves");
                Check(model.ActionsRemaining==actions-1 && model.HasActed(slot),"ordinary action consumes exactly one slot");
                Check(model.CompletePlayerAction(),"complete ordinary action");
            }
            foreach(int id in Enumerable.Range(0,18))
            {
                var before=Fresh(id); Set(before.Painters[0],"Charge",100); ClearPaint(before);
                Check(before.Painters[0].Definition.SkillCost==50,"confirmed skill cost is fifty");
                Cast(before,0);
                Check(before.CanAct(0) && before.ActionsRemaining==2,"skill before attack leaves two shared actions");
                ClearPaint(before); Ordinary(before,0);

                var after=Fresh(id); Ordinary(after,0); ClearPaint(after); Set(after.Painters[0],"Charge",100);
                Check(after.SelectPainter(0) && !after.BeginTiming() && !after.Wait(),"a spent painter may be selected for skill but cannot attack or wait again");
                Cast(after,0);
                Check(after.HasActed(0) && !after.CanAct(0) && after.ActionsRemaining==1,"skill after attack uses another shared action without restoring a basic attack");
                ClearPaint(after); Cast(after,0);
                Check(after.ActionsRemaining==0 && after.Phase==BattlePhase.Enemy,"a third shared action closes the player turn even when another painter has not acted");
                Set(after.Painters[0],"Charge",49);
                Check(!after.CanUseSkill(0) && !after.SelectPainter(0) && !after.BeginTiming(true),"spent painter cannot cast below the cost");
                Set(after.Painters[0],"Charge",50); Set(after.Painters[0],"Health",0);
                Check(!after.Painters[0].SkillReady && !after.CanUseSkill(0) && !after.SelectPainter(0),"dead painter cannot use a paid skill");
            }

            var budget=Fresh(); Set(budget.Painters[0],"Charge",100); Cast(budget,0);
            Check(budget.Painters[0].Charge==50,"plain skill keeps fifty from a full gauge");
            ClearPaint(budget); Cast(budget,0);
            Check(budget.Painters[0].Charge==0 && !budget.CanUseSkill(0) && budget.ActionsRemaining==1,"two plain skills spend one hundred and two shared actions");

            CombatModel LastActions()
            {
                var model=Fresh(); Set(model.Painters[0],"Charge",50);
                for(int i=1;i<3;i++) Check(model.SelectPainter(i) && model.Wait() && model.CompletePlayerAction(),"spend two shared actions while leaving the skill owner unspent");
                Check(model.Phase==BattlePhase.Choose && model.ActionsRemaining==1 && model.CanUseSkill(0),"reserve the last shared action for a ready skill");
                return model;
            }
            var last=LastActions(); Cast(last,0);
            Check(last.Phase==BattlePhase.Enemy && last.Painters[0].Charge==0,"automatically begin enemies when no ordinary action or affordable skill remains");
            var end=LastActions();
            Check(end.EndPlayerTurn() && end.Phase==BattlePhase.Enemy && end.Painters[0].Charge==50,"explicit end turn preserves unused gauge");
            Check(!end.CanUseSkill(0) && !end.SelectPainter(0) && !end.BeginTiming(true),"enemy turn rejects player skills");
            Check(Fresh().EndPlayerTurn(),"the player can voluntarily end early without spending stored skill charge");
            var victory=LastActions();
            foreach(var enemy in victory.Enemies) Set(enemy,"Health",1);
            Set(victory.Enemies[1],"Health",0); Cast(victory,0);
            Check(victory.Phase==BattlePhase.RoundCleared,"lethal skill completes the round before considering more skills");
            return $"PASS: {checks} independent skill assertions; 18 painters before/after normal actions, fifty cost with charge effects, repeated use, insufficient/dead/enemy rejection, last-action opportunity, end turn and lethal completion.";
        }
    }
}
