using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Starfall
{
    // Only the sample owns the camera and keyboard. The spell prefab can run independently.
    [DefaultExecutionOrder(-100)]
    public sealed class StarfallDemo : MonoBehaviour
    {
        public StarfallSpell spell;
        public Transform player;

        void Update()
        {
            if (Keyboard.current?.spaceKey.wasPressedThisFrame == true) spell.Play();
        }

        void LateUpdate() => Frame(spell.Elapsed);

        public void Frame(float t)
        {
            float hit = t-spell.ImpactTime;
            float pull = SmoothStep(0, 1, InverseLerp(spell.chargeSeconds-.97f, spell.ImpactTime-1.03f, t));
            float reset = SmoothStep(0, 1, InverseLerp(1.77f, 3.45f, hit));
            float wide = pull*(1-reset);
            float impact = SmoothStep(0, 1, InverseLerp(-.24f, .67f, hit));
            Vector3 from = spell.caster.position, to = spell.target.position;
            Vector3 close = from+new Vector3(-.84f, 4.65f, -5.78f);
            Vector3 mid = (from+to)*.5f;
            Vector3 pos = Vector3.Lerp(close, mid+new Vector3(.46f, 6.1f, -10.5f), wide);
            Vector3 aim = Vector3.Lerp(from+Vector3.up*.39f, mid+new Vector3(.43f, 1.88f, 0), wide);
            pos += wide*impact*new Vector3(.89f, 1.24f, -.3f);
            aim += wide*impact*new Vector3(1.15f, -1.41f, 0);
            float shake = hit >= 0 ? .158f*Exp(-hit*6.4f) : 0;
            aim += new Vector3(Sin(118*t), Cos(84*t), 0)*shake;
            Camera cam = spell.view;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(aim-pos));
            cam.fieldOfView = Lerp(43, 45+2*impact, wide)+Max(0, 1.5f-cam.aspect)*32;
            float hover = SmoothStep(0, 1, InverseLerp(.37f, 1.96f, t))*(1-SmoothStep(0, 1, InverseLerp(-.24f, .55f, hit)));
            player.localPosition = Vector3.up*(hover*(.4f+.073f*Sin(t*4)));
            player.localRotation = Quaternion.Euler(0, -28-17*hover, 4*hover);
        }
    }
}
