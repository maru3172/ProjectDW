// 첫 타를 접촉 80ms 전에 눌렀을 때, 누름부터 적 HP가 바뀔 때까지의 시간(ms)과 등급을 잰다(실제 전투, 기본 편성 첫 화가).
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
async Task Until(Func<bool> c,string what,double timeout=20){double end=Time.realtimeSinceStartupAsDouble+timeout;while(!c()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(what);await Task.Delay(1);}}
var cur=UnityEngine.Object.FindAnyObjectByType<CombatController>(); if(cur)cur.ReturnToFormation();
await Until(()=>UnityEngine.Object.FindAnyObjectByType<FormationScreen>(),"formation");
var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); f.ChooseMap(MapId.MistForest); f.EnterBattle();
CombatController c=null; await Until(()=>(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose,"battle");
var m=c.Model; int before=m.Enemies.Sum(e=>e.Health);
c.ChoosePainter(0); c.Proceed();
await Until(()=>c.AttackElapsed>=c.AttackTargetSeconds-.08,"timing");
double pressedAt=Time.realtimeSinceStartupAsDouble; double early=(c.AttackTargetSeconds-c.AttackElapsed)*1000; c.Proceed();
await Until(()=>m.Enemies.Sum(e=>e.Health)!=before,"contact",5);
double delay=(Time.realtimeSinceStartupAsDouble-pressedAt)*1000;
return $"pressedEarlyMs={early:0} pressToHitMs={delay:0} judgment={c.LastJudgment}";
