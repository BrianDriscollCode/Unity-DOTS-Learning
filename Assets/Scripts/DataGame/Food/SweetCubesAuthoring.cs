using UnityEngine;
using Unity.Entities;

public class SweetCubeAuthoring : MonoBehaviour
{
    
}

public class SweetCubeBaker : Baker<SweetCubeAuthoring>
{
    public override void Bake(SweetCubeAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new SweetCube());
    }
}

public struct SweetCube : IComponentData
{

}
