AssetDatabase.ImportAsset("Assets/Arena/Arena.fbx", ImportAssetOptions.ForceUpdate);
var meshes = AssetDatabase.LoadAllAssetsAtPath("Assets/Arena/Arena.fbx").OfType<Mesh>().ToDictionary(m => m.name);
foreach (var name in meshes.Keys)
{
    var go = GameObject.Find("Astral arena/" + name);
    if (!go) continue;
    go.GetComponent<MeshFilter>().sharedMesh = meshes[name];
    var col = go.GetComponent<MeshCollider>();
    if (col) col.sharedMesh = meshes[name];
}
RenderSettings.ambientLight = new Color(0.28f, 0.34f, 0.5f);
var sun = GameObject.Find("Astral arena/Moonlight").GetComponent<Light>();
sun.intensity = 1.55f;
var cam = Camera.main.transform;
cam.position = new Vector3(28f, 22f, -36f);
cam.LookAt(new Vector3(0f, 1.4f, 0f));
var scene = SceneView.lastActiveSceneView;
if (scene != null)
{
    scene.LookAt(new Vector3(0f, 2f, 0f), Quaternion.Euler(32f, 38f, 0f), 52f);
    scene.Repaint();
}
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
var ground = meshes["Ground"];
return $"groundY={ground.vertices.Min(v => v.y):F2}..{ground.vertices.Max(v => v.y):F2} meshes={meshes.Count}";
