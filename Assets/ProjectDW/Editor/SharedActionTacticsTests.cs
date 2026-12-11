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


        public static string RunCharacterLinks()
        {
            int checks=0;void Check(bool ok,string why){if(!ok)throw new InvalidOperationException(why);checks++;}
            void Set(object o,string name,object v)=>o.GetType().GetProperty(name).SetValue(o,v);
            CombatModel Fresh(int[] ids,int turn=0){var m=new CombatModel();m.SetParty(ids);m.StartBattle();Set(m,"Turn",turn);foreach(var e in m.Enemies)Set(e,"Health",500);foreach(var p in m.Painters)Set(p,"Charge",100);return m;}
            TurnResult Hit(CombatModel m,int actor,bool skill){Check(m.SelectPainter(actor)&&m.BeginTiming(skill),"start linked action");Check(m.TryResolve(TimingGrade.Perfect,out var r,skill ? AttackSource.Skill : AttackSource.Timed)&&m.CompletePlayerAction(),"resolve linked action");return r;}
            var marked=Fresh(new[]{16,0,6,13});Hit(marked,0,true);int markedDamage=Hit(marked,1,false).Outgoing;
            var plain=Fresh(new[]{16,0,6,13});int plainDamage=Hit(plain,1,false).Outgoing;Hit(plain,0,true);
            Check(markedDamage==plainDamage+14 && marked.Target.Health<plain.Target.Health,"Jaun's prior weakness adds14 to the next actor; reverse order differs");
            Check(marked.ActionsRemaining==1 && plain.ActionsRemaining==1,"two linked actions leave one shared slot, never free extra actions");
            var embers=Fresh(new[]{12,13,6,0});Hit(embers,0,true);int fed=Hit(embers,1,true).Outgoing;
            var dry=Fresh(new[]{12,13,6,0});int empty=Hit(dry,1,true).Outgoing;Hit(dry,0,true);
            Check(fed==empty+6 && embers.Target.Health<dry.Target.Health,"Hobak's lingering burn feeds Tarae's skill for6 extra damage");
            Check(embers.Painters[1].Charge>dry.Painters[1].Charge,"burn also changes Tarae's real resource result");
            foreach(bool stop in new[]{false,true})
            {
                var m=Fresh(new[]{6,0,3,9},2);Hit(m,0,stop);double before=m.Enemies[0].PaintPercent;
                Check(m.IntentFor(0).CleansesPaint && m.EndPlayerTurn(),"wash is revealed and enemy turn begins");
                while(m.Phase==BattlePhase.Enemy){m.ApplyEnemyAction(TimingGrade.Perfect);m.ApplyCounter(out _);m.CompleteResolution();}
                Check(m.Enemies[0].PaintPercent==(stop ? before : before-25),"Miru skill preserves paint to next turn; basic plus perfect block does not");
            }
            return $"PASS: {checks} character-link assertions; Jaun-to-next-hit, Hobak-to-Tarae, Miru-to-next-turn paint, reverse order and shared action costs.";
        }
    }
}
