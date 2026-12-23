// Generate the reusable controller and prefabs once, after Import.cs.
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

const string root = "Assets/Hunter/";
const string source = root+"Kestrel.fbx";
var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(source);
var clips = AssetDatabase.LoadAllAssetsAtPath(source).OfType<AnimationClip>()
    .Where(c => !c.name.StartsWith("__")).ToDictionary(c=>c.name);
if (EditorApplication.isPlayingOrWillChangePlaymode || clips.Count!=9 || clips.Values.Any(c=>!c.humanMotion))
    throw new InvalidOperationException("Import the humanoid clips in Edit Mode first.");
if (AssetDatabase.LoadAssetAtPath<GameObject>(root+"Hunter.prefab"))
    throw new InvalidOperationException("Hunter prefab already exists.");
if (!AssetDatabase.IsValidFolder(root+"Materials")) AssetDatabase.CreateFolder("Assets/Hunter","Materials");

var controller = AnimatorController.CreateAnimatorControllerAtPath(root+"Hunter.controller");
var machine = controller.layers[0].stateMachine;
int index = 0;
foreach (var name in new[]{"Idle","Jog","Sprint","Roll","Slash","Sweep","Finisher","Cleave","Thrust"})
{
    var state = machine.AddState(name,new Vector3(310+(index%3)*235,50+(index/3)*92,0));
    state.motion = clips[name];
    if (index == 0) machine.defaultState = state;
    if (name=="Jog" || name=="Sprint") state.speed = 1.22f;
    index++;
}

var mats = new Dictionary<string,Material>();
void Surface(string name, string hex, float metal, float smooth, float glow=0)
{
    var path=root+"Materials/"+name+".mat";
    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (!m)
    {
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        m.SetColor("_BaseColor",color);
        m.SetFloat("_Metallic",metal);
        m.SetFloat("_Smoothness",smooth);
        if (glow>0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color.linear*glow);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m,path);
    }
    mats.Add(name,m);
}
Surface("Ink","242336",.13f,.28f);
Surface("Steel","526D89",.33f,.48f,.09f);
Surface("Edge","C5E4EE",.31f,.65f,.32f);
Surface("Copper","FFAF54",.52f,.57f,.39f);
Surface("Scarf","14C0AB",0,.26f,.24f);
Surface("Ivory","F8E6BC",.09f,.31f,.16f);
Surface("DeepSea","10506B",.24f,.38f,.11f);
Surface("Hide","843F2E",.02f,.26f,.1f);
Surface("Ice","66F5FF",0,.44f,3.5f);

var preview = EditorSceneManager.NewPreviewScene();
try
{
    var player = new GameObject("Hunter");
    SceneManager.MoveGameObjectToScene(player,preview);
    var body = player.AddComponent<CharacterController>();
    body.height=1.82f;
    body.center=Vector3.up*.91f;
    body.radius=.34f;
    body.stepOffset=.38f;
    body.skinWidth=.06f;
    body.slopeLimit=50;
    player.AddComponent<HunterMotor>();
    var model=(GameObject)PrefabUtility.InstantiatePrefab(fbx,preview);
    model.transform.SetParent(player.transform,false);
    var animator=model.GetComponent<Animator>();
    animator.runtimeAnimatorController=controller;
    animator.applyRootMotion=false;
    animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
    foreach (var renderer in model.GetComponentsInChildren<Renderer>())
    {
        renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>mats[m.name]).ToArray();
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
    }
    var blade = model.GetComponentsInChildren<Transform>().Single(t=>t.name=="Sunspike");
    var tip = new GameObject("Blade trail").transform;
    tip.SetParent(blade,false);
    tip.localPosition=new Vector3(0,-1.408f,.102f);
    var edge=tip.gameObject.AddComponent<TrailRenderer>();
    edge.time=.118f;
    edge.emitting=false;
    edge.startWidth=.106f;
    edge.endWidth=.005f;
    edge.minVertexDistance=.022f;
    edge.numCornerVertices=4;
    edge.shadowCastingMode=ShadowCastingMode.Off;
    edge.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Starfall/Materials/Glyphs.mat");
    var combat=player.AddComponent<HunterCombat>();
    combat.animator=animator;
    combat.edge=edge;
    PrefabUtility.SaveAsPrefabAsset(player,root+"Hunter.prefab");

    var dummy = new GameObject("Training dummy");
    SceneManager.MoveGameObjectToScene(dummy,preview);
    var feedback=dummy.AddComponent<HunterDummy>();
    var col=dummy.AddComponent<CapsuleCollider>();
    col.center=Vector3.up*.865f;
    col.radius=.32f;
    col.height=1.73f;
    feedback.post=new GameObject("Pivot").transform;
    feedback.post.SetParent(dummy.transform,false);
    void Cylinder(string name,Transform parent,Vector3 pos,Vector3 scale,string mat,bool face=false)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name=name;
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=pos;
        obj.transform.localScale=scale;
        if(face) obj.transform.localRotation=Quaternion.Euler(90,0,0);
        obj.GetComponent<Renderer>().sharedMaterial=mats[mat];
    }
    Cylinder("Foot",dummy.transform,Vector3.up*.06f,new Vector3(.92f,.06f,.92f),"Steel");
    Cylinder("Rim",dummy.transform,Vector3.up*.123f,new Vector3(.78f,.01f,.78f),"Copper");
    Cylinder("Pillar",feedback.post,Vector3.up*.88f,new Vector3(.28f,.81f,.28f),"Hide");
    for (int i=0;i<4;i++)
    {
        Cylinder("Band",feedback.post,Vector3.up*(.31f+i*.445f),new Vector3(.31f,.037f,.31f),"Copper");
        float size=.92f-i*.221f;
        Cylinder("Ring",feedback.post,new Vector3(0,1.135f,-.11f-.03f*i),new Vector3(size,.075f,size),
            new[]{"Copper","Ink","Copper","Hide"}[i],true);
    }
    var lamp=new GameObject("Contact").transform;
    lamp.SetParent(feedback.post,false);
    lamp.localPosition=new Vector3(0,1.13f,-.55f);
    feedback.flash=lamp.gameObject.AddComponent<Light>();
    feedback.flash.type=LightType.Point;
    feedback.flash.range=2.6f;
    feedback.flash.intensity=0;
    feedback.flash.color=new Color(1,.46f,.13f);
    PrefabUtility.SaveAsPrefabAsset(dummy,root+"Dummy.prefab");
}
finally { EditorSceneManager.ClosePreviewScene(preview); }
AssetDatabase.SaveAssets();
new { states=machine.states.Length, assets=mats.Count, avatar=fbx.GetComponent<Animator>().avatar.name }
