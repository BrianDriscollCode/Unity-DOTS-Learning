using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

public class PhysicsStepAuthoring : MonoBehaviour
{
    public float Gravity = -9.81f;
}

public class PhysicsStepBaker : Baker<PhysicsStepAuthoring>
{
    public override void Bake(PhysicsStepAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);
        AddComponent(entity, new PhysicsStep
        {
            Gravity = new float3(0, authoring.Gravity, 0),
            SolverIterationCount = 4,
            MultiThreaded = 1
        });
    }
}