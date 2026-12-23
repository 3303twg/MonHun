// In Play Mode: unity command 'script eval' --file Tools/Starfall/CheckAir.cs
using UnityEngine;
using Starfall;
using System.Collections.Generic;

var demo = UnityEngine.Object.FindFirstObjectByType<StarfallDemo>();
if (!Application.isPlaying || !demo) throw new System.InvalidOperationException("Play Starfall first.");
var spell = demo.spell;
var cam = spell.view;
var previous = cam.targetTexture;
var active = RenderTexture.active;
float strength = spell.airRippleStrength;
const int w = 960, h = 540;
var rt = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
var image = new Texture2D(w,h,TextureFormat.RGBA32,false);
var samples = new List<object>();
Color32[] Capture(float amount)
{
    spell.airRippleStrength = amount;
    cam.Render();
    RenderTexture.active = rt;
    image.ReadPixels(new Rect(0,0,w,h),0,0,false);
    return image.GetPixels32();
}
try
{
    cam.targetTexture = rt;
    foreach (float age in new[]{-.12f,.17f,.34f,.64f,1.05f})
    {
        float t = spell.ImpactTime+age;
        demo.Frame(t);
        spell.Sample(t);
        var off = Capture(0);
        var on = Capture(strength);
        int changed = 0, corners = 0;
        for (int i=0; i<off.Length; i++)
        {
            int delta = Mathf.Abs(off[i].r-on[i].r)+Mathf.Abs(off[i].g-on[i].g)+Mathf.Abs(off[i].b-on[i].b);
            if (delta < 12) continue;
            changed++;
            if ((i%w<32 || i%w>=w-32) && (i/w<32 || i/w>=h-32)) corners++;
        }
        samples.Add(new { age, changed, corners });
    }
}
finally
{
    spell.airRippleStrength = strength;
    cam.targetTexture = previous;
    RenderTexture.active = active;
    RenderTexture.ReleaseTemporary(rt);
    UnityEngine.Object.Destroy(image);
    demo.Frame(spell.Elapsed);
    spell.Sample(spell.Elapsed);
}
new { strength, samples }
