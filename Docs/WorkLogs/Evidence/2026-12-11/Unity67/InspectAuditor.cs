using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Unity.ProjectAuditor.Editor.ProjectAuditorSettings")).FirstOrDefault(t=>t!=null);
if(type==null)throw new Exception("settings type missing");
var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.FlattenHierarchy;
var instance=type.GetProperty("instance",flags)?.GetValue(null) as UnityEngine.Object;
if(!instance)throw new Exception("settings singleton missing");
var so=new SerializedObject(instance);var iter=so.GetIterator();var rows=new System.Collections.Generic.List<string>();
while(iter.NextVisible(true)){if(iter.propertyPath.Contains("DiagnosticParams"))rows.Add(iter.propertyPath+"/"+iter.propertyType+"/"+(iter.isArray ? iter.arraySize.ToString() : ""));}
return string.Join("\n",rows)+"\nMembers:"+string.Join(",",type.GetMembers(flags).Where(m=>m.Name.Contains("Save") || m.Name.Contains("Diagnostic")).Select(m=>m.Name));
