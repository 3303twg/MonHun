// Run once from the project root: unity command 'script eval' --file Tools/Starfall/Assemble.cs
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Starfall;

const string root = "Assets/Starfall/";
const string scenePath = "Assets/Scenes/Starfall.unity";
if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
    SceneManager.GetActiveScene().isDirty)
    throw new InvalidOperationException("Save your scene and leave Play Mode before assembling Starfall.");
if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) || AssetDatabase.IsValidFolder(root+"Materials"))
    throw new InvalidOperationException("Starfall already exists. This generator won't overwrite edited assets.");

var meshes = AssetDatabase.LoadAllAssetsAtPath(root+"Starfall.fbx").OfType<Mesh>().ToDictionary(m => m.name);
var lit = Shader.Find("Universal Render Pipeline/Lit");
var glow = Shader.Find("Starfall/Radiance");
var reaction = Shader.Find("Starfall/Ground Reaction");
var air = Shader.Find("Starfall/Impact Air");
if (meshes.Count < 18 || !glow || !lit || !reaction || !air) throw new InvalidOperationException("Import the model and shaders first.");
var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
AssetDatabase.CreateFolder("Assets/Starfall", "Materials");

Transform Node(string name, Transform parent = null)
{
    var tr = new GameObject(name).transform;
    if (parent) tr.SetParent(parent,false);
    return tr;
}

Material SaveMat(string name, Material mat)
{
    mat.name = name;
    AssetDatabase.CreateAsset(mat,root+"Materials/"+name+".mat");
    return mat;
}

Material Stone(string name, Color tint, float metal = .05f, float smooth = .32f, Color emission = default)
{
    var mat = new Material(lit);
    mat.SetColor("_BaseColor",tint);
    mat.SetFloat("_Metallic",metal);
    mat.SetFloat("_Smoothness",smooth);
    mat.SetFloat("_Cull",0);
    if (emission.maxColorComponent > 0)
    {
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor",emission);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
    }
    return SaveMat(name,mat);
}

Material Radiance(string name, float r, float g, float b)
{
    var mat = new Material(glow);
    mat.SetColor("_Tint",new Color(r,g,b));
    return SaveMat(name,mat);
}

Material GroundEffect(string name, Color tint, string mode = null)
{
    var mat = new Material(reaction);
    mat.SetColor("_Tint",tint);
    if (mode != null)
    {
        mat.SetFloat(mode,1);
        mat.EnableKeyword(mode.ToUpperInvariant());
    }
    if (mode == "_Fracture")
    {
        mat.SetFloat("_Phase",1);
        mat.renderQueue = reaction.renderQueue+1;
    }
    return SaveMat(name,mat);
}

MeshRenderer Piece(string id, Transform parent, Material mat)
{
    var go = Node(id,parent).gameObject;
    go.AddComponent<MeshFilter>().sharedMesh = meshes[id];
    var renderer = go.AddComponent<MeshRenderer>();
    renderer.sharedMaterial = mat;
    if (mat.shader == glow || mat.shader == reaction) renderer.shadowCastingMode = ShadowCastingMode.Off;
    return renderer;
}

Light Lamp(string name, Transform parent, Color color, float range)
{
    var light = Node(name,parent).gameObject.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = color;
    light.range = range;
    light.intensity = 4;
    return light;
}

var spellRoot = Node("Starfall");
var spell = spellRoot.gameObject.AddComponent<StarfallSpell>();
spell.caster = Node("Cast Origin",spellRoot);
spell.target = Node("Impact Point",spellRoot);
spell.target.position = new Vector3(5,0,1.5f);
var cast = Node("01 - Invocation",spellRoot);
spell.zodiac = Piece("Zodiac",cast,Radiance("Starlight",.076f,2.58f,5.1f));
spell.orrery = Piece("Orrery",cast,Radiance("Solar Gold",3.6f,1.31f,.16f));
spell.incantation = Piece("Incantation",cast,Radiance("Glyphs",.39f,2.04f,3.8f));
spell.ascension = Piece("Ascension",cast,Radiance("Spirals",.045f,.59f,1.58f));
spell.zodiac.transform.localPosition = Vector3.up*.035f;
spell.orrery.transform.localPosition = Vector3.up*.055f;
spell.incantation.transform.localPosition = Vector3.up*.15f;
spell.arcLight = Lamp("Spell light",cast,new Color(.08f,.64f,1),5);
spell.arcLight.transform.localPosition = Vector3.up*1.16f;
spell.meteor = Node("02 - Meteor",spellRoot);
var crust = Stone("Obsidian",new Color(.132f,.054f,.061f),.31f,.45f,new Color(.058f,.004f,.001f));
Piece("Crust",spell.meteor,crust);
Piece("Magma",spell.meteor,Stone("Liquid Core",Color.red,0,.3f,new Color(14,2.65f,.14f)));
spell.meteor.gameObject.SetActive(false);
var blast = Node("03 - Impact",spellRoot);
spell.impactAir = SaveMat("Impact Air",new Material(air));
spell.fireLight = Lamp("Fire light",blast,new Color(1,.266f,.055f),9);
spell.fireLight.enabled = false;
spell.warning = Piece("Wave",blast,GroundEffect("Target",new Color(4.4f,.39f,.026f),"_Warning"));
spell.warning.name = "Impact marker";
spell.wave = Piece("Wave",blast,GroundEffect("Shockwave",new Color(3.91f,1.43f,.15f)));
spell.fissures = Piece("Fissures",blast,GroundEffect("Rift",new Color(4.2f,.46f,.019f),"_Fracture"));
spell.warning.enabled = spell.wave.enabled = spell.fissures.enabled = false;
var shards = Node("Debris",blast);
spell.debris = new Transform[26];
for (int i=0; i<spell.debris.Length; i++)
{
    var shard = Piece("Shard",shards,crust);
    shard.name = $"Fragment {i+1:00}";
    shard.gameObject.SetActive(false);
    spell.debris[i] = shard.transform;
}
var batch = Node("Fire, smoke and sparks",spellRoot).gameObject;
spell.sprites = batch.AddComponent<MeshFilter>();
var spriteMat = Radiance("Particles",1,1,1);
spriteMat.SetFloat("_Sprites",1);
spriteMat.EnableKeyword("_BILLBOARDS");
spriteMat.renderQueue = 3020;
EditorUtility.SetDirty(spriteMat);
var batchRenderer = batch.AddComponent<MeshRenderer>();
batchRenderer.sharedMaterial = spriteMat;
batchRenderer.shadowCastingMode = ShadowCastingMode.Off;
PrefabUtility.SaveAsPrefabAssetAndConnect(spellRoot.gameObject,root+"Starfall.prefab",InteractionMode.AutomatedAction);

var stage = Node("Astral terrace");
Piece("Slate",stage,Stone("Slate",new Color(.21f,.27f,.35f),.25f,.42f));
Piece("Basalt",stage,Stone("Basalt",new Color(.183f,.231f,.314f),.22f,.39f));
Piece("Pillars",stage,Stone("Pillars",new Color(.118f,.16f,.235f),.24f,.48f));
Piece("Inlay",stage,Stone("Etched Brass",new Color(.49f,.324f,.14f),.65f,.62f,new Color(.063f,.028f,.012f)));
Piece("Beacon",stage,Radiance("Beacon",.055f,.58f,1.94f));
var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
floor.name = "Ground";
floor.transform.SetParent(stage,false);
floor.transform.localScale = new Vector3(28,.5f,28);
floor.transform.position = new Vector3(0,-.302f,0);
floor.GetComponent<MeshRenderer>().sharedMaterial = Stone("Mortar",new Color(.035f,.052f,.087f));
floor.GetComponent<BoxCollider>().center = new Vector3(0,.104f,0);
var anchor = Node("Player");
anchor.position = new Vector3(-2.58f,0,-.81f);
var mage = Node("Astronomer",anchor);
Piece("Mantle",mage,Stone("Velvet",new Color(.21f,.137f,.415f),.08f,.39f));
Piece("Shadow",mage,Stone("Night",new Color(.042f,.019f,.085f)));
Piece("Brass",mage,Stone("Gold",new Color(.99f,.63f,.21f),.54f,.63f,new Color(.18f,.053f,.005f)));
Piece("Sapphire",mage,Radiance("Eyes",.24f,3.41f,6.9f));
var point = Node("Landing");
point.position = new Vector3(2.37f,0,.88f);

RenderSettings.ambientMode = AmbientMode.Flat;
RenderSettings.ambientLight = new Color(.23f,.28f,.44f);
RenderSettings.fog = true;
RenderSettings.fogMode = FogMode.Linear;
RenderSettings.fogStartDistance = 12;
RenderSettings.fogEndDistance = 28;
RenderSettings.fogColor = new Color(.048f,.096f,.19f);
var sun = Lamp("Moonlight",stage,new Color(.62f,.76f,1),1);
sun.type = LightType.Directional;
sun.intensity = 1.28f;
sun.shadows = LightShadows.Soft;
sun.transform.rotation = Quaternion.Euler(43,-33,0);
RenderSettings.sun = sun;
var cam = Node("Main Camera").gameObject.AddComponent<Camera>();
cam.tag = "MainCamera";
cam.clearFlags = CameraClearFlags.SolidColor;
cam.backgroundColor = RenderSettings.fogColor;
cam.allowHDR = true;
cam.nearClipPlane = .1f;
cam.farClipPlane = 80;
cam.gameObject.AddComponent<AudioListener>();
var data = cam.GetUniversalAdditionalCameraData();
data.renderPostProcessing = true;
data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
var profile = ScriptableObject.CreateInstance<VolumeProfile>();
AssetDatabase.CreateAsset(profile,root+"Starfall Look.asset");
var bloom = profile.Add<Bloom>();
bloom.intensity.Override(.62f);
bloom.threshold.Override(.78f);
bloom.scatter.Override(.71f);
bloom.highQualityFiltering.Override(true);
profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
profile.Add<Vignette>().intensity.Override(.28f);
foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component,profile);
EditorUtility.SetDirty(profile);
var volume = Node("Starfall Look",stage).gameObject.AddComponent<Volume>();
volume.isGlobal = true;
volume.sharedProfile = profile;
volume.priority = 10;

spell.caster = anchor;
spell.target = point;
spell.view = cam;
spell.loop = true;
cast.position = anchor.position;
PrefabUtility.RecordPrefabInstancePropertyModifications(cast);
PrefabUtility.RecordPrefabInstancePropertyModifications(spell);
var demo = cam.gameObject.AddComponent<StarfallDemo>();
demo.spell = spell;
demo.player = mage;
demo.Frame(0);
AssetDatabase.SaveAssets();
EditorSceneManager.SaveScene(scene,scenePath)
