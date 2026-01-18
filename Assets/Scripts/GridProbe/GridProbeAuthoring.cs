using UnityEngine;
using Unity.Mathematics;
using Unity.Entities;

public class GridProbeAuthoring : MonoBehaviour
{
    public float3 Position;
}

public struct GridProbe : IComponentData
{
    public float3 Position;
}

public class GridProbBaker : Baker<GridProbeAuthoring>
{
    public override void Bake(GridProbeAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new GridProbe
        {
            Position = authoring.Position
        });
    }
}


