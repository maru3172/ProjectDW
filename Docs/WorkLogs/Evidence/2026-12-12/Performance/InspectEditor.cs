using UnityEditor;
using UnityEditor.SceneManagement;
var s=EditorSceneManager.GetActiveScene();
return $"scene={s.path} dirty={s.isDirty} playOptsEnabled={EditorSettings.enterPlayModeOptionsEnabled} opts={EditorSettings.enterPlayModeOptions} buildScenes={string.Join(",",System.Array.ConvertAll(EditorBuildSettings.scenes,x=>x.path))}";
