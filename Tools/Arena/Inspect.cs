int Count(Mesh mesh, float x, float z, float radius, float yMin, float yMax)
{
    int n = 0;
    foreach (var v in mesh.vertices)
    {
        var dx = v.x - x;
        var dz = v.z - z;
        if (dx * dx + dz * dz <= radius * radius && v.y >= yMin && v.y <= yMax) n++;
    }
    return n;
}
var slate = GameObject.Find("Astral arena/Slate").GetComponent<MeshFilter>().sharedMesh;
var basalt = GameObject.Find("Astral arena/Basalt").GetComponent<MeshFilter>().sharedMesh;
var ground = GameObject.Find("Astral arena/Ground").GetComponent<MeshFilter>().sharedMesh;
return $"slateGate={Count(slate, 0, -25f, 4f, 1.5f, 1.7f)} basaltGate={Count(basalt, 0, -25f, 4f, 1.4f, 1.8f)} groundGate={Count(ground, 0, -25f, 4f, 1.4f, 1.6f)} slateTerrace={Count(slate, 0, -30f, 3f, 1.5f, 1.7f)} slateArena={Count(slate, 0, -18f, 3f, -0.05f, 0.05f)}";
