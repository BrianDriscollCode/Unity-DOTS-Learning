using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
public partial struct PhysicsDeltaDebugSystem : ISystem
{
    //float3 lastVel;

    //public void OnUpdate(ref SystemState state)
    //{
    //    foreach (var vel in SystemAPI.Query<RefRO<PhysicsVelocity>>())
    //    {
    //        var v = vel.ValueRO.Linear;

    //        if (!v.Equals(lastVel))
    //        {
    //            Debug.Log($"PhysicsVelocity changed: {lastVel} -> {v}");
    //            lastVel = v;
    //        }
    //        break;
    //    }
    //}
}
