// unity command 'script eval' --file Tools/Hunter/BindZodiac.cs
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

if (EditorApplication.isPlayingOrWillChangePlaymode)
    throw new InvalidOperationException("Leave Play Mode before binding the zodiac.");

var starfall = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Starfall/Starfall.prefab");
if (!starfall) throw new InvalidOperationException("Starfall prefab is missing.");

void Bind(GameObject hunter)
{
    if (!hunter) return;
    var zodiac = hunter.GetComponent<HunterZodiac>();
    if (!zodiac) zodiac = hunter.AddComponent<HunterZodiac>();
    zodiac.starfallPrefab = starfall;
    zodiac.sealSeconds = 0.78f;
    zodiac.sealSpacing = 0.48f;
    zodiac.sealRadius = 0.72f;
    zodiac.torsoHeight = 1.08f;
    var cam = Camera.main;
    if (cam) zodiac.view = cam.GetComponent<ArenaView>();
    EditorUtility.SetDirty(hunter);
}

var prefabPath = "Assets/Hunter/Hunter.prefab";
var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
Bind(prefabRoot);
PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
PrefabUtility.UnloadPrefabContents(prefabRoot);

var sceneHunter = GameObject.Find("Hunter");
Bind(sceneHunter);
if (sceneHunter)
{
    PrefabUtility.RecordPrefabInstancePropertyModifications(sceneHunter);
    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    EditorSceneManager.SaveOpenScenes();
}

AssetDatabase.SaveAssets();
return $"Zodiac bound prefab={(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<HunterZodiac>() != null)} scene={(sceneHunter && sceneHunter.GetComponent<HunterZodiac>())}";
