using UnityEngine;

public sealed class HunterDummy : MonoBehaviour
{
    public Transform post;
    public Light flash;
    public int Hits { get; private set; }
    float elapsed = 1;
    float force;
    Vector3 axis;

    public void Hit(Vector3 forward, bool heavy)
    {
        Hits++;
        elapsed = 0;
        force = heavy ? 1.6f : 1;
        axis = Vector3.Cross(Vector3.up,forward);
    }

    void Update()
    {
        if (elapsed >= .65f) return;
        elapsed += Time.deltaTime;
        float angle = 24*force*Mathf.Sin(elapsed*26)*Mathf.Exp(-elapsed*8);
        post.localRotation = elapsed >= .65f ? Quaternion.identity : Quaternion.AngleAxis(angle,axis);
        flash.intensity = 9*force*Mathf.Max(0,1-elapsed*7);
    }
}
