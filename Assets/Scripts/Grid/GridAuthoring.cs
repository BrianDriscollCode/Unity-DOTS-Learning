using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

public struct Grid : IComponentData
{
    public Entity horizontalPlane;
    public Entity verticalPlane;
    public Entity floor;

    public int rows;
    public int columns;
}

public class GridAuthoring : MonoBehaviour
{
    public GameObject horizontalPlane;
    public GameObject verticalPlane;
    public GameObject floor;

    public int rows;
    public int columns;
}

public class GridBaker : Baker<GridAuthoring>
{
    public override void Bake(GridAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);

        AddComponent(entity, new Grid
        {
            horizontalPlane = GetEntity(authoring.horizontalPlane, TransformUsageFlags.None),
            verticalPlane = GetEntity(authoring.verticalPlane ,TransformUsageFlags.None),
            floor = GetEntity(authoring.floor, TransformUsageFlags.None),
            rows = authoring.rows,
            columns = authoring.columns
        });
    }
}

