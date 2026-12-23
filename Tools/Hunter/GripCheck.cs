// Run in Arena Play Mode to measure the imported Humanoid poses between baked frames.
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

var c=UnityEngine.Object.FindFirstObjectByType<HunterCombat>();
if (!Application.isPlaying || !c) throw new System.Exception("Play Arena first.");
var a=c.animator;
var l=a.GetBoneTransform(HumanBodyBones.LeftHand);
var r=a.GetBoneTransform(HumanBodyBones.RightHand);
var shoulder=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
var hips=a.GetBoneTransform(HumanBodyBones.Hips);
var blade=c.edge.transform.parent;
var results=new List<string>();
try
{
    foreach(var clip in a.runtimeAnimatorController.animationClips.Where(x=>x.name!="Roll"))
    {
        float max=0, sum=0, length=0, jump=0, low=10;
        float yaw=0, spin=0, worst=0, impact=0, gripGap=0;
        var (first,last,advance,hit)=clip.name switch {
            "Slash"=>(7,15,.36f,13),"Sweep"=>(4,12,.27f,10),
            "Finisher"=>(24,33,.54f,31),"Cleave"=>(16,25,.54f,23),_=>(0,1,0f,-10)};
        int count=Mathf.RoundToInt(clip.length*60);
        var previous=Vector3.zero;
        var path=new Vector3[count+1];
        var axes=new Vector3[count+1];
        var edges=new Vector3[count+1];
        for(int i=0;i<=count;i++)
        {
            a.Play(clip.name,0,(float)i/count);
            a.Update(0);
            c.AlignGrip();
            float angle=hips.eulerAngles.y;
            if(i>0 && i<=44) spin+=Mathf.DeltaAngle(yaw,angle);
            yaw=angle;
            gripGap=Mathf.Max(gripGap,Vector3.Distance(blade.position,r.TransformPoint(Vector3.up*.072f)));
            axes[i]=-blade.up;
            edges[i]=-blade.forward;
            path[i]=blade.position+axes[i]*1.16f+c.transform.forward*Mathf.SmoothStep(0,advance,Mathf.InverseLerp(first,last,i*.5f));
            var handle=r.TransformPoint(new Vector3(-.19f,.072f,0));
            var err=Vector3.Distance(handle,l.TransformPoint(Vector3.up*.072f));
            max=Mathf.Max(max,err);
            sum+=err;
            length=Mathf.Max(length,Vector3.Distance(shoulder.position,handle-l.up*.072f));
            var tip=c.edge.transform.position-c.transform.position;
            if(i>0) jump=Mathf.Max(jump,(tip-previous).magnitude);
            previous=tip;
            low=Mathf.Min(low,tip.y);
        }
        for(int i=1;i<count;i++)
        {
            if(Mathf.Abs(i-2*hit)>4 && !(clip.name=="Finisher" && i>=10 && i<=34)) continue;
            float error=Vector3.Angle(edges[i],Vector3.ProjectOnPlane(path[i+1]-path[i-1],axes[i]));
            worst=Mathf.Max(worst,error);
            if(i==2*hit) impact=error;
        }
        results.Add($"{clip.name} grip mm L/R={max*1000:F2}/{gripGap*1000:F2} reach={length:F3} step={jump:F3} minTipY={low:F2} hip yaw={spin:F1} edge degrees hit/worst={impact:F1}/{worst:F1}");
    }
}
finally { a.Play(c.Motion,0,0); a.Update(0); }
results
