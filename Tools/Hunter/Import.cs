// unity command 'script eval' --file Tools/Hunter/Import.cs
using Newtonsoft.Json.Linq;
using System.Linq;
using UnityEditor;
using UnityEngine;

const string path = "Assets/Hunter/Kestrel.fbx";
AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
var importer = (ModelImporter)AssetImporter.GetAtPath(path);
importer.animationType = ModelImporterAnimationType.Human;
importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
importer.importAnimation = true;
importer.animationCompression = ModelImporterAnimationCompression.Off;
var desc = importer.humanDescription;
desc.hasTranslationDoF = true;
var joints = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Transform>()
    .Select(t=>t.name).ToHashSet();
desc.human = HumanTrait.BoneName.Where(joints.Contains).Select(name=>new HumanBone {
    humanName=name, boneName=name, limit=new HumanLimit { useDefaultValues=true }
}).ToArray();
importer.humanDescription = desc;
var ranges = JObject.Parse(System.IO.File.ReadAllText("Tools/Hunter/clips.json"));
// Keep Sunspike's independent roll curve alongside the Humanoid muscle curves.
var mask = new AvatarMask();
mask.AddTransformPath(AssetDatabase.LoadAssetAtPath<GameObject>(path).transform,true);
importer.clipAnimations = ranges["clips"].Select(range => {
    var c = importer.defaultClipAnimations.Single();
    c.name = (string)range["name"];
    c.firstFrame = (int)range["first"];
    c.lastFrame = (int)range["last"];
    c.loopTime = c.loopPose = (bool)range["loop"];
    c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
    c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
    c.maskType = ClipAnimationMaskType.CreateFromThisModel;
    c.ConfigureClipFromMask(mask);
    return c;
}).ToArray();
UnityEngine.Object.DestroyImmediate(mask);
importer.SaveAndReimport();
var assets = AssetDatabase.LoadAllAssetsAtPath(path);
var avatar = assets.OfType<Avatar>().FirstOrDefault();
var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
new {avatar=avatar?.name, valid=avatar && avatar.isValid, human=avatar && avatar.isHuman,
     clips=assets.OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).Select(c=>new {c.name,c.length,c.humanMotion,
         blade=AnimationUtility.GetCurveBindings(c).Any(b=>b.path.EndsWith("Sunspike") && b.propertyName=="m_LocalRotation.w")}).ToArray(),
     skeleton=model.GetComponentsInChildren<Transform>().Select(x=>x.name).ToArray(),
     materials=assets.OfType<Material>().Select(m=>m.name).ToArray()}
