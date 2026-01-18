using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class FloorConfigDataAuthoring : MonoBehaviour
{
    // Use inspector-friendly Unity types
    public GameObject floor;
    public Vector3 center;
    public Vector3 extents;
    // You can rely on transform.localToWorldMatrix instead of exposing this,
    // but exposed here if you need to set it manually in inspector:
    public Matrix4x4 localToWorld;
}
public struct FloorConfigData : IComponentData
{
    public Entity FloorEntity;
    public float3 Center;
    public float3 Extents;
    public float4x4 LocalToWorld;
}

public class FloorConfigBaker : Baker<FloorConfigDataAuthoring>
{
    public override void Bake(FloorConfigDataAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        // Convert inspector values (UnityEngine types) to blittable ECS types
        var center = new float3(authoring.center.x, authoring.center.y, authoring.center.z);
        var extents = new float3(authoring.extents.x, authoring.extents.y, authoring.extents.z);

        // Prefer using the GameObject's transform for matrix; fall back to inspector value.
        Matrix4x4 m = authoring.floor != null ? authoring.floor.transform.localToWorldMatrix : authoring.localToWorld;
        var localToWorld = new float4x4(
            new float4(m.m00, m.m01, m.m02, m.m03),
            new float4(m.m10, m.m11, m.m12, m.m13),
            new float4(m.m20, m.m21, m.m22, m.m23),
            new float4(m.m30, m.m31, m.m32, m.m33)
        );

        AddComponent(entity, new FloorConfigData
        {
            FloorEntity = authoring.floor != null ? GetEntity(authoring.floor, TransformUsageFlags.Dynamic) : Entity.Null,
            Center = center,
            Extents = extents,
            LocalToWorld = localToWorld
        });
    }
}
