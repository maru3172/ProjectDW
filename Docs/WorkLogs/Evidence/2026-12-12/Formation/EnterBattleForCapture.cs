// 캡처용: 편성 화면에서 MistForest 전투로 들어가 선택 단계까지 기다린다.
using System;
using System.Threading.Tasks;
using UnityEngine;
using ProjectDW.Combat;
using ProjectDW.UI;
var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();
if(f){f.ChooseMap(MapId.MistForest);f.EnterBattle();}
CombatController c=null; double end=Time.realtimeSinceStartupAsDouble+20;
while(!((c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) && c.Model.Phase==BattlePhase.Choose)){if(Time.realtimeSinceStartupAsDouble>end)throw new TimeoutException("battle");await Task.Delay(20);}
await Task.Delay(1500);
return $"round={c.Model.Round} phase={c.Model.Phase} screen={Screen.width}x{Screen.height}";
