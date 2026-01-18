using Unity.Entities;
using UnityEngine;

public struct GridNotSpawned : IComponentData
{

}

public class GridNotSpawnedAuthoring : MonoBehaviour
{

}

public class GridNotSpawnedBaker : Baker<GridNotSpawnedAuthoring>
{
    public override void Bake(GridNotSpawnedAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);

        AddComponent(entity, new GridNotSpawned());
    }
}