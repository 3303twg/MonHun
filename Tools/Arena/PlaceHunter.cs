// unity command script eval --file Tools/Arena/PlaceHunter.cs --timeout 120
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

const string scenePath = "Assets/Scenes/Arena.unity";

if (EditorApplication.isPlayingOrWillChangePlaymode)
    throw new InvalidOperationException("Leave Play Mode before placing the hunter.");

if (SceneManager.GetActiveScene().path != scenePath)
    EditorSceneManager.OpenScene(scenePath);

Material LoadMat(string path)
{
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (!mat) throw new InvalidOperationException("Missing material " + path);
    return mat;
}

var velvet = LoadMat("Assets/Starfall/Materials/Velvet.mat");
var gold = LoadMat("Assets/Starfall/Materials/Gold.mat");
var beacon = LoadMat("Assets/Starfall/Materials/Beacon.mat");
var obsidian = LoadMat("Assets/Starfall/Materials/Obsidian.mat");

var spawn = GameObject.Find("Spawn");
var spawnPos = spawn ? spawn.transform.position : new Vector3(0f, 0f, -8f);

var existing = GameObject.Find("Hunter");
if (existing)
    UnityEngine.Object.DestroyImmediate(existing);

var hunter = new GameObject("Hunter");
hunter.transform.position = spawnPos + Vector3.up * 0.05f;
hunter.transform.rotation = Quaternion.identity;

var controller = hunter.AddComponent<CharacterController>();
controller.height = 1.82f;
controller.radius = 0.34f;
controller.center = new Vector3(0f, 0.91f, 0f);
controller.stepOffset = 0.38f;
controller.slopeLimit = 50f;
controller.skinWidth = 0.06f;
hunter.AddComponent<HunterMotor>();

GameObject Part(string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, Vector3? localEuler = null)
{
    var go = GameObject.CreatePrimitive(type);
    go.name = name;
    go.transform.SetParent(hunter.transform, false);
    go.transform.localPosition = localPos;
    go.transform.localScale = localScale;
    if (localEuler.HasValue)
        go.transform.localRotation = Quaternion.Euler(localEuler.Value);
    var col = go.GetComponent<Collider>();
    if (col) UnityEngine.Object.DestroyImmediate(col);
    go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    return go;
}

Part("Body", PrimitiveType.Capsule, new Vector3(0f, 0.92f, 0f), new Vector3(0.68f, 0.82f, 0.68f), velvet);
Part("Head", PrimitiveType.Sphere, new Vector3(0f, 1.68f, 0.02f), new Vector3(0.38f, 0.38f, 0.38f), gold);
Part("Visor", PrimitiveType.Cube, new Vector3(0f, 1.68f, 0.16f), new Vector3(0.28f, 0.08f, 0.08f), beacon);
Part("Shoulder L", PrimitiveType.Cube, new Vector3(-0.34f, 1.28f, 0f), new Vector3(0.22f, 0.16f, 0.28f), obsidian);
Part("Shoulder R", PrimitiveType.Cube, new Vector3(0.34f, 1.28f, 0f), new Vector3(0.22f, 0.16f, 0.28f), obsidian);
Part("Blade", PrimitiveType.Cube, new Vector3(0.42f, 0.92f, 0.18f), new Vector3(0.08f, 0.08f, 0.92f), gold, new Vector3(-18f, 12f, 8f));
Part("Cape", PrimitiveType.Cube, new Vector3(0f, 1.05f, -0.22f), new Vector3(0.46f, 0.72f, 0.06f), velvet);

var camGo = GameObject.Find("Main Camera");
if (!camGo) throw new InvalidOperationException("Main Camera is missing.");
var view = camGo.GetComponent<ArenaView>();
if (!view) view = camGo.AddComponent<ArenaView>();
view.focus = hunter.transform;
view.distance = 7.6f;
view.minDistance = 3.2f;
view.maxDistance = 18f;
view.yaw = 0f;
view.pitch = 16f;
view.followHeight = 1.52f;

var look = GameObject.Find("Look Target");
if (look) look.SetActive(false);

var cam = camGo.GetComponent<Camera>();
cam.fieldOfView = 55f;
var rot = Quaternion.Euler(view.pitch, view.yaw, 0f);
var pivot = hunter.transform.position + Vector3.up * view.followHeight;
camGo.transform.position = pivot + rot * (Vector3.back * view.distance);
camGo.transform.rotation = rot;

EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
EditorSceneManager.SaveOpenScenes();
return $"Hunter placed at {hunter.transform.position} focus={view.focus.name}";
