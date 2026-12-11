// 전투 진입(편성 → 전투 씬 Choose)과 라운드 전환에 걸린 실제 시간과 그 사이 가장 긴 프레임을 잰다.
// 결과: Performance/Runs/<label>.txt. label은 Performance/Run-Label.txt 첫 줄.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;

const string Dir="Docs/WorkLogs/Evidence/2026-12-12/Performance/";
string label=File.Exists(Dir+"Run-Label.txt") ? File.ReadAllLines(Dir+"Run-Label.txt")[0].Trim() : "Entry";
var lines=new List<string>();
async Task Until(Func<bool> condition,string what,double timeout=30)
{ double end=EditorApplication.timeSinceStartup+timeout; while(!condition()){ if(EditorApplication.timeSinceStartup>end) throw new TimeoutException(what); await Task.Delay(1);} }
async Task Span(string name,Func<Task> body)
{
    using var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",5000);
    var t0=System.Diagnostics.Stopwatch.StartNew(); int f0=Time.frameCount;
    await body();
    var samples=new List<ProfilerRecorderSample>(main.Count); main.CopyTo(samples);
    var ms=samples.Select(s=>s.Value/1e6).OrderByDescending(x=>x).ToList();
    lines.Add($"{name}: wallMs={t0.Elapsed.TotalMilliseconds:0.0} frames={Time.frameCount-f0} longestFramesMs={string.Join("/",ms.Take(3).Select(x=>x.ToString("0.0")))}");
}
foreach(var mapName in new[]{"MistForest","Snowfield","Village"})
{
    var map=(MapId)Enum.Parse(typeof(MapId),mapName);
    var current=UnityEngine.Object.FindAnyObjectByType<CombatController>(); if(current) current.ReturnToFormation();
    await Until(()=>UnityEngine.Object.FindAnyObjectByType<FormationScreen>(),"formation");
    await Task.Delay(500);
    var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();
    CombatController c=null;
    await Span(mapName+".enterBattle",async()=>{ formation.ChooseMap(map); formation.EnterBattle(); await Until(()=>(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose,"battle"); });
}
lines.Insert(0,$"label={label} time={DateTime.Now:O} unity={Application.unityVersion}");
File.WriteAllLines(Dir+"Runs/"+label+".txt",lines);
return string.Join("\n",lines);
