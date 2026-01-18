using UnityEngine;

public class Billboard : MonoBehaviour
{
    Camera cam;

    void Awake()
    {
        cam = Camera.main;
    }

    void LateUpdate()
    {
        if (!cam) return;

        Vector3 camPos = cam.transform.position;
        Vector3 dir = transform.position - camPos;
        dir.y = 0f; // prevent tilt

        if (dir.sqrMagnitude < 0.0001f) return;

        transform.rotation = Quaternion.LookRotation(dir);
    }
}
