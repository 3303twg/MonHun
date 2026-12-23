// unity command 'script eval' --file Tools/Arena/PlaceHunter.cs
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

const string scenePath = "Assets/Scenes/Arena.unity";

if (EditorApplication.isPlayingOrWillChangePlaymode)
    throw new InvalidOperationException("Leave Play Mode before placing the hunter.");

var scene = SceneManager.GetActiveScene();
if (scene.path != scenePath || scene.isDirty)
    throw new InvalidOperationException("Open Arena and save pending changes first.");
var playerAsset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hunter/Hunter.prefab");
var dummyAsset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hunter/Dummy.prefab");
if (!playerAsset || !dummyAsset || !Camera.main)
    throw new InvalidOperationException("Build the hunter prefabs and check the Arena camera.");

var spawn = GameObject.Find("Spawn");
var spawnPos = spawn ? spawn.transform.position : new Vector3(0f, 0f, -8f);

var hunter = GameObject.Find("Hunter");
if (hunter && !hunter.TryGetComponent<HunterCombat>(out _))
{
    if (hunter.transform.childCount!=7 || !hunter.transform.Find("Body") || !hunter.transform.Find("Blade"))
        throw new InvalidOperationException("Unexpected player hierarchy; refusing to replace it.");
    Undo.DestroyObjectImmediate(hunter);
}
if (!hunter)
{
    hunter=(GameObject)PrefabUtility.InstantiatePrefab(playerAsset,scene);
    hunter.transform.position=spawnPos+Vector3.up*.05f;
    PrefabUtility.RecordPrefabInstancePropertyModifications(hunter.transform);
}
if (!UnityEngine.Object.FindFirstObjectByType<HunterDummy>())
{
    var dummy=(GameObject)PrefabUtility.InstantiatePrefab(dummyAsset,scene);
    dummy.transform.position=spawnPos+new Vector3(0,.006f,3.15f);
    PrefabUtility.RecordPrefabInstancePropertyModifications(dummy.transform);
}

var camGo = GameObject.Find("Main Camera");
if (!camGo) throw new InvalidOperationException("Main Camera is missing.");
var view = camGo.GetComponent<ArenaView>();
if (!view) view = camGo.AddComponent<ArenaView>();
view.focus = hunter.transform;
view.distance = 4.85f;
view.minDistance = 3.2f;
view.maxDistance = 18f;
view.yaw = 0f;
view.pitch = 13f;
view.followHeight = 1.16f;

var look = GameObject.Find("Look Target");
if (look) look.SetActive(false);

var cam = camGo.GetComponent<Camera>();
cam.fieldOfView = 55f;
var rot = Quaternion.Euler(view.pitch, view.yaw, 0f);
var pivot = hunter.transform.position + Vector3.up * view.followHeight;
camGo.transform.position = pivot + rot * (Vector3.back * view.distance);
camGo.transform.rotation = rot;

EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
return $"Hunter placed at {hunter.transform.position} focus={view.focus.name}";
