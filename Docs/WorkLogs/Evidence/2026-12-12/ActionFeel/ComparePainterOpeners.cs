// 노아(Cross)와 미루(Sweep)를 같은 방식으로 공격시켜 비교한다: 첫 타를 목표보다 offset초 일찍 누르고
// 후속 타는 누르지 않는다(첫 타 Perfect면 자동 Perfect가 나와야 함). 결과: 화가별 첫 타 목표, 등급, 후속 등급.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
async Task Until(Func<bool> c,string what,double timeout=20){double end=Time.realtimeSinceStartupAsDouble+timeout;while(!c()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(what);await Task.Delay(1);}}
var lines=new List<string>();
foreach(int painter in new[]{1,2})
foreach(double offset in new[]{0,.05,.09})
{
    var cur=UnityEngine.Object.FindAnyObjectByType<CombatController>(); if(cur)cur.ReturnToFormation();
    await Until(()=>UnityEngine.Object.FindAnyObjectByType<FormationScreen>(),"formation");
    var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); f.ChooseMap(MapId.MistForest); f.EnterBattle();
    CombatController c=null; await Until(()=>(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose,"battle");
    var m=c.Model; var def=m.Painters[painter].Definition;
    foreach(var e in m.Enemies)e.GetType().GetProperty("Health").SetValue(e,500);
    c.ChoosePainter(painter); c.Proceed();
    double target=c.AttackTargetSeconds;
    await Until(()=>c.AttackElapsed>=target-offset,"press");
    c.Proceed();
    var grades=new List<string>(); string last="";
    double end=Time.realtimeSinceStartupAsDouble+6;
    while(Time.realtimeSinceStartupAsDouble<end && grades.Count<def.AttackHits)
    {
        if(c.LastJudgment.Length>0 && c.LastJudgment!=last || c.LastJudgment.Length>0 && grades.Count==0){}
        if(c.LastMessage.Contains("/")){var tag=c.LastMessage+"|"+c.LastJudgment;if(tag!=last && c.LastJudgment.Length>0){grades.Add(c.LastJudgment);last=tag;}}
        if(m.Phase==BattlePhase.Choose || m.Phase==BattlePhase.Enemy)break;
        await Task.Delay(1);
    }
    lines.Add($"{m.Painters[painter].Name} {def.AttackMotion} hits={def.AttackHits} firstTarget={target:0.00}s pressedEarly={offset*1000:0}ms grades={string.Join("/",grades)} awaitingAfter={c.AwaitingAttackInput}");
}
System.IO.File.WriteAllLines("Docs/WorkLogs/Evidence/2026-12-12/ActionFeel/Runs/Openers-NoahMiru.txt",lines);
return string.Join("\n",lines);
