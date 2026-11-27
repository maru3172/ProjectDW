using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using ProjectDW.Combat;
var c=UnityEngine.Object.FindAnyObjectByType<CombatController>();
Canvas.ForceUpdateCanvases();
foreach(int i in new[]{0,1}) {
 var button=GameObject.Find("Select enemy body "+i).GetComponent<Button>();
 var screen=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
 var pointer=new PointerEventData(EventSystem.current){position=screen};
 var hits=new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer,hits);
 if(hits.Count==0 || hits[0].gameObject!=button.gameObject) throw new Exception("Enemy body is blocked by another UI element: "+i);
 button.onClick.Invoke();
 if(c.Model.TargetIndex!=i || !c.CurrentActionText.Contains(c.Model.Enemies[i].Name)) throw new Exception("Clicked enemy not selected");
}
var marker=GameObject.Find("Target marker");
var label=GameObject.Find("Target marker label").GetComponent<TMPro.TMP_Text>();
if(label.text!="지정 대상" || !marker.activeSelf) throw new Exception("Target marker missing");
return new { target=c.Model.TargetIndex, action=c.CurrentActionText, marker=label.text, frame=Time.frameCount };