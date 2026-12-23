// Add Cast / CastHold states to the existing Hunter controller after clip import.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

var clips = AssetDatabase.LoadAllAssetsAtPath("Assets/Hunter/Kestrel.fbx").OfType<AnimationClip>()
    .Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
if (!clips.ContainsKey("Cast") || !clips.ContainsKey("CastHold"))
    throw new InvalidOperationException("Cast clips are missing: " + string.Join(",", clips.Keys));
if (!clips["Cast"].humanMotion || !clips["CastHold"].humanMotion)
    throw new InvalidOperationException("Cast clips are not humanoid.");

var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Hunter/Hunter.controller");
var machine = controller.layers[0].stateMachine;
AnimatorState Ensure(string name, Vector3 pos)
{
    var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
    if (!state) state = machine.AddState(name, pos);
    state.motion = clips[name];
    state.speed = 1f;
    return state;
}
Ensure("Cast", new Vector3(310, 326, 0));
Ensure("CastHold", new Vector3(545, 326, 0));
EditorUtility.SetDirty(controller);
AssetDatabase.SaveAssets();
return string.Join(", ", machine.states.Select(s => s.state.name + "=" + (s.state.motion ? s.state.motion.name : "none")));
