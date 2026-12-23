// Play Mode: render key poses, reporting body contacts and sword clearance in metres.
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

var c = UnityEngine.Object.FindFirstObjectByType<HunterCombat>();
if (!Application.isPlaying || !c) throw new System.Exception("Play Arena first.");
var a=c.animator;
var skin=c.GetComponentInChildren<SkinnedMeshRenderer>();
var weapon=c.edge.transform.parent;
var vertices=weapon.GetComponent<MeshFilter>().sharedMesh.vertices;
var targets=UnityEngine.Object.FindObjectsByType<HunterDummy>(FindObjectsSortMode.None)
    .SelectMany(t=>t.GetComponentsInChildren<Renderer>()).Where(r=>r.enabled).ToArray();
var origin=c.transform.position;
var cam=Camera.main;
var old=cam.targetTexture;
var active=RenderTexture.active;
var pos=cam.transform.position;
var rot=cam.transform.rotation;
var oldFov=cam.fieldOfView;
const int w=464,h=390;
var image=new Texture2D(w*4,h*3,TextureFormat.RGB24,false);
var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
var mesh=new Mesh();
// Multiple camera.Render calls share one engine frame; explicitly refresh skinning per pose.
var proxy=new GameObject("Baked pose");
proxy.transform.SetParent(skin.transform,false);
proxy.AddComponent<MeshFilter>().sharedMesh=mesh;
proxy.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
var measurements=new List<string>();
var poses=new (string,float)[]{("Idle",.14f),("Slash",8/34f),("Slash",13/34f),("Slash",19/34f),
    ("Sweep",4/31f),("Sweep",10/31f),("Sweep",17/31f),("Finisher",9/56f),
    ("Finisher",17/56f),("Finisher",26/56f),("Finisher",31/56f),("Finisher",33/56f)};
try
{
    foreach(var r in targets) r.enabled=false;
    skin.enabled=false;
    cam.targetTexture=rt;
    cam.fieldOfView=38;
    for(int i=0;i<poses.Length;i++)
    {
        var (name,time)=poses[i];
        a.Play(name,0,time);
        a.Update(0);
        c.AlignGrip();
        skin.BakeMesh(mesh);
        float floor=mesh.vertices.Min(v=>skin.transform.TransformPoint(v).y)-origin.y;
        var head=a.GetBoneTransform(HumanBodyBones.Head).position-origin;
        var tip=c.edge.transform.position-origin;
        float bladeLow=vertices.Min(v=>weapon.TransformPoint(v).y)-origin.y;
        measurements.Add($"{name} {time}: floor {floor:F2} head {head:F2} tip {tip:F2} blade low {bladeLow:F3}");
        var aim=origin+Vector3.up*(i==8 || i==9 || i==1 ? 1.55f : 1.06f)+c.transform.forward*.36f;
        Vector3 offset = i switch {
            0=>new Vector3(1.9f,.53f,3.21f),1 or 7 or 8 or 9=>new Vector3(4.43f,1.2f,3.43f),
            3 or 4=>new Vector3(-1.61f,.96f,4.67f),6=>new Vector3(1.61f,.96f,4.67f),
            _=>new Vector3(3.48f,1.02f,3.04f)};
        cam.transform.position=aim+c.transform.rotation*offset;
        cam.transform.LookAt(aim);
        cam.Render();
        RenderTexture.active=rt;
        image.ReadPixels(new Rect(0,0,w,h),i%4*w,(2-i/4)*h,false);
    }
    image.Apply();
    System.IO.File.WriteAllBytes("Tools/Hunter/Poses.png",image.EncodeToPNG());
}
finally
{
    foreach(var r in targets) r.enabled=true;
    proxy.SetActive(false);
    UnityEngine.Object.Destroy(proxy);
    skin.enabled=true;
    a.Play(c.Motion,0,0);
    a.Update(0);
    cam.targetTexture=old;
    cam.fieldOfView=oldFov;
    cam.transform.SetPositionAndRotation(pos,rot);
    RenderTexture.active=active;
    RenderTexture.ReleaseTemporary(rt);
    UnityEngine.Object.Destroy(image);
    UnityEngine.Object.Destroy(mesh);
}
measurements
