using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using ProjectDW.Combat;
using ProjectDW.UI;
var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>(); f.EnterBattle();
CombatController c=null;
double end=EditorApplication.timeSinceStartup+10;
while((c=UnityEngine.Object.FindAnyObjectByType<CombatController>())==null || c.Model.Phase!=BattlePhase.Choose)
{ if(EditorApplication.timeSinceStartup>end) throw new Exception("Battle handoff"); await Task.Delay(10); }
void Set(object obj,string prop,object value) => obj.GetType().GetProperty(prop).SetValue(obj,value);
var m=c.Model;
Set(m.Enemies[0],"Paint",(Pigment?)Pigment.Orange); Set(m.Enemies[0],"PaintPercent",80.0);
Set(m.Enemies[0],"Burn",7); Set(m.Enemies[0],"BurnTurns",2);
Set(m.Enemies[0],"DamageReduction",6); Set(m.Enemies[0],"ExposureBonus",10);
Set(m.Enemies[1],"Paint",(Pigment?)Pigment.Green); Set(m.Enemies[1],"PaintPercent",30.0);
c.ChoosePainter(1);
int frame=Time.frameCount; await Task.Delay(650);
if(Time.frameCount<=frame) throw new Exception("Frames are not moving");
var shapes=c.Stage.GetComponentsInChildren<Transform>();
bool Active(string name) => Array.Exists(shapes,t=>t.name==name && t.gameObject.activeInHierarchy);
if(!Active("Residual pigment embers") || !Active("Suppression vines") || !Active("Exposed ink fractures")) throw new Exception("Effect geometry missing");
return new { Characters=c.Stage.HeroCount, Embers=Active("Residual pigment embers"), Vines=Active("Suppression vines"), Fracture=Active("Exposed ink fractures"), Party=m.Painters.Select(p=>p.Name).ToArray(), Forecast=m.ActionPreview() };
