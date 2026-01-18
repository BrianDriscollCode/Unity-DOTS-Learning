using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Collections;
using Unity.Transforms;
using Unity.Rendering;

public class PhysicsCubeAuthoring : MonoBehaviour
{
    
}

public class PhysicsCubeBaker : Baker<PhysicsCubeAuthoring>
{
    public override void Bake(PhysicsCubeAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new PhysicsCube());

        AddComponent(entity, new PhysicsGravityFactor
        {
            Value = 1f
        });

        AddComponent<Simulate>(entity);
    }
}

public struct PhysicsCube : IComponentData
{

}
