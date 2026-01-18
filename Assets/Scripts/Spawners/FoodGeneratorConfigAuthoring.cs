using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;


#region Data
public struct FoodGeneratorConfig : IComponentData
{
    public Entity SweetCubePrefab;
    public int SweetCubeCount;
    public Entity floor;
    public int Rows;

}


public class FoodGeneratorConfigAuthoring : MonoBehaviour
{
    public GameObject SweetCubePrefab;
    public int SweetCubeCount = 100;
    public GameObject floor;
    public int Rows = 10;
}

public class FoodGeneratorConfigBaker : Baker<FoodGeneratorConfigAuthoring>
{
    public override void Bake(FoodGeneratorConfigAuthoring authoring)
    {

        var entity = GetEntity(TransformUsageFlags.None);

        AddComponent(entity, new FoodGeneratorConfig
        {
            SweetCubePrefab = GetEntity(authoring.SweetCubePrefab, TransformUsageFlags.Dynamic),
            SweetCubeCount = authoring.SweetCubeCount,
            floor = GetEntity(authoring.floor, TransformUsageFlags.Dynamic),
            Rows = math.max(1, authoring.Rows)
        });
    }
}
#endregion

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
public partial struct FoodGeneratorSpawningSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<FoodGeneratorConfig>();
    }


    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var config = SystemAPI.GetSingleton<FoodGeneratorConfig>();

        if (config.floor == Entity.Null || config.SweetCubePrefab == Entity.Null || config.SweetCubeCount <= 0)
        {
            state.Enabled = false;
            return;
        }

        // Need these to compute bounds
        if (!SystemAPI.HasComponent<RenderBounds>(config.floor) ||
            !SystemAPI.HasComponent<LocalTransform>(config.floor))
        {
#if UNITY_EDITOR
            Debug.LogWarning("Floor entity is missing RenderBounds and/or LocalTransform. Bounds cannot be computed.");
#endif
            state.Enabled = false;
            return;
        }

        var ecbSingleton = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

        // --- Compute floor world bounds (Center + Size) ---
        AABB bounds = SystemAPI.GetComponent<RenderBounds>(config.floor).Value;
        LocalTransform lt = SystemAPI.GetComponent<LocalTransform>(config.floor);

        // Non-uniform scale lives here if present
        float4x4 ptm = float4x4.identity;
        if (SystemAPI.HasComponent<PostTransformMatrix>(config.floor))
            ptm = SystemAPI.GetComponent<PostTransformMatrix>(config.floor).Value;

        // LocalToWorld LocalTransform matrix * PTM
        float4x4 localToWorldData = math.mul(lt.ToMatrix(), ptm);

        // RenderBounds are in local space
        float3 localCenter = bounds.Center;
        float3 localExtents = bounds.Extents; // half-size in local

        // Convert center to world
        float3 worldCenter = math.transform(localToWorldData, localCenter);

        // Approx: convert extents to world by scaling with matrix column magnitudes
        float3 sx = new float3(localToWorldData.c0.x, localToWorldData.c0.y, localToWorldData.c0.z);
        float3 sy = new float3(localToWorldData.c1.x, localToWorldData.c1.y, localToWorldData.c1.z);
        float3 sz = new float3(localToWorldData.c2.x, localToWorldData.c2.y, localToWorldData.c2.z);

        float3 worldExtents =
            math.abs(sx) * localExtents.x +
            math.abs(sy) * localExtents.y +
            math.abs(sz) * localExtents.z;

        // This is what your spawning math expects
        float3 floorCenter = worldCenter;
        float3 floorSize = worldExtents * 2f; // extents -> full size

        // Write singleton so other systems (movement, AI, etc.) can read it
        if (!SystemAPI.HasSingleton<FloorConfigData>())
        {
            var e = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(e, new FloorConfigData
            {
                FloorEntity = config.floor,
                Center = worldCenter,
                Extents = worldExtents,
                LocalToWorld = localToWorldData
            });
        }
        else
        {
            SystemAPI.SetSingleton(new FloorConfigData
            {
                FloorEntity = config.floor,
                Center = worldCenter,
                Extents = worldExtents,
                LocalToWorld = localToWorldData
            });
        }

        // --- Spawn in a grid across the floor's XZ ---
        int rows = math.max(1, config.Rows);
        int cols = math.max(1, (int)math.ceil((float)config.SweetCubeCount / rows));

        float dx = floorSize.x / cols;
        float dz = floorSize.z / rows;

        for (int i = 0; i < config.SweetCubeCount; i++)
        {
            var entity = ecb.Instantiate(config.SweetCubePrefab);

            int row = i / cols;
            int col = i % cols;

            float x = floorCenter.x - floorSize.x * 0.5f + (col + 0.5f) * dx;
            float z = floorCenter.z - floorSize.z * 0.5f + (row + 0.5f) * dz;

            float3 spawnPos = new float3(x, floorCenter.y + 1.0f, z);

            ecb.SetComponent(entity, new LocalTransform
            {
                Position = spawnPos,
                Rotation = quaternion.identity,
                Scale = 1f
            });
        }

        var marker = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponentData(marker, new SweetCubesSpawned());
        // Run once (init), then stop.
        state.Enabled = false;
    }
}