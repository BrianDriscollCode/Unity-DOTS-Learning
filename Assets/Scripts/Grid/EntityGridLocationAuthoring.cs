using UnityEngine;
using Unity.Entities;

public struct EntityGridLocation : IComponentData
{
    public int row;
    public int col;
    public int index;
}

public class EntityGridLocationAuthoring : MonoBehaviour
{
    public int row;
    public int col;
    public int index;
}

public class EntityGridLocationBaker : Baker<EntityGridLocationAuthoring>
{
    public override void Bake(EntityGridLocationAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new EntityGridLocation
        {
            row = authoring.row,
            col = authoring.col,
            index = authoring.index
        });
    }
}


