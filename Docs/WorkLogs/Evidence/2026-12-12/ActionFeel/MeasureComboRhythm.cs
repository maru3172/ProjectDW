// 연격 화가로 공격해 타마다 접촉(적 HP 변화) 시각을 기록한다. mode: perfect = 목표 시각에 입력, good = 목표+0.13초에 입력.
// 결과: 접촉 간격(ms) 목록. 같은 판에서 마지막에 고리 캡처용으로 연격 대기 중 일시정지할 수 있다(pauseForCapture).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
const string Dir="Docs/WorkLogs/Evidence/2026-12-12/ActionFeel/";
string mode=File.Exists(Dir+"Rhythm-Mode.txt") ? File.ReadAllText(Dir+"Rhythm-Mode.txt").Trim() : "perfect";
async Task Until(Func<bool> c,string what,double timeout=20){double end=Time.realtimeSinceStartupAsDouble+timeout;while(!c()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(what);await Task.Delay(1);}}
var cur=UnityEngine.Object.FindAnyObjectByType<CombatController>(); if(cur)cur.ReturnToFormation();
await Until(()=>UnityEngine.Object.FindAnyObjectByType<FormationScreen>(),"formation");
var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); f.ChooseMap(MapId.MistForest); f.EnterBattle();
CombatController c=null; await Until(()=>(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose,"battle");
var m=c.Model;
int actor=Enumerable.Range(0,4).OrderByDescending(i=>m.Painters[i].Definition.AttackHits).First();
var def=m.Painters[actor].Definition;
c.ChoosePainter(actor); c.Proceed();
var contacts=new List<double>(); var grades=new List<string>();
int lastHp=m.Enemies.Sum(e=>e.Health);
double Offset()=>mode=="good" ? .13 : 0;
await Until(()=>c.AttackElapsed>=c.AttackTargetSeconds+Offset(),"first input"); c.Proceed();
double end=Time.realtimeSinceStartupAsDouble+8; int pressedPart=0;
while(Time.realtimeSinceStartupAsDouble<end && contacts.Count<def.AttackHits)
{
    int hp=m.Enemies.Sum(e=>e.Health);
    if(hp!=lastHp){contacts.Add(Time.realtimeSinceStartupAsDouble);grades.Add(c.LastJudgment);lastHp=hp;}
    if(mode=="ring" && c.AwaitingAttackInput && c.AttackPart>0 && c.AttackElapsed>=c.AttackTargetSeconds-.22){UnityEditor.EditorApplication.isPaused=true;return $"paused for capture part={c.AttackPart} elapsed={c.AttackElapsed:0.000} target={c.AttackTargetSeconds:0.000}";}
    if(c.AwaitingAttackInput && c.AttackPart>pressedPart && c.AttackElapsed>=c.AttackTargetSeconds+Offset()){pressedPart=c.AttackPart;c.Proceed();}
    await Task.Delay(1);
    if(m.Phase==BattlePhase.Choose || m.Phase==BattlePhase.Enemy) break;
}
var gaps=new List<string>(); for(int i=1;i<contacts.Count;i++)gaps.Add(((contacts[i]-contacts[i-1])*1000).ToString("0"));
var line=$"mode={mode} painter={m.Painters[actor].Name} motion={def.AttackMotion} hits={def.AttackHits} interval={def.FollowupContactSeconds(1)*1000:0}ms contacts={contacts.Count} gapsMs={string.Join("/",gaps)} judgments={string.Join("/",grades)}";
File.AppendAllText(Dir+"Runs/Rhythm-Longer.txt",line+"\n");
return line;
