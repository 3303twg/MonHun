using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Starfall
{
    // Rebuild one billboard batch from spell time so repeat casts have no stale trails.
    internal sealed class StarfallParticles
    {
        readonly Mesh mesh = new Mesh { name = "Starfall sprites", hideFlags = HideFlags.DontSave };
        readonly List<Vector3> vertices = new(4096);
        readonly List<Vector4> uv = new(4096);
        readonly List<Color> colors = new(4096);
        readonly List<int> triangles = new(6144);
        readonly MeshFilter filter;
        Vector3 right, up;
        Matrix4x4 toLocal;
        static readonly Color Ice = new(.055f, .64f, 1.6f);
        static readonly Color Gold = new(1, .46f, .095f);
        static readonly Color Ember = new(1, .072f, .006f);

        public StarfallParticles(MeshFilter target)
        {
            filter = target;
            mesh.MarkDynamic();
            target.sharedMesh = mesh;
        }

        public void Dispose()
        {
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }

        public void Begin(Transform view)
        {
            vertices.Clear();
            triangles.Clear();
            colors.Clear();
            uv.Clear();
            toLocal = filter.transform.worldToLocalMatrix;
            right = view.right;
            up = view.up;
        }

        public void End()
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
        }

        void Sprite(Vector3 pos, float w, float h, Color tint, int brush = 0, float phase = 0, float angle = 0)
        {
            if (w <= 0 || h <= 0) return;
            Vector3 x = (right * Cos(angle) + up * Sin(angle)) * w;
            Vector3 y = (up * Cos(angle) - right * Sin(angle)) * h;
            int i = vertices.Count;
            vertices.Add(toLocal.MultiplyPoint3x4(pos-x-y));
            vertices.Add(toLocal.MultiplyPoint3x4(pos+x-y));
            vertices.Add(toLocal.MultiplyPoint3x4(pos+x+y));
            vertices.Add(toLocal.MultiplyPoint3x4(pos-x+y));
            uv.Add(new Vector4(-1,-1,brush,phase));
            uv.Add(new Vector4(1,-1,brush,phase));
            uv.Add(new Vector4(1,1,brush,phase));
            uv.Add(new Vector4(-1,1,brush,phase));
            for (int k = 0; k < 4; k++) colors.Add(tint);
            triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
            triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
        }

        static Vector3 Radial(float a) => new(Cos(a), 0, Sin(a));
        static float Seed(int i) => Repeat(Sin(78.233f*i+5.1f)*13758.54f, 1);

        public void Cast(Vector3 origin, float t, float power, float radius)
        {
            if (power <= 0) return;
            Sprite(origin+Vector3.up*.65f, 3.6f, 2.5f, Ice*(.21f*power));
            for (int i = 0; i < 152; ++i)
            {
                float seed = Seed(i);
                float u = Repeat(Seed(i+160)+t*(.48f+.53f*seed), 1);
                Vector3 pos = origin + Radial(2.4f*i+t*(1+seed)+u) * ((.7f+seed*1.6f-u*.41f)*radius)
                            + Vector3.up*(.065f+u*u*(1.55f+seed*1.8f));
                Color tint = (i%3 == 0 ? Gold : Ice) * (power*Sin(PI*u));
                Sprite(pos, .023f, .055f+u*.1f, tint*6);
                if (i%9 == 0) Sprite(pos, .19f, .22f, tint*3, 1);
            }
            for (int i = 0; i < 12; ++i)
            {
                Vector3 pos = origin+Radial(i*PI/6-t*.55f)*(2.34f*radius);
                Sprite(pos+Vector3.up*.09f, .41f, .52f, Ice*(power*2.3f), 1);
                Sprite(pos+Vector3.up*.52f, .089f, 1.65f, Ice*(power*.68f));
            }
        }

        public void Telegraph(Vector3 origin, float countdown, float radius, float gain)
        {
            Color red = new Color(1,.012f,.004f)*gain;
            float pulse = Pow(.5f+.5f*Cos(2*PI*(2*countdown+3*countdown*countdown)),3);
            Vector3 core = origin+Vector3.up*.08f;
            Sprite(core, 1.15f, .78f, red*(1+countdown));
            Sprite(core, .083f, 1.4f+countdown*2, red*(1.4f+pulse*2));
            Sprite(core, .8f, .64f, Gold*(gain*(1+2*pulse)), 1);
            for (int i=0; i<8; i++)
            {
                Vector3 p = core+Radial(i*PI/4)*radius;
                Sprite(p, .5f, .47f, red*(.55f+pulse));
                Sprite(p, .045f, .5f+pulse*.9f, red*1.7f);
            }
            for (int i=0; i<68; i++)
            {
                float u = Repeat(Seed(i)+countdown*(1.3f+Seed(i+49)),1);
                Vector3 p = core+Radial(i*2.4f)*(radius*(1-.15f*u))
                          + Vector3.up*(u*(.26f+.64f*Seed(i+72)));
                Sprite(p,.026f,.07f+u*.09f,Color.Lerp(red,Gold*gain,countdown*.45f)*Sin(PI*u)*4);
            }
        }

        public void Fall(Vector3 center, Vector3 back, float t, float scale)
        {
            if (scale <= 0) return;
            float tilt = -Atan2(Vector3.Dot(back, right), Vector3.Dot(back, up));
            for (int i = 0; i < 32; ++i)
            {
                float u = Repeat(Seed(i)+t*.83f, 1);
                Vector3 p = center+(back*(1+u*5.7f)+Radial(i*2.4f)*(.3f+.54f*u))*scale;
                float size = (.55f+u)*scale;
                Sprite(p, size, size, new Color(.09f,.056f,.065f,.56f*(1-u)), 3, t+i);
            }
            Sprite(center, 3.65f*scale, 3.65f*scale, Ember*.83f);
            for (int i = 0; i < 24; ++i)
            {
                float u = Repeat(Seed(i+32)+t*1.55f, 1);
                Vector3 p = center+(back*(.4f+u*4.45f)+Radial(i*2.4f)*(.76f-.3f*u))*scale;
                float w = (.84f-.52f*u)*scale;
                Color heat = Color.Lerp(new Color(1,.72f,.37f), Ember, u);
                Sprite(p, w, 1.55f*scale, heat*(1.52f*(1-u)), 2, t*6+i, tilt);
            }
            for (int i = 0; i < 112; ++i)
            {
                float u = Repeat(Seed(i+70)+t*(.6f+Seed(i)), 1);
                Vector3 p = center+(back*(u*6.1f)+Radial(i*2.4f)*(.9f+u*Seed(i)*1.65f))*scale;
                Sprite(p, .026f, .13f+Seed(i)*.28f, Gold*(5*(1-u)), 0, 0, tilt);
            }
        }

        // Lift embers and sheets of fire off the ground as the pressure front passes.
        public void FireFront(Vector3 origin, float age, float radius)
        {
            if (age <= 0 || age >= 1.55f) return;
            float force = SmoothStep(0,1,age/.18f)*(1-SmoothStep(0,1,(age-.41f)/1.14f));
            for (int i=0; i<84; i++)
            {
                float seed = Seed(i+20);
                Vector3 dir = Radial(i*2*PI/84);
                float height = (.34f+seed*seed*1.39f)*force;
                Vector3 pos = origin+dir*(radius*(.8f+.18f*Seed(i)));
                float tilt = -Vector3.Dot(dir,right)*.83f;
                Sprite(pos+Vector3.up*.21f,.54f,height,
                       new Color(1.85f,.64f,.13f)*force,2,age*4+i,tilt);
                if (i%3 == 0)
                {
                    Vector3 plume = origin+dir*(radius*1.03f)+Vector3.up*(height*.22f);
                    float w = .46f+age*.49f;
                    Sprite(plume,w,w*.71f,new Color(.29f,.129f,.077f,.48f*force),3,i+age*2);
                }
                float u = Repeat(Seed(i+190)+age*1.44f,1);
                Vector3 spark = pos+dir*(u*.85f)+Vector3.up*(4*u*(1-u)*(.3f+seed));
                Sprite(spark, .034f, .15f, Gold*(force*(1-u)*7),0,0,tilt);
            }
        }

        public void Burst(Vector3 origin, float t)
        {
            if (t < 0 || t > 3.2f) return;
            Vector3 p = origin+Vector3.up*.39f;
            for (int i = 0; i < 52; ++i)
            {
                float seed = Seed(i);
                float u = Clamp01(t/(1.48f+1.63f*seed));
                float size = .24f+Sqrt(u)*1.68f;
                Vector3 pos = p + Radial(i*2.4f)*(1-Exp(-t*3))*(.36f+seed*1.96f)
                            + Vector3.up*(t*(.67f+Seed(i+22)*1.13f));
                Color smoke = Color.Lerp(new Color(.33f,.058f,.008f), new Color(.046f,.042f,.071f), Clamp01(t-.36f));
                smoke.a = Sin(PI*u)*.84f;
                Sprite(pos, size, size, smoke, 3, i+t*.53f);
            }
            float flash = Exp(-t*7.8f);
            Sprite(p, 8, 6, Gold*(flash*6));
            Sprite(p, 11, .31f, Gold*(flash*12));
            Sprite(p, 6, 4, Ember*(2.9f*Exp(-t*2.7f)));
            for (int i = 0; i < 46; ++i)
            {
                float s = Seed(i);
                float u = t/(.6f+Seed(i+11)*.85f);
                if (u >= 1) continue;
                float push = 1-Exp(-u*6);
                Vector3 pos = p+Radial(i*2.4f)*((.26f+s*1.89f)*push)
                            + Vector3.up*((1-s)*push*(1.05f+2*u));
                float size = (.37f+push*1.14f)*(1-u*.67f);
                Color heat = Color.Lerp(new Color(1,.66f,.16f), Ember, s);
                Sprite(pos, size, size*(1.15f+u), heat*(1.58f*(1-u)*(1-u)), 2, i+t*3.4f);
            }
            for (int i = 0; i < 250; ++i)
            {
                float s = Seed(i);
                float life = .54f+Seed(i+130)*1.7f;
                if (t > life) continue;
                Vector3 v = Radial(i*2.4f)*(1.3f+s*7.5f)+Vector3.up*(2+Seed(i+17)*10);
                Vector3 pos = p+v*(Log(1+t*1.9f)/1.9f)-Vector3.up*(3.6f*t*t);
                if (pos.y < origin.y) continue;
                Vector3 dir = v/(1+t*1.9f)-Vector3.up*(7.2f*t);
                float angle = -Atan2(Vector3.Dot(dir, right), Vector3.Dot(dir, up));
                Color tint = Color.Lerp(Gold, Ember, t/life)*(8*(1-t/life));
                Sprite(pos, .027f, .049f+dir.magnitude*.046f, tint, 0, 0, angle);
                if (i%4 == 0) Sprite(pos, .22f, .24f, tint*.37f, 1);
            }
        }
    }
}
