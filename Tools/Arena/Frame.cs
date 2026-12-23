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
return $"saved cam={cam.position}";
