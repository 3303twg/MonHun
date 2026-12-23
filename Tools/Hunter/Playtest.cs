// Run in a freshly started Arena Play Mode. Drives a temporary Unity input device, not the OS keyboard.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor.Media;

var player=UnityEngine.Object.FindFirstObjectByType<HunterCombat>();
var dummy=UnityEngine.Object.FindFirstObjectByType<HunterDummy>();
var cam=Camera.main;
var view=cam.GetComponent<ArenaView>();
if (!Application.isPlaying || !player || !dummy || cam.targetTexture)
    throw new InvalidOperationException("Start Arena in Play Mode first.");
const int w=960,h=540;
var video=new MediaEncoder("Tools/Hunter/Hunter.mp4",new VideoTrackAttributes{
    width=w,height=h,frameRate=new MediaRational(30,1),bitRateMode=UnityEditor.VideoBitrateMode.High});
var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
var frame=new Texture2D(w,h,TextureFormat.RGBA32,false);
var keyboard=InputSystem.AddDevice<Keyboard>();
var previousRate=Time.captureFramerate;
var states=new List<string>();
var seen=new HashSet<string>();
var oldDistance=view.distance;
var oldYaw=view.yaw;
var oldPitch=view.pitch;
var oldHeight=view.followHeight;
float distance=0;
var left=player.animator.GetBoneTransform(HumanBodyBones.LeftHand);
var right=player.animator.GetBoneTransform(HumanBodyBones.RightHand);
float gap=0;
int hitStart=dummy.Hits;
var combo=new List<string>();
Vector3 rollStart=Vector3.zero;
string prior="";
int i=0;
Action update=null;
Action finish=()=>{
    InputSystem.onAfterUpdate-=update;
    InputSystem.RemoveDevice(keyboard);
    if(cam) cam.targetTexture=null;
    if(view)
    {
        view.distance=oldDistance;
        view.yaw=oldYaw;
        view.pitch=oldPitch;
        view.followHeight=oldHeight;
    }
    Time.captureFramerate=previousRate;
    video.Dispose();
    RenderTexture.ReleaseTemporary(rt);
    UnityEngine.Object.Destroy(frame);
};
update=()=>{
    if(InputState.currentUpdateType!=InputUpdateType.Dynamic) return;
    try
    {
        if(!player || !cam){finish();return;}
        if(i>0)
        {
            var prev=RenderTexture.active;
            RenderTexture.active=rt;
            frame.ReadPixels(new Rect(0,0,w,h),0,0,false);
            RenderTexture.active=prev;
            frame.Apply(false);
            if(!video.AddFrame(frame)) throw new Exception("Could not encode Hunter movie");
        }
        if(player.Attacking)
            gap=Mathf.Max(gap,Vector3.Distance(left.TransformPoint(Vector3.up*.072f),
                right.TransformPoint(new Vector3(-.19f,.072f,0))));
        if(prior!=player.Motion)
        {
            if(player.Attacking && i<168) combo.Add(player.Motion);
            if(player.Motion=="Roll") rollStart=player.transform.position;
            if(prior=="Roll") distance=Vector3.Distance(rollStart,player.transform.position);
            prior=player.Motion;
            states.Add($"{i}: {prior} {player.transform.position:F2}");
            seen.Add(prior);
        }
        if(i>=358)
        {
            finish();
            int hits=dummy.Hits-hitStart;
            bool pass=seen.Count==9 && hits==5 && Mathf.Abs(distance-player.rollDistance)<.1f &&
                string.Join(",",combo)=="Slash,Sweep,Finisher" && gap<.002f;
            Debug.Log($"Hunter input test: passed={pass}, hits={hits}, grip={gap*1000:F2}mm, roll={distance:F2}, states={string.Join("; ",states)}");
            return;
        }
        // Front portrait, approach, 3-hit chain, heavy, thrust and lateral dodge.
        view.yaw=155*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,43,i)));
        view.yaw-=66*Mathf.SmoothStep(0,1,Mathf.InverseLerp(52,80,i));
        view.yaw+=66*Mathf.SmoothStep(0,1,Mathf.InverseLerp(202,248,i));
        view.distance=i<32?3.36f:4.34f;
        view.pitch=10;
        view.followHeight=i>=52 && i<203 ? 1.31f : 1.02f;
        KeyboardState input = i switch {
            >=44 and <52 => new KeyboardState(Key.W),
            57 or 62 or 67 => new KeyboardState(Key.J),
            168 => new KeyboardState(Key.K),
            225 => new KeyboardState(Key.E),
            264 => new KeyboardState(Key.D,Key.Space),
            >=295 and <316 => new KeyboardState(Key.W,Key.LeftShift),
            316 => new KeyboardState(Key.A,Key.Space),
            _ => new KeyboardState()
        };
        // Editor focus routes queued keyboard events away from an unfocused Game view.
        InputState.Change(keyboard,input,InputUpdateType.Dynamic);
        keyboard.MakeCurrent();
        i++;
    }
    catch(Exception ex){finish();Debug.LogException(ex);}
};
Time.captureFramerate=30;
cam.targetTexture=rt;
InputSystem.onAfterUpdate+=update;
"Recording 358 simulated frames"
