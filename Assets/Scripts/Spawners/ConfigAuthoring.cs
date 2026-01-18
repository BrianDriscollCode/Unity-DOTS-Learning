using UnityEngine;
using Unity.Entities;
using Unity.Burst;
using Unity.Mathematics;
using Unity.Transforms;

public struct Config : IComponentData
{
    public Entity SpherePrefab;
    public int SphereCount;
}

public class ConfigAuthoring : MonoBehaviour
{
    public GameObject SpherePrefab;
    public int SphereCount;
}

//public class ConfigBaker : Baker<ConfigAuthoring>
//{
//    public override void Bake(ConfigAuthoring authoring)
//    {
//        AddComponent(new Config
//        {
//            SpherePrefab = GetEntity(authoring.SpherePrefab, TransformUsageFlags.Dynamic),
//            SphereCount = authoring.SphereCount,
//        });
//    }
//}

public partial class ConfigBaker : Baker<ConfigAuthoring>
{
    public override void Bake(ConfigAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);
        AddComponent(entity, new Config
        {
            SpherePrefab = GetEntity(authoring.SpherePrefab, TransformUsageFlags.Dynamic),
            SphereCount = authoring.SphereCount,
        });
    }
    
}

public partial struct SphereSpawningSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<Config>();
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var config = SystemAPI.GetSingleton<Config>();

        var ecbSingleton = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

        for (int i = 0; i < config.SphereCount; i++)
        {
            var entity = ecb.Instantiate(config.SpherePrefab);
            ecb.SetComponent(entity, new LocalTransform
            {
                Position = new float3(0, i * 2, 0),
                Rotation = quaternion.identity,
                Scale = 1
            });
        }

        // This system should only run once at startup. So it disables itself after one update.
        state.Enabled = false;
    }
}
