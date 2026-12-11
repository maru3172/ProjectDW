using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ProjectDW.Combat;
using UnityEditor;

namespace ProjectDW.Editor
{
    public static class SharedActionTacticsTests
    {
        [MenuItem("ProjectDW/Run Shared Action Tactics Tests")]
        public static string RunAll()
        {
            int checks=0;
            void Set(object owner,string name,object value)=>owner.GetType().GetProperty(name).SetValue(owner,value);
            void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);checks++;}
            CombatModel Fresh(int seed=0,MapId map=MapId.MistForest)
            {
                var model=new CombatModel(seed);model.SetMap(map);model.SetParty(new[]{0,3,6,9});model.StartBattle();
                foreach(var enemy in model.Enemies)Set(enemy,"Health",500);
                return model;
            }
            string State(CombatModel m)=>$"{m.Phase}/{m.SelectedPainterIndex}/{m.TargetIndex}/{m.ActionsRemaining}/"+string.Join(";",m.Enemies.Select(e=>$"{e.Health},{e.Burn},{e.Stopped},{e.IceArmor},{e.CounterReady},"+string.Join(",",e.PaintLayers.Select(p=>$"{p.Color}:{p.Percent}"))))+"/"+string.Join(";",m.Painters.Select(p=>$"{p.Health},{p.Charge},{p.Shield}"));
            void Hit(CombatModel m,int painter,bool skill=false)
            {
                Check(m.SelectPainter(painter) && m.BeginTiming(skill),"chosen painter starts an affordable action");
                Check(m.TryResolve(TimingGrade.Perfect,out _,skill ? AttackSource.Skill : AttackSource.Timed),"action resolves");
                Check(m.CompletePlayerAction(),"presentation completion advances phase");
            }
            foreach(var order in new[]{new[]{0,1,2},new[]{3,1,0},new[]{2,0,3}})
            {
                var m=Fresh();Check(m.ActionsRemaining==3,"three shared actions at start");
                for(int i=0;i<3;i++){Hit(m,order[i]);Check(m.ActionsRemaining==2-i,"exactly one shared action per basic");}
                Check(m.Phase==BattlePhase.Enemy && Enumerable.Range(0,4).All(i=>!m.CanAct(i) && !m.CanUseSkill(i)),"fourth painter cannot add a free fourth action");
                int remaining=m.ActionsRemaining;
                Check(!m.BeginTiming() && !m.Wait() && !m.TryResolve(TimingGrade.Perfect,out _) && m.ActionsRemaining==remaining,"invalid actions cannot alter the budget");
            }
            var paid=Fresh();Set(paid.Painters[0],"Charge",100);Hit(paid,0);Hit(paid,0,true);Hit(paid,0,true);
            Check(paid.ActionsRemaining==0 && paid.Phase==BattlePhase.Enemy,"basic and two paid skills share one budget");
            Check(paid.Painters[0].Charge==0 && paid.HasActed(0) && !paid.HasActed(1),"paid skill does not restore a basic or force other painters to act");
            int counters=0;
            while(paid.Phase==BattlePhase.Enemy)
            {
                int actions=paid.ActionsRemaining;Check(paid.ApplyEnemyAction(TimingGrade.Perfect),"defend an enemy action");
                if(paid.ApplyCounter(out _)){counters++;Check(paid.ActionsRemaining==actions,"parry counter is free");}
                Check(paid.CompleteResolution(),"finish enemy action");
            }
            Check(counters>0 && paid.ActionsRemaining==3 && paid.Phase==BattlePhase.Choose,"new turn refreshes exactly three after free counters");
            var cancel=Fresh();cancel.SelectPainter(2);Check(cancel.CancelLastColor() && cancel.ActionsRemaining==3,"selection cancellation is free");
            Check(cancel.PreviewAction(0,true)==null && cancel.ActionsRemaining==3,"unaffordable preview is free and unavailable");
            Set(cancel.Painters[1],"Charge",100);Check(cancel.EndPlayerTurn() && cancel.Painters[1].Charge==100,"voluntary end preserves charge");
            foreach(var map in new[]{MapId.MistForest,MapId.Snowfield,MapId.Village})foreach(int id in Enumerable.Range(0,18))foreach(bool skill in new[]{false,true})
            {
                var m=new CombatModel(491+id);m.SetMap(map);m.SetParty(new[]{id}.Concat(Enumerable.Range(0,18).Where(n=>n!=id).Take(3)).ToArray());m.StartBattle();
                Set(m.Painters[0],"Charge",100);Set(m.Painters[0],"Health",9);
                foreach(var e in m.Enemies){Set(e,"Health",500);e.GetType().GetMethod("SetPaintLayers",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(e,new object[]{new[]{new PaintLayer(Pigment.Blue,40),new PaintLayer(Pigment.Red,30)}});}
                string before=State(m);var preview=m.PreviewAction(0,skill);
                Check(preview!=null && State(m)==before,"forecast cannot mutate live selection, budget, HP, paint or support");
                m.SelectPainter(0);m.BeginTiming(skill);Check(m.TryResolve(TimingGrade.Perfect,out _,skill ? AttackSource.Skill : AttackSource.Timed),"actual forecast action resolves");
                Check(m.Enemies.Select(e=>e.Health).SequenceEqual(preview.Enemies.Select(e=>e.Health)),"forecast predicts every enemy HP including splash");
                Check(m.Enemies.Select(e=>e.PaintPercent).SequenceEqual(preview.Enemies.Select(e=>e.PaintPercent)),"forecast predicts all remaining gauges");
                Check(m.Painters.Select(p=>(p.Health,p.Shield,p.Charge)).SequenceEqual(preview.Painters.Select(p=>(p.Health,p.Shield,p.Charge))),"forecast support and skill cost match actual delivery plan");
            }
            var patterns=new HashSet<string>();
            foreach(int seed in Enumerable.Range(1,24))
            {
                var m=Fresh(seed);var signature=new List<string>();
                for(int turn=0;turn<6;turn++)
                {
                    string plan=string.Join("/",Enumerable.Range(0,m.Enemies.Count).Select(i=>m.IntentFor(i).Name));signature.Add(plan);
                    Check(Enumerable.Range(0,5).All(_=>plan==string.Join("/",Enumerable.Range(0,m.Enemies.Count).Select(i=>m.IntentFor(i).Name))),"intent reads never reroll the revealed plan");
                    m.EndPlayerTurn();while(m.Phase==BattlePhase.Enemy){Check(m.ApplyEnemyAction(TimingGrade.Perfect),"seeded enemy action applies");m.ApplyCounter(out _);Check(m.CompleteResolution(),"seeded turn completes");}
                }
                var twin=Fresh(seed);Check(twin.IntentFor(1).Name==signature[0].Split('/')[1],"same seed reproduces opening intent");patterns.Add(string.Join(";",signature));
            }
            Check(patterns.Count>3,"different seeds produce genuinely different revealed schedules");
            var lethal=Fresh();Set(lethal.Target,"Health",1);Check(lethal.ChoicePreview(0).Contains("처치") && !lethal.ChoicePreview(0).Contains("연쇄"),"direct lethal preview does not promise cancelled reactions");
            return $"PASS: {checks} shared-action tactics assertions; three-action budget, skill fifty cost, free counters, invalid/cancel/early-end, 108 forecast states across 18 painters and 3 maps, stable seeded telegraphs ({patterns.Count} schedules).";
        }

        [MenuItem("ProjectDW/Run Brush Counterplay Tests")]
        public static string RunBrushCounterplay()
        {
            int checks=0;
            void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);checks++;}
            void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
            void Paint(EnemyState e,params PaintLayer[] layers)=>e.GetType().GetMethod("SetPaintLayers",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(e,new object[]{layers});
            CombatModel Fresh(int turn=0,int round=1)
            {
                var m=new CombatModel();m.SetParty(new[]{0,3,6,9});m.StartBattle();
                while(m.Round<round){Set(m,"Phase",BattlePhase.RoundCleared);m.AdvanceRound();}
                Set(m,"Turn",turn);foreach(var e in m.Enemies)Set(e,"Health",500);return m;
            }
            TurnResult Hit(CombatModel m,int actor,int target,BrushStyle style,TimingGrade grade=TimingGrade.Perfect,bool skill=false)
            {
                Check(m.SelectBrush(style)&&m.SelectTarget(target)&&m.SelectPainter(actor)&&m.BeginTiming(skill),"choose a legal brush, target and actor");
                Check(m.TryResolve(grade,out var result,skill ? AttackSource.Skill : AttackSource.Timed),"resolve selected brush");
                Check(m.CompletePlayerAction(),"complete selected brush");return result;
            }
            void End(CombatModel m,TimingGrade grade=TimingGrade.Perfect)
            {
                if(m.Phase==BattlePhase.Choose)Check(m.EndPlayerTurn(),"end chosen partial turn");
                while(m.Phase==BattlePhase.Enemy){Check(m.ApplyEnemyAction(grade),"enemy applies with identical defense input");m.ApplyCounter(out _);Check(m.CompleteResolution(),"enemy completes");}
                Check(m.Phase==BattlePhase.Choose && m.ActionsRemaining==3,"next turn really begins with refreshed budget");
            }
            var strike=Fresh();var coat=Fresh();var control=Fresh();
            var a=Hit(strike,0,0,BrushStyle.Strike);var b=Hit(coat,0,0,BrushStyle.Coat);var d=Hit(control,0,0,BrushStyle.Suppress);
            Check(a.Outgoing==12 && b.Outgoing==6 && d.Outgoing==6,"direct damage trades 12 for 6");
            Check(strike.Enemies[0].PaintPercent==30 && coat.Enemies[0].PaintPercent==45 && control.Enemies[0].PaintPercent==15,"paint trades 30,45,15 percent");
            Check(control.Enemies[0].Stopped && d.Stopped && d.DamageReduced==4,"perfect suppression stops low-damage ranged attack");
            End(strike,TimingGrade.Miss);End(control,TimingGrade.Miss);
            Check(control.PlayerHealth>strike.PlayerHealth,"stopping the attack carries actual HP advantage into next turn");
            var good=Fresh(0,2);Hit(good,0,1,BrushStyle.Suppress,TimingGrade.Good);Check(!good.Enemies[1].Stopped && good.ProtectorIndex(0)==1,"good suppression does not automatically break a guardian");
            var miss=Fresh();Hit(miss,0,0,BrushStyle.Suppress,TimingGrade.Miss);Check(!miss.Enemies[0].Stopped && miss.Enemies[0].DamageReduction==0 && miss.Enemies[0].PaintPercent==5,"miss has weak paint and no control");
            var covered=Fresh(0,2);Check(covered.ProtectorIndex(0)==1 && covered.ProtectorIndex(2)==1 && covered.ProtectorIndex(1)==-1,"only adjacent allies are covered; guardian never covers itself");
            int coveredDamage=Hit(covered,1,0,BrushStyle.Strike).Outgoing;
            var open=Fresh(0,2);var broken=Hit(open,0,1,BrushStyle.Suppress);Check(broken.BrokeGuard && open.Enemies[1].Stopped && open.ProtectorIndex(0)==-1 && open.Enemies[1].ExposureBonus>=6,"perfect breaks the visible guardian and opens adjacent targets");
            int openDamage=Hit(open,1,0,BrushStyle.Strike).Outgoing;
            Check(openDamage>coveredDamage,"suppressing guardian before hitting its neighbor changes real damage");
            var reversed=Fresh(0,2);Hit(reversed,1,0,BrushStyle.Strike);Hit(reversed,0,1,BrushStyle.Suppress);End(open);End(reversed);
            Check(open.Enemies[0].Health<reversed.Enemies[0].Health,"same two actors and modes in different order leave different next-turn enemy HP");
            var washed=new List<double>();
            foreach(BrushStyle style in Enum.GetValues(typeof(BrushStyle)))
            {
                var m=Fresh(2);Check(m.IntentFor(0).CleansesPaint,"wash is revealed before acting");Hit(m,0,0,style);End(m);
                washed.Add(m.Enemies[0].PaintPercent);Check(!m.Enemies[0].Stopped,"control is turn-local, not permanent stun");
            }
            Check(washed.SequenceEqual(new double[]{5,20,15}),"same perfect block still washes strike/coat paint; suppression preserves its paint for next turn");
            var fifo=Fresh(2);Paint(fifo.Enemies[0],new PaintLayer(Pigment.Blue,20),new PaintLayer(Pigment.Red,20));End(fifo);
            Check(fifo.Enemies[0].PaintLayers.Count==1 && fifo.Enemies[0].PaintLayers[0].Color==Pigment.Red && fifo.Enemies[0].PaintPercent==15,"washing removes oldest paint without reordering survivors");
            foreach(var style in new[]{BrushStyle.Strike,BrushStyle.Coat,BrushStyle.Suppress})foreach(var grade in new[]{TimingGrade.Miss,TimingGrade.Good,TimingGrade.Perfect})foreach(bool skill in new[]{false,true})foreach(int target in new[]{0,1,2})
            {
                var m=Fresh(0,2);Set(m.Painters[0],"Charge",100);Paint(m.Enemies[target],new PaintLayer(Pigment.Blue,55),new PaintLayer(Pigment.Red,15));
                int hp=m.Enemies[target].Health;double paint=m.Enemies[target].PaintPercent;
                var preview=m.PreviewAction(0,skill,grade,target,style);
                Check(preview!=null && m.Enemies[target].Health==hp && m.Enemies[target].PaintPercent==paint && m.Brush==BrushStyle.Strike && m.ActionsRemaining==3,"all style forecasts leave original unchanged");
                Hit(m,0,target,style,grade,skill);
                Check(m.Enemies.Select(e=>(e.Health,e.PaintPercent,e.Stopped,e.DamageReduction,e.ExposureBonus)).SequenceEqual(preview.Enemies.Select(e=>(e.Health,e.PaintPercent,e.Stopped,e.DamageReduction,e.ExposureBonus))),"forecast exactly matches actual brush damage, colour and control across all enemies");
                Check(m.Painters.Select(p=>(p.Health,p.Shield,p.Charge)).SequenceEqual(preview.Painters.Select(p=>(p.Health,p.Shield,p.Charge))) && m.ActionsRemaining==preview.ActionsRemaining,"support, charge and shared action costs also match");
            }
            var threshold=Fresh();Paint(threshold.Enemies[0],new PaintLayer(Pigment.Red,60));var chain=Hit(threshold,0,0,BrushStyle.Coat);
            Check(chain.Contact!=null && chain.Contact.Result.Outgoing>0 && chain.Contact.Result.IncomingPercent==45 && chain.Steps.Any(s=>s.Reaction!=null),"coating threshold keeps contact damage plus paint before its colour effects");
            return $"PASS: {checks} brush counterplay assertions; 54 style/grade/skill/target forecasts, guardian order changes next-turn HP, wash branches leave 5/20/15 percent, actual defense/paint/charge consequences.";
        }
    }
}
