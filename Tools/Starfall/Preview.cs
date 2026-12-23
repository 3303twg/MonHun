// With the sample in Play Mode: unity command 'script eval' --file Tools/Starfall/Preview.cs
using UnityEngine;
using System.Linq;
using Starfall;

var demo = UnityEngine.Object.FindFirstObjectByType<StarfallDemo>();
if (!Application.isPlaying || !demo || !demo.spell.Playing)
    throw new System.InvalidOperationException("Play the Starfall scene first.");
var spell = demo.spell;
var cam = spell.view;
var previous = cam.targetTexture;
var active = RenderTexture.active;
const int w = 832, h = 468;
var rt = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
var frames = new Texture2D(w*2,h*2,TextureFormat.RGB24,false);
var times = new[]{1.54f,spell.ImpactTime-.31f,spell.ImpactTime+.34f,spell.ImpactTime+.88f};
try
{
    cam.targetTexture = rt;
    for (int i = 0; i < times.Length; i++)
    {
        demo.Frame(times[i]);
        spell.Sample(times[i]);
        bool flying = spell.meteor.gameObject.activeSelf;
        bool fragments = spell.debris.Any(d => d.gameObject.activeSelf);
        if (!spell.zodiac.enabled || flying != (i == 1) || fragments != (i >= 2) ||
            spell.warning.enabled != (i == 1) || spell.wave.enabled != (i >= 2) || spell.fissures.enabled != (i >= 2) ||
            spell.sprites.sharedMesh.vertexCount < 100)
            throw new System.Exception("Invalid VFX phase: "+i);
        cam.Render();
        RenderTexture.active = rt;
        frames.ReadPixels(new Rect(0,0,w,h),w*(i%2),h*(1-i/2),false);
    }
    spell.Sample(spell.Duration-.01f);
    if (spell.sprites.sharedMesh.vertexCount != 0 || spell.zodiac.enabled || spell.fissures.enabled ||
        spell.warning.enabled || spell.wave.enabled)
        throw new System.Exception("Residual effects at end of cast.");
    frames.Apply();
    System.IO.File.WriteAllBytes("Tools/Starfall/Preview.png",frames.EncodeToPNG());
}
finally
{
    cam.targetTexture = previous;
    RenderTexture.active = active;
    RenderTexture.ReleaseTemporary(rt);
    UnityEngine.Object.Destroy(frames);
    demo.Frame(spell.Elapsed);
    spell.Sample(spell.Elapsed);
}
new { spell.Playing, spell.Elapsed, spell.loop, spell.ImpactTime, spell.Duration }
