using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
var rows=new System.Collections.Generic.List<string>();int errors=0;
foreach(var guid in AssetDatabase.FindAssets("t:Shader",new[]{"Assets/ProjectDW"}))
{
 var path=AssetDatabase.GUIDToAssetPath(guid);var shader=AssetDatabase.LoadAssetAtPath<Shader>(path);
 var messages=ShaderUtil.GetShaderMessages(shader);errors+=messages.Count(m=>m.severity.ToString()=="Error");
 rows.Add(path+"/supported="+shader.isSupported+"/errors="+messages.Count(m=>m.severity.ToString()=="Error"));
}
if(errors>0)throw new Exception("Project shader errors: "+errors);
return "PASS: project shaders errors0\n"+string.Join("\n",rows);
