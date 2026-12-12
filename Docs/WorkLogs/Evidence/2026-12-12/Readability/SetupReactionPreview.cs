// 캡처용: 첫 적에 빨강 80%를 칠하고(반사, 제품 코드 무변경) 노아를 선택해 카드·가운데 예고에 반응이 뜨게 한다.
using System.Reflection;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
typeof(EnemyState).GetMethod("SetPaintLayers",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c.Model.Enemies[0],new object[]{new[]{new PaintLayer(Pigment.Red,80)}});
c.ChooseTarget(0); c.ChoosePainter(1); return 1;
