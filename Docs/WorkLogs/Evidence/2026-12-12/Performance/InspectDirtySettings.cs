// 되돌린 렌더 설정 에셋이 에디터 메모리에서 다시 '변경됨' 상태인지 확인한다(저장하지 않음).
using UnityEditor;
var paths=new[]{"Assets/Settings/DefaultVolumeProfile.asset","Assets/Settings/PC_RPAsset.asset","Assets/Settings/UniversalRenderPipelineGlobalSettings.asset"};
var lines=new System.Collections.Generic.List<string>();
foreach(var p in paths){var o=AssetDatabase.LoadMainAssetAtPath(p);lines.Add(p+" dirty="+(o!=null && EditorUtility.IsDirty(o)));}
return string.Join("\n",lines);
