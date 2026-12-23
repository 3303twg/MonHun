// unity command script eval --file Tools/Arena/Assemble.cs --timeout 120
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

const string arenaRoot = "Assets/Arena/";
const string starfallRoot = "Assets/Starfall/";
const string scenePath = "Assets/Scenes/Arena.unity";
const string fbxPath = arenaRoot + "Arena.fbx";

if (EditorApplication.isPlayingOrWillChangePlaymode)
    throw new InvalidOperationException("Leave Play Mode before assembling the arena.");

if (SceneManager.GetActiveScene().isDirty)
    EditorSceneManager.SaveOpenScenes();
if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath))
    AssetDatabase.DeleteAsset(scenePath);

AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
if (importer != null)
{
    importer.globalScale = 1f;
    importer.useFileScale = true;
    importer.bakeAxisConversion = false;
    importer.materialImportMode = ModelImporterMaterialImportMode.None;
    importer.animationType = ModelImporterAnimationType.None;
    importer.importAnimation = false;
    importer.addCollider = false;
    importer.SaveAndReimport();
}

var meshes = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<Mesh>().ToDictionary(m => m.name);
if (meshes.Count < 6)
    throw new InvalidOperationException("Arena.fbx meshes are missing: " + string.Join(",", meshes.Keys));

Material LoadMat(string path)
{
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (!mat) throw new InvalidOperationException("Missing material " + path);
    return mat;
}

var slate = LoadMat(starfallRoot + "Materials/Slate.mat");
var basalt = LoadMat(starfallRoot + "Materials/Basalt.mat");
var pillars = LoadMat(starfallRoot + "Materials/Pillars.mat");
var inlay = LoadMat(starfallRoot + "Materials/Etched Brass.mat");
var beacon = LoadMat(starfallRoot + "Materials/Beacon.mat");
var mortar = LoadMat(starfallRoot + "Materials/Mortar.mat");
var rubble = LoadMat(starfallRoot + "Materials/Obsidian.mat");
var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(starfallRoot + "Starfall Look.asset");

var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

Transform Node(string name, Transform parent = null)
{
    var tr = new GameObject(name).transform;
    if (parent) tr.SetParent(parent, false);
    return tr;
}

MeshRenderer Piece(string id, Transform parent, Material mat, bool collide)
{
    if (!meshes.ContainsKey(id))
        throw new InvalidOperationException("Missing mesh " + id);
    var go = Node(id, parent).gameObject;
    go.AddComponent<MeshFilter>().sharedMesh = meshes[id];
    var renderer = go.AddComponent<MeshRenderer>();
    renderer.sharedMaterial = mat;
    if (collide)
    {
        var col = go.AddComponent<MeshCollider>();
        col.sharedMesh = meshes[id];
    }
    if (mat == beacon || mat == inlay)
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    return renderer;
}

var stage = Node("Astral arena");
Piece("Slate", stage, slate, true);
Piece("Basalt", stage, basalt, true);
Piece("Pillars", stage, pillars, true);
Piece("Rubble", stage, rubble, true);
Piece("Ground", stage, mortar, true);
Piece("Inlay", stage, inlay, false);
Piece("Beacon", stage, beacon, false);

var spawn = Node("Spawn");
spawn.position = new Vector3(0f, 0f, -8f);
var lookTarget = Node("Look Target");
lookTarget.position = new Vector3(0f, 1.2f, 0f);
lookTarget.gameObject.SetActive(false);

var velvet = LoadMat(starfallRoot + "Materials/Velvet.mat");
var gold = LoadMat(starfallRoot + "Materials/Gold.mat");
var hunterBeacon = LoadMat(starfallRoot + "Materials/Beacon.mat");
var hunterArmor = LoadMat(starfallRoot + "Materials/Obsidian.mat");
var hunter = Node("Hunter");
hunter.position = spawn.position + Vector3.up * 0.05f;
var hunterBody = hunter.gameObject.AddComponent<CharacterController>();
hunterBody.height = 1.82f;
hunterBody.radius = 0.34f;
hunterBody.center = new Vector3(0f, 0.91f, 0f);
hunterBody.stepOffset = 0.38f;
hunterBody.slopeLimit = 50f;
hunterBody.skinWidth = 0.06f;
hunter.gameObject.AddComponent<HunterMotor>();

void HunterPart(string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, Vector3? localEuler = null)
{
    var go = GameObject.CreatePrimitive(type);
    go.name = name;
    go.transform.SetParent(hunter, false);
    go.transform.localPosition = localPos;
    go.transform.localScale = localScale;
    if (localEuler.HasValue)
        go.transform.localRotation = Quaternion.Euler(localEuler.Value);
    var col = go.GetComponent<Collider>();
    if (col) UnityEngine.Object.DestroyImmediate(col);
    go.GetComponent<MeshRenderer>().sharedMaterial = mat;
}

HunterPart("Body", PrimitiveType.Capsule, new Vector3(0f, 0.92f, 0f), new Vector3(0.68f, 0.82f, 0.68f), velvet);
HunterPart("Head", PrimitiveType.Sphere, new Vector3(0f, 1.68f, 0.02f), new Vector3(0.38f, 0.38f, 0.38f), gold);
HunterPart("Visor", PrimitiveType.Cube, new Vector3(0f, 1.68f, 0.16f), new Vector3(0.28f, 0.08f, 0.08f), hunterBeacon);
HunterPart("Shoulder L", PrimitiveType.Cube, new Vector3(-0.34f, 1.28f, 0f), new Vector3(0.22f, 0.16f, 0.28f), hunterArmor);
HunterPart("Shoulder R", PrimitiveType.Cube, new Vector3(0.34f, 1.28f, 0f), new Vector3(0.22f, 0.16f, 0.28f), hunterArmor);
HunterPart("Blade", PrimitiveType.Cube, new Vector3(0.42f, 0.92f, 0.18f), new Vector3(0.08f, 0.08f, 0.92f), gold, new Vector3(-18f, 12f, 8f));
HunterPart("Cape", PrimitiveType.Cube, new Vector3(0f, 1.05f, -0.22f), new Vector3(0.46f, 0.72f, 0.06f), velvet);

RenderSettings.ambientMode = AmbientMode.Flat;
RenderSettings.ambientLight = new Color(0.28f, 0.34f, 0.5f);
RenderSettings.fog = true;
RenderSettings.fogMode = FogMode.Linear;
RenderSettings.fogStartDistance = 38f;
RenderSettings.fogEndDistance = 92f;
RenderSettings.fogColor = new Color(0.048f, 0.096f, 0.19f);

var sun = Node("Moonlight", stage).gameObject.AddComponent<Light>();
sun.type = LightType.Directional;
sun.color = new Color(0.62f, 0.76f, 1f);
sun.intensity = 1.55f;
sun.shadows = LightShadows.Soft;
sun.transform.rotation = Quaternion.Euler(43f, -33f, 0f);
RenderSettings.sun = sun;

void BeaconLamp(string name, Vector3 pos)
{
    var light = Node(name, stage).gameObject.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = new Color(0.18f, 0.62f, 1f);
    light.range = 16f;
    light.intensity = 3.4f;
    light.transform.position = pos;
}

BeaconLamp("Beacon N", new Vector3(0f, 4.2f, 32.6f));
BeaconLamp("Beacon E", new Vector3(42.2f, 4.6f, 0f));
BeaconLamp("Beacon S", new Vector3(0f, 4.6f, -42.2f));
BeaconLamp("Beacon W", new Vector3(-42.2f, 4.6f, 0f));

var camGo = Node("Main Camera").gameObject;
camGo.tag = "MainCamera";
var cam = camGo.AddComponent<Camera>();
cam.clearFlags = CameraClearFlags.SolidColor;
cam.backgroundColor = RenderSettings.fogColor;
cam.allowHDR = true;
cam.nearClipPlane = 0.1f;
cam.farClipPlane = 180f;
cam.fieldOfView = 50f;
camGo.transform.position = new Vector3(28f, 22f, -36f);
camGo.transform.LookAt(new Vector3(0f, 1.4f, 0f));
camGo.AddComponent<AudioListener>();
var data = cam.GetUniversalAdditionalCameraData();
data.renderPostProcessing = true;
data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
var view = camGo.AddComponent<ArenaView>();
view.focus = hunter;
view.distance = 7.6f;
view.minDistance = 3.2f;
view.maxDistance = 18f;
view.yaw = 0f;
view.pitch = 16f;
view.followHeight = 1.52f;
cam.fieldOfView = 55f;
var hunterCamRot = Quaternion.Euler(view.pitch, view.yaw, 0f);
var hunterPivot = hunter.position + Vector3.up * view.followHeight;
camGo.transform.position = hunterPivot + hunterCamRot * (Vector3.back * view.distance);
camGo.transform.rotation = hunterCamRot;

if (look)
{
    var volume = Node("Starfall Look", stage).gameObject.AddComponent<Volume>();
    volume.isGlobal = true;
    volume.sharedProfile = look;
    volume.priority = 10;
}

AssetDatabase.SaveAssets();
EditorSceneManager.SaveScene(scene, scenePath);
var build = EditorBuildSettings.scenes.ToList();
if (build.All(s => s.path != scenePath))
{
    build.Add(new EditorBuildSettingsScene(scenePath, true));
    EditorBuildSettings.scenes = build.ToArray();
}

return $"Arena assembled with {meshes.Count} meshes: {string.Join(", ", meshes.Keys)}";
