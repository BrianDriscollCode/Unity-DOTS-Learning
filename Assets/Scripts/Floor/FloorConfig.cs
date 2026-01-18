using Unity.Entities;
using Unity.Mathematics;

public struct FloorConfig : IComponentData
{

    public Entity FloorEntity;

    public float3 Center;
    public float3 Extents;

    public float4x4 LocalToWorld;
}
