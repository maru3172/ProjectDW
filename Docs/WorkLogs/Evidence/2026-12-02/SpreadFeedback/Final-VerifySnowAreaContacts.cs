using System;using System.Linq;using System.Collections;using System.Reflection;using System.Threading.Tasks;using UnityEngine;using ProjectDW.Combat;using ProjectDW.UI;
CombatController c=null;BattleHud h=null;double limit=UnityEditor.EditorApplication.timeSinceStartup+15;
while(!(c=UnityEngine.Object.FindAnyObjectByType<CombatController>()) || !(h=UnityEngine.Object.FindAnyObjectByType<BattleHud>()) || c.Model.Phase==BattlePhase.Setup){var f=UnityEngine.Object.FindAnyObjectByType<FormationScreen>();if(f&&!c)f.EnterBattle();if(UnityEditor.EditorApplication.timeSinceStartup>limit)throw new Exception("Startup timeout");await Task.Delay(12);}
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
object Read(object o,string n)=>o.GetType().GetField(n,flags).GetValue(o);void Set(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
void Refresh()=>c.GetType().GetMethod("Refresh",flags).Invoke(c,null);
int checks=0;void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
async Task Until(Func<bool> condition,string text){double end=UnityEditor.EditorApplication.timeSinceStartup+12;while(!condition()){if(UnityEditor.EditorApplication.timeSinceStartup>end)throw new Exception(text);await Task.Delay(6);}}
async Task Photo(string name){c.SetPaused(true);((RectTransform)Read(h,"pausePanel")).gameObject.SetActive(false);h.GetType().GetMethod("StopTurnIntro",flags).Invoke(h,null);Canvas.ForceUpdateCanvases();h.GetType().GetMethod("LateUpdate",flags).Invoke(h,null);ScreenCapture.CaptureScreenshot("Docs/WorkLogs/Evidence/2026-12-02/SpreadFeedback/Live-Snow-"+name+".png");await Task.Delay(90);c.SetPaused(false);}
bool enabled=c.enabled;
try{
 c.enabled=false;c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.SetPaused(true);Set(c.Model,"Phase",BattlePhase.Setup);c.Model.SetMap(MapId.Snowfield);c.Model.SetParty(new[]{1,3,6,9});c.Model.GetType().GetMethod("ResetHealth",flags).Invoke(c.Model,null);Set(c.Model,"Phase",BattlePhase.RoundCleared);c.Model.AdvanceRound();Set(c.Model,"Phase",BattlePhase.Choose);
 foreach(var enemy in c.Model.Enemies)Set(enemy,"Health",1);Set(c.Model.Painters[0],"Charge",100);c.Model.SelectPainter(0);Set(c,"FocusedColor",0);
 c.Stage.SetMap(MapId.Snowfield);c.Stage.SetParty(c.Model.Palette,c.Model.Party);c.Stage.SetEncounter(c.Model);c.Stage.SelectEnemy(0);c.SetPaused(false);Refresh();await Task.Delay(120);
 c.UseSkill();Check(c.Model.Phase==BattlePhase.Timing,"area skill begins timing");c.GetType().GetField("timingStarted",flags).SetValue(c,Time.unscaledTimeAsDouble-CombatModel.TargetSeconds);c.Stage.PosePlayerSwing(CombatModel.TargetSeconds,false);c.GetType().GetMethod("Resolve",flags).Invoke(c,new object[]{TimingGrade.Perfect});
 Check(c.Model.Enemies.All(e=>e.Health==1),"area damage remains deferred before contacts");await Until(()=>!c.Model.Enemies[0].Alive,"primary skill did not contact");Check(!c.Model.Enemies[1].Alive && !c.Model.Enemies[2].Alive,"all ordinary area recipients share the explosion contact");
 await Until(()=>!c.Model.Enemies[1].Alive,"first splash did not contact");
 var feedback=Read(c.Stage,"feedback");var slots=((Array)Read(feedback,"bursts")).Cast<object>();
 Check(slots.Any(s=>((Transform)Read(s,"Root")).gameObject.activeSelf && Read(s,"Shape").ToString()=="Coat"),"a non-reaction splash must emit its own hit burst");await Photo("AreaSplashContact");
 await Until(()=>((IEnumerable)Read(c.Stage,"presentedDefeats")).Cast<object>().Count()==3,"all three area kills need one death presentation each");var roots=((IEnumerable)Read(c.Stage,"enemyRoots")).Cast<Transform>().ToArray();await Until(()=>roots[0].localScale.y<.6f && roots[0].gameObject.activeSelf,"parallel collapse did not reach its visible midpoint");
 Check(roots.All(r=>r.gameObject.activeSelf && r.localScale.y<.65f),"area kills collapse together");await Photo("AreaCollapse");await Until(()=>c.Model.Phase==BattlePhase.RoundCleared,"area deaths did not complete the round");
 Check(roots.All(r=>!r.gameObject.activeSelf),"all dead bodies hide after their own finishing effects");Check(c.Model.Painters[0].Charge==50 && c.Model.Painters.All(p=>p.Health==24),"one skill costs fifty and incidental targets cannot riposte");
 return new{result="PASS: snow area armor contacts, hit bursts and simultaneous deaths",checks};
}finally{c.StopAllCoroutines();c.Stage.StopAllCoroutines();c.enabled=enabled;c.SetPaused(true);}

