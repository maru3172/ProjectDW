// 공격 입력 순간 즉시 손맛이 켜지는지와, 판정·접촉 시각이 그대로인지 확인한다.
using System;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;
var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); if(f){f.ChooseMap(MapId.MistForest);f.EnterBattle();}
CombatController c=null; double end=Time.realtimeSinceStartupAsDouble+20;
while(!((c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose)){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException("battle");await Task.Delay(10);}
var stage=c.Stage; var flags=BindingFlags.Instance|BindingFlags.NonPublic;
var punchPainter=typeof(BattleStage).GetField("pressPunchPainter",flags); var punchAge=typeof(BattleStage).GetField("pressPunchAge",flags);
c.ChoosePainter(0); c.Proceed();
double target=c.AttackTargetSeconds;
while(c.AttackElapsed<target-.08) await Task.Delay(1);
double pressedAt=c.AttackElapsed; c.Proceed();
int painterAfterPress=(int)punchPainter.GetValue(stage); float ageAfterPress=(float)punchAge.GetValue(stage);
bool resolvedBeforeTarget=c.Model.Phase!=BattlePhase.Timing && c.AttackElapsed<target-.01;
await Task.Delay(400);
int painterLater=(int)punchPainter.GetValue(stage);
var brushScale=stage.transform.GetComponentsInChildren<Transform>(true);
return $"pressedEarlyBy={(target-pressedAt)*1000:0}ms punchPainter={painterAfterPress} punchAge={ageAfterPress:0.000} resolvedBeforeContact={resolvedBeforeTarget} punchClearedAfter400ms={painterLater==-1} lastJudgment={c.LastJudgment}";
