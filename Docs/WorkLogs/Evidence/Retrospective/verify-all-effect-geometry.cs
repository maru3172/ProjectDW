using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>(); c.Stage.SetPaused(false);
double deadline=EditorApplication.timeSinceStartup+15;
while(c.Model.Phase!=BattlePhase.Choose) { if(EditorApplication.timeSinceStartup>deadline) throw new Exception("finish heal presentation"); await Task.Delay(8); }
var method=c.Stage.GetType().GetMethod("PlayReactionAccent",BindingFlags.NonPublic|BindingFlags.Instance);
if(method==null) throw new Exception("Physical reaction renderer missing");
int checkedShapes=0;
async Task Check(MixRecipe recipe,double baseDose,double finishDose)
{
    var reaction=CombatModel.EvaluateReaction(recipe.First,baseDose,recipe.Second,finishDose);
    var result=new TurnResult(recipe,TimingGrade.Perfect,reaction.Damage,0,0,false,false,recipe.Second,0,reaction.TotalPercent,reaction:reaction);
    var routine=(IEnumerator)method.Invoke(c.Stage,new object[]{result,c.Stage.EnemyImpactPosition(0),null}); c.Stage.StartCoroutine(routine);
    await Task.Delay(100);
    var root=GameObject.Find("Pigment effect · "+recipe.VisualKey);
    if(!root || root.transform.childCount!=12) throw new Exception("No geometry: "+recipe.Name);
    int visible=0; foreach(Transform child in root.transform) if(child.gameObject.activeSelf && child.GetComponent<MeshRenderer>() && child.localScale.sqrMagnitude>0) visible++;
    int expected=Mathf.Clamp(Mathf.RoundToInt(3+9*(float)reaction.Fullness),3,12);
    if(visible!=expected) throw new Exception("Dose particle count: "+recipe.Name);
    float expectedSize=Mathf.Lerp(.4f,1.35f,(float)reaction.Fullness)+(reaction.IsPure ? .25f : 0);
    if(Mathf.Abs(root.transform.localScale.x-expectedSize)>.005f) throw new Exception("Dose geometry scale: "+recipe.Name);
    if(root.GetComponentsInChildren<MeshRenderer>().Any(r=>r.sharedMaterial.IsKeywordEnabled("_EMISSION"))) throw new Exception("Emissive glare is forbidden");
    checkedShapes++;
    while(root.activeSelf) await Task.Delay(8);
}
foreach(var recipe in CombatModel.Recipes) { await Check(recipe,10,10); await Check(recipe,50,50); }
foreach(var recipe in CombatModel.NativeEffects) await Check(recipe,90,10);
return $"PASS: {checkedShapes} physical effect checks; all 21 mixtures at low/high concentration and all 7 native saturations, dose-scaled shapes/particles, no emission.";
