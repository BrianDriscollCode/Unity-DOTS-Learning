using UnityEngine;

using UnityEngine;

[ExecuteAlways]
public class CameraFollowPlayer : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(-7f, 8.52f, -4.57f);

    void LateUpdate()
    {
        if (!target) return;
        transform.position = target.position + offset;
    }
}