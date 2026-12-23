// In Play Mode: unity command --timeout 120 'script eval' --file Tools/Starfall/Movie.cs --timeout 110
using UnityEngine;
using UnityEditor.Media;
using Starfall;

var demo = UnityEngine.Object.FindFirstObjectByType<StarfallDemo>();
if (!Application.isPlaying || !demo) throw new System.InvalidOperationException("Play the sample first.");
var spell = demo.spell;
var cam = spell.view;
var previous = cam.targetTexture;
var active = RenderTexture.active;
const int w = 1280, h = 720, fps = 30;
var rt = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
var frame = new Texture2D(w,h,TextureFormat.RGBA32,false);
var video = new VideoTrackAttributes {
    width = w, height = h, frameRate = new MediaRational(fps,1),
    bitRateMode = UnityEditor.VideoBitrateMode.High
};
int count = Mathf.CeilToInt(spell.Duration*fps);
try
{
    cam.targetTexture = rt;
    using (var encoder = new MediaEncoder("Tools/Starfall/Starfall.mp4",video))
    {
        for (int i = 0; i < count; ++i)
        {
            float t = (float)i/fps;
            demo.Frame(t);
            spell.Sample(t);
            cam.Render();
            RenderTexture.active = rt;
            frame.ReadPixels(new Rect(0,0,w,h),0,0,false);
            frame.Apply(false);
            if (!encoder.AddFrame(frame)) throw new System.Exception("Failed to encode frame "+i);
        }
    }
}
finally
{
    cam.targetTexture = previous;
    RenderTexture.active = active;
    RenderTexture.ReleaseTemporary(rt);
    UnityEngine.Object.Destroy(frame);
    demo.Frame(spell.Elapsed);
    spell.Sample(spell.Elapsed);
}
count
