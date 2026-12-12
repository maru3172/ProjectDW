// 실제 전투에서 한 턴에 서로 다른 혼합 반응 3개를 터뜨리고, 3단계 연출(Bloom)이 켜진 프레임에서 에디터를 멈춘다(캡처용).
// 적 체력·물감은 반사로만 설정한다(제품 코드 무변경). 결과: 각 반응의 연쇄 단계·배율·피해.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.Presentation;
using ProjectDW.UI;
async Task Until(Func<bool> c,string what,double timeout=20){double end=Time.realtimeSinceStartupAsDouble+timeout;while(!c()){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException(what);await Task.Delay(1);}}
var cur=UnityEngine.Object.FindAnyObjectByType<CombatController>(); if(cur)cur.ReturnToFormation();
await Until(()=>UnityEngine.Object.FindAnyObjectByType<FormationScreen>(),"formation");
var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); f.ChooseMap(MapId.MistForest); f.EnterBattle();
CombatController c=null; await Until(()=>(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose,"battle");
var m=c.Model; var flags=BindingFlags.Instance|BindingFlags.NonPublic;
foreach(var e in m.Enemies)e.GetType().GetProperty("Health").SetValue(e,500);
var colors=m.Painters.Select(p=>p.Color).ToArray();
Pigment Other(int painter,int skip)=>colors.Where((col,i)=>i!=painter && col!=colors[painter]).Skip(skip).First();
var feedback=typeof(BattleStage).GetField("feedback",flags).GetValue(c.Stage);
var bursts=(Array)feedback.GetType().GetField("bursts",flags).GetValue(feedback);
bool BloomActive(){foreach(var b in bursts){var root=(Transform)b.GetType().GetField("Root").GetValue(b);var shape=b.GetType().GetField("Shape").GetValue(b).ToString();if(root && root.gameObject.activeSelf && shape=="Bloom")return true;}return false;}
string report="";
for(int a=0;a<3;a++)
{
    await Until(()=>m.Phase==BattlePhase.Choose,"choose "+a);
    typeof(EnemyState).GetMethod("SetPaintLayers",flags).Invoke(m.Enemies[0],new object[]{new[]{new PaintLayer(Other(a,a),90)}});
    c.ChooseTarget(0); c.ChoosePainter(a); c.Proceed();
    await Until(()=>c.AttackElapsed>=c.AttackTargetSeconds,"timing "+a); c.Proceed();
    int part=0;
    double end=Time.realtimeSinceStartupAsDouble+15;
    while(m.Phase!=BattlePhase.Choose && Time.realtimeSinceStartupAsDouble<end)
    {
        if(c.AwaitingAttackInput && c.AttackPart>part && c.AttackElapsed>=c.AttackTargetSeconds){part=c.AttackPart;c.Proceed();}
        if(a==2 && BloomActive()){UnityEditor.EditorApplication.isPaused=true;report+=$" | frozen on Bloom (step3) chain={m.ChainedReactionCount}";return report.Trim(' ','|');}
        await Task.Delay(1);
    }
    report+=$" | action{a+1} chain={m.ChainedReactionCount}";
}
return report+" | Bloom not seen";
