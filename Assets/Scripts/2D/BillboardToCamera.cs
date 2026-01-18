using UnityEngine;

[ExecuteAlways]
public class BillboardMatchCamera : MonoBehaviour
{
    public Camera targetCamera;
    public bool flip180Y = false;   // toggle if sprite faces backwards

    void LateUpdate()
    {
        if (!targetCamera) targetCamera = Camera.main;
        if (!targetCamera) return;

        var rot = targetCamera.transform.rotation;

        if (flip180Y)
            rot *= Quaternion.Euler(0f, 180f, 0f);

        transform.rotation = rot;
    }
}
