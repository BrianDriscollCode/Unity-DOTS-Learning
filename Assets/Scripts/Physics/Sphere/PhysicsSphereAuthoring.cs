using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Collections;
using Unity.Transforms;
using Unity.Rendering;


public class PhysicsSphereAuthoring : MonoBehaviour
{
    public Mesh mesh;
    public UnityEngine.Material material;
}

public class PhysicsSphereBaker : Baker<PhysicsSphereAuthoring>
{
    public override void Bake(PhysicsSphereAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        // Just add your custom component tag
        AddComponent(entity, new PhysicsSphere());

        AddComponent(entity, new PhysicsGravityFactor
        {
            Value = 1f
        });

        AddComponent<Simulate>(entity);

    }
}

public struct PhysicsSphere : IComponentData
{
    
}