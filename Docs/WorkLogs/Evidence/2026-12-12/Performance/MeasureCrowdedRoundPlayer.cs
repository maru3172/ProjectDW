// Player용 성능 측정 판(MeasureCrowdedRound.cs와 같은 시나리오, 에디터 API를 실시간 시계로 바꿈).
// 실행: Development Player를 PROJECTDW_PERF_DIR(이 폴더 절대경로)·PROJECTDW_PERF_LABEL 환경변수로 띄운 뒤
//   unity command script eval --runtime ProjectDW --file Docs/WorkLogs/Evidence/2026-12-12/Performance/MeasureCrowdedRoundPlayer.cs --timeout 300
// 추가 기록: 부팅부터 편성 화면까지, 전투 진입 시간. 포커스를 잃어도 멈추지 않게 Application.runInBackground만 런타임에 켠다(설정 파일 무변경).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;

string Dir=Environment.GetEnvironmentVariable("PROJECTDW_PERF_DIR").TrimEnd('/','\\')+"/";
Application.runInBackground=true;
const int Seed=20261211;
string label=Environment.GetEnvironmentVariable("PROJECTDW_PERF_LABEL") ?? "PlayerRun";
var mapName=File.Exists(Dir+"Run-Map.txt") ? File.ReadAllLines(Dir+"Run-Map.txt")[0].Trim() : "MistForest";
var mapId=(MapId)Enum.Parse(typeof(MapId),mapName);
Directory.CreateDirectory(Dir+"Runs");
// 실험 조건: Run-VSync.txt가 있으면 그 값으로 QualitySettings.vSyncCount를 측정 중에만 바꾸고 끝나면 되돌린다(프로젝트 설정 파일은 저장하지 않음).
int previousVSync=QualitySettings.vSyncCount;
int vSync=File.Exists(Dir+"Run-VSync.txt") ? int.Parse(File.ReadAllLines(Dir+"Run-VSync.txt")[0].Trim()) : previousVSync;
QualitySettings.vSyncCount=vSync;
try{

async Task Until(Func<bool> condition,string what,double timeout=20)
{
    double end=Time.realtimeSinceStartupAsDouble+timeout;
    while(!condition()){ if(Time.realtimeSinceStartupAsDouble>end) throw new TimeoutException(what); await Task.Delay(8); }
}
async Task Wait(double seconds){ double end=Time.realtimeSinceStartupAsDouble+seconds; while(Time.realtimeSinceStartupAsDouble<end) await Task.Delay(8); }

var current=UnityEngine.Object.FindAnyObjectByType<CombatController>(); if(current) current.ReturnToFormation();
await Until(()=>UnityEngine.Object.FindAnyObjectByType<FormationScreen>(),"formation");
var formation=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();
double bootToFormation=Time.realtimeSinceStartupAsDouble;
double entryStart=Time.realtimeSinceStartupAsDouble;
formation.ChooseMap(mapId); formation.EnterBattle();
CombatController c=null;
await Until(()=>(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose,"battle");
double entryMs=(Time.realtimeSinceStartupAsDouble-entryStart)*1000;
var model=c.Model;
typeof(CombatModel).GetField("<EncounterSeed>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(model,Seed);

int playerActions=0;
async Task Step()
{
    if(model.Selected.Count==0) c.ChoosePainter(Enumerable.Range(0,4).First(i=>model.CanSelectPainter(i)));
    bool skill=model.SelectedPainter.SkillReady;
    if(skill) c.UseSkill(); else c.Proceed();
    await Until(()=>c.AttackElapsed>=c.AttackTargetSeconds-.025,"attack timing"); c.Proceed(); playerActions++;
    double deadline=Time.realtimeSinceStartupAsDouble+20;
    while(model.Phase==BattlePhase.Timing || model.Phase==BattlePhase.Resolving || model.Phase==BattlePhase.Enemy)
    {
        if(Time.realtimeSinceStartupAsDouble>deadline) throw new TimeoutException("presentation");
        if(model.Phase==BattlePhase.Resolving && c.AwaitingAttackInput && c.AttackElapsed>=c.AttackTargetSeconds-.025) c.Proceed();
        if(c.AwaitingDefenseInput)
        {
            var enemy=model.ActingEnemy;
            await Until(()=>c.EnemyElapsed>=CombatModel.EnemyContactSeconds-.025 || !c.AwaitingDefenseInput,"defense");
            if(c.AwaitingDefenseInput) c.Proceed();
            await Until(()=>model.Phase!=BattlePhase.Enemy || model.ActingEnemy!=enemy,"enemy");
        }
        await Task.Delay(8);
    }
}
// 라운드 1을 같은 봇으로 넘기고 라운드 2(적 3)로 들어간다.
for(int s=0;s<40 && model.Round==1;s++)
{
    if(model.Phase==BattlePhase.RoundCleared){ c.Proceed(); break; }
    if(model.Finished) throw new InvalidOperationException("finished in round 1: "+model.Phase);
    await Step();
}
if(model.Round!=2 || model.Enemies.Count!=3) throw new InvalidOperationException($"round2 setup failed: round={model.Round} enemies={model.Enemies.Count}");
await Until(()=>model.Phase==BattlePhase.Choose,"round2 choose");
File.WriteAllText(Dir+"Runs/"+label+".ready",DateTime.Now.ToString("O"));
await Wait(2.0); // 외부 프로파일러 기록 시작 여유

var rows=new List<string>{"window,frame,mainThreadMs,gcAllocBytes"};
var summary=new List<string>();
string preState=string.Join(";",model.Enemies.Select(e=>$"{e.Name}:{e.Health}:{e.PaintPercent}"))+"|"+string.Join(";",model.Painters.Select(p=>$"{p.Name}:{p.Health}:{p.Charge}"));
async Task Measure(string window,Func<Task> body)
{
    using var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",20000);
    using var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",20000);
    var stageNames=new[]{"Update.ScriptRunBehaviourUpdate","Update.ScriptRunDelayedDynamicFrameRate","PreLateUpdate.ScriptRunBehaviourLateUpdate","PostLateUpdate.PlayerUpdateCanvases","TimeUpdate.WaitForLastPresentationAndUpdateTime","GC.Collect"};
    var stages=stageNames.Select(n=>ProfilerRecorder.StartNew(n=="GC.Collect"?ProfilerCategory.Memory:ProfilerCategory.Internal,n,20000)).ToArray();
    int f0=Time.frameCount; double t0=Time.realtimeSinceStartupAsDouble;
    await body();
    double elapsed=Time.realtimeSinceStartupAsDouble-t0; int frames=Time.frameCount-f0;
    var ms=new List<double>(); var mainSamples=new List<ProfilerRecorderSample>(main.Count); main.CopyTo(mainSamples);
    var gcSamples=new List<ProfilerRecorderSample>(gc.Count); gc.CopyTo(gcSamples);
    for(int i=0;i<mainSamples.Count;i++)
    {
        double m=mainSamples[i].Value/1e6; ms.Add(m);
        rows.Add($"{window},{i},{m:0.000},{(i<gcSamples.Count?gcSamples[i].Value:0)}");
    }
    ms.Sort();
    double avg=ms.Count>0?ms.Average():0, med=ms.Count>0?ms[ms.Count/2]:0, p99=ms.Count>0?ms[Math.Min(ms.Count-1,(int)Math.Ceiling(ms.Count*.99)-1)]:0, max=ms.Count>0?ms[ms.Count-1]:0;
    int hitches=ms.Count(x=>x>50);
    double sd=ms.Count>1?Math.Sqrt(ms.Sum(x=>(x-avg)*(x-avg))/(ms.Count-1)):0;
    // 1% 저점 FPS = 가장 느린 1% 프레임들의 평균 시간의 역수
    int worst=Math.Max(1,ms.Count/100); double worstAvg=ms.Count>0?ms.Skip(ms.Count-worst).Average():0;
    long gcTotal=gcSamples.Sum(x=>x.Value);
    var worstIdx=Enumerable.Range(0,mainSamples.Count).OrderByDescending(i=>mainSamples[i].Value).Take(worst).ToList();
    var stageLines=new List<string>();
    for(int k=0;k<stages.Length;k++)
    {
        var list=new List<ProfilerRecorderSample>(stages[k].Count); stages[k].CopyTo(list);
        var v=list.Select(x=>x.Value/1e6).ToList(); int n=v.Count; var sorted=v.OrderBy(x=>x).ToList();
        double worstShare=worstIdx.Where(i=>i<n).Select(i=>v[i]).DefaultIfEmpty(0).Average();
        stageLines.Add($"  {window}.{stageNames[k]}: count={list.Sum(x=>x.Count)} frames={n} avg={(n>0?v.Average():0):0.000} p99={(n>0?sorted[Math.Min(n-1,(int)Math.Ceiling(n*.99)-1)]:0):0.000} max={(n>0?sorted[n-1]:0):0.000} avgInWorst1%={worstShare:0.000}");
        stages[k].Dispose();
    }
    summary.Add($"{window}: wallFps={frames/elapsed:0.0} frames={frames} seconds={elapsed:0.00} mainMs avg={avg:0.000} sd={sd:0.000} median={med:0.000} p99={p99:0.000} max={max:0.000} mainFpsAvg={(avg>0?1000/avg:0):0.0} mainFps1%Low={(worstAvg>0?1000/worstAvg:0):0.0} gcBytesPerFrame={(frames>0?gcTotal/(double)Math.Max(1,gcSamples.Count):0):0} gcTotal={gcTotal} samples={ms.Count} hitchesOver50ms={hitches}");
    summary.AddRange(stageLines);
}
await Measure("idle",()=>Wait(6.0));
await Measure("combat",async()=>{ for(int s=0;s<6 && model.Phase==BattlePhase.Choose && model.Round==2;s++) await Step(); });
string postState=string.Join(";",model.Enemies.Select(e=>$"{e.Name}:{e.Health}:{e.PaintPercent}"))+"|"+string.Join(";",model.Painters.Select(p=>$"{p.Name}:{p.Health}:{p.Charge}"));
summary.Insert(0,$"label={label} player=true bootToFormationS={bootToFormation:0.00} battleEntryMs={entryMs:0.0} refreshHz={Screen.currentResolution.refreshRateRatio.value:0.##} fullScreenMode={Screen.fullScreenMode} vSync={vSync} map={mapId} seed={Seed} time={DateTime.Now:O} unity={Application.unityVersion} screen={Screen.width}x{Screen.height} playerActions={playerActions} phase={model.Phase} round={model.Round}");
summary.Add("preState="+preState); summary.Add("postState="+postState);
File.WriteAllLines(Dir+"Runs/"+label+".csv",rows); File.WriteAllLines(Dir+"Runs/"+label+".txt",summary);
File.WriteAllText(Dir+"Runs/"+label+".done",DateTime.Now.ToString("O"));
return string.Join("\n",summary);
}finally{QualitySettings.vSyncCount=previousVSync;}
