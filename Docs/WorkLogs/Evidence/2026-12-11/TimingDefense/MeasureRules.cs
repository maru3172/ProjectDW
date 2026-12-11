using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using ProjectDW.Combat;
var rows=new List<string>{"kind,grade,healthLost,shieldLost,chargeGained,counterDamage,counterPaint,actionsRemaining"};
var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
CombatModel Ready(bool ranged)
{
 var m=new CombatModel();m.StartBattle();int safety=0;
 while(!(m.Phase==BattlePhase.Enemy && m.CanDefend && m.Intent.Ranged==ranged))
 {
  if(++safety>60)throw new Exception("no suitable enemy action");
  if(m.Phase==BattlePhase.Choose)m.EndPlayerTurn();
  else if(m.Phase==BattlePhase.Enemy){m.ApplyEnemyAction(TimingGrade.Good);m.ApplyCounter(out _);m.CompleteResolution();}
  else throw new Exception("unexpected phase "+m.Phase);
 }
 foreach(var e in m.Enemies){Set(e,"Health",500);Set(e,"IceArmor",0);}
 foreach(var p in m.Painters){Set(p,"Health",24);Set(p,"Charge",0);Set(p,"Shield",3);}return m;
}
foreach(bool ranged in new[]{true,false})foreach(var grade in new[]{TimingGrade.Miss,TimingGrade.Good,TimingGrade.Perfect})
{
 var m=Ready(ranged);var d=m.Defender;int hp=d.Health,shield=d.Shield,charge=d.Charge;m.ApplyEnemyAction(grade);bool counter=m.ApplyCounter(out var r);
 rows.Add($"{(ranged ? "block" : "parry")},{grade},{hp-d.Health},{shield-d.Shield},{d.Charge-charge},{(counter ? r.Outgoing : 0)},{(counter ? r.IncomingPercent : 0)},{m.ActionsRemaining}");
}
int perfect=0,good=0,miss=0;
for(int ms=-300;ms<=300;ms++){var g=CombatModel.JudgeAt(1+ms/1000.0,1);if(g==TimingGrade.Perfect)perfect++;else if(g==TimingGrade.Good)good++;else miss++;}
return $"PerfectWindow={CombatModel.PerfectWindow:R};GoodWindow={CombatModel.GoodWindow:R}; grid[-300,300]ms step1:Perfect={perfect},Good={good},Miss={miss}\n"+string.Join("\n",rows);
