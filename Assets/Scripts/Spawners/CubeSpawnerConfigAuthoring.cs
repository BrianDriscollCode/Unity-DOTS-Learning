using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;

#region Data

public struct CubeSpawnerConfig : IComponentData
{
    public Entity CubePrefab;
    public int CubeCount;
    public Entity floor;
    public int Rows;
}

public class CubeSpawnerConfigAuthoring : MonoBehaviour
{
    public GameObject CubePrefab;
    public int CubeCount = 100;
    public GameObject floor;
    public int Rows = 10;
}

public class CubeSpawnerConfigBaker : Baker<CubeSpawnerConfigAuthoring>
{
    public override void Bake(CubeSpawnerConfigAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);

        AddComponent(entity, new CubeSpawnerConfig
        {
            CubePrefab = GetEntity(authoring.CubePrefab, TransformUsageFlags.Dynamic),
            CubeCount = authoring.CubeCount,
            floor = GetEntity(authoring.floor, TransformUsageFlags.Dynamic),
            Rows = math.max(1, authoring.Rows)
        });
    }
}

#endregion

[BurstCompile]
public partial struct CubeSpawningSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<CubeSpawnerConfig>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var config = SystemAPI.GetSingleton<CubeSpawnerConfig>();

        if (config.floor == Entity.Null || config.CubePrefab == Entity.Null || config.CubeCount <= 0)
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
        int cols = math.max(1, (int)math.ceil((float)config.CubeCount / rows));

        float dx = floorSize.x / cols;
        float dz = floorSize.z / rows;

        for (int i = 0; i < config.CubeCount; i++)
        {
            var entity = ecb.Instantiate(config.CubePrefab);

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

        // Run once (init), then stop.
        state.Enabled = false;
    }
}


//using System.Drawing;
//using Unity.Burst;
//using Unity.Entities;
//using Unity.Mathematics;
//using Unity.Rendering;
//using Unity.Transforms;
//using UnityEngine;
//using UnityEngine.SocialPlatforms;
//using static UnityEngine.Rendering.HableCurve;

//public struct CubeSpawnerConfig : IComponentData
//{
//    public Entity CubePrefab;
//    public int CubeCount;
//    public Entity floor;
//    public int Rows;
//}

//public class CubeSpawnerConfigAuthoring : MonoBehaviour
//{
//    public GameObject CubePrefab;
//    public int CubeCount;
//    public GameObject floor;
//    public int Rows;
//}

//public class CubeSpawnerConfigBaker : Baker<CubeSpawnerConfigAuthoring>
//{
//    public override void Bake(CubeSpawnerConfigAuthoring authoring)
//    {
//        var entity = GetEntity(TransformUsageFlags.None);
//        AddComponent(entity, new CubeSpawnerConfig
//        {
//            CubePrefab = GetEntity(authoring.CubePrefab, TransformUsageFlags.Dynamic),
//            CubeCount = authoring.CubeCount,
//            floor = GetEntity(authoring.floor, TransformUsageFlags.Dynamic),
//            Rows = authoring.Rows
//        });
//    }
//}

//public partial struct CubeSpawningSystem : ISystem
//{
//    [BurstCompile]
//    public void OnUpdate(ref SystemState state)
//    {
//        var config = SystemAPI.GetSingleton<CubeSpawnerConfig>();

//        var ecbSingleton = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>();
//        var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

//        // lt = localTransform
//        // ptm = postTransformMatrix

//        float3 floorSize = float3.zero;
//        float3 floorCenter = float3.zero;

//        if (config.floor != Entity.Null)
//        {
//            if (SystemAPI.HasComponent<RenderBounds>(config.floor) &&
//                SystemAPI.HasComponent<LocalTransform>(config.floor))
//            {
//                AABB bounds = SystemAPI.GetComponent<RenderBounds>(config.floor).Value;
//                LocalTransform lt = SystemAPI.GetComponent<LocalTransform>(config.floor);

//                // Grab PTM if it exists (this is where non-uniform scale like 300,1,300 lives)
//                float4x4 ptm = float4x4.identity;
//                bool hasPtm = SystemAPI.HasComponent<PostTransformMatrix>(config.floor);
//                if (hasPtm)
//                    ptm = SystemAPI.GetComponent<PostTransformMatrix>(config.floor).Value;

//                Debug.Log("Bounds - " + bounds.ToString());
//                Debug.Log("LocalTransform - " + lt);
//                Debug.Log("Has PTM - " + hasPtm);
//                if (hasPtm) Debug.Log("PostTransformMatrix - " + ptm);


//                // Build LocalToWorld (simple version)
//                // Note: LocalTransform already has position/rotation/scale; PTM covers extra non-uniform.
//                float4x4 localToWorldData = lt.ToMatrix();
//                localToWorldData = math.mul(localToWorldData, ptm);

//                // RenderBounds AABB is in *local* space; convert extents to world approximately:
//                // (If you only need XZ limits for a flat floor, this is usually enough.)
//                float3 localCenter = bounds.Center;
//                float3 localExtents = bounds.Extents;

//                float3 worldCenter = math.transform(localToWorldData, localCenter);

//                // Approx: scale extents by axis lengths of matrix columns
//                float3 sx = new float3(localToWorldData.c0.x, localToWorldData.c0.y, localToWorldData.c0.z);
//                float3 sy = new float3(localToWorldData.c1.x, localToWorldData.c1.y, localToWorldData.c1.z);
//                float3 sz = new float3(localToWorldData.c2.x, localToWorldData.c2.y, localToWorldData.c2.z);

//                float3 worldExtents =
//                    math.abs(sx) * localExtents.x +
//                    math.abs(sy) * localExtents.y +
//                    math.abs(sz) * localExtents.z;

//                // Create or update singleton entity
//                if (!SystemAPI.HasSingleton<FloorConfigData>())
//                {
//                    var e = state.EntityManager.CreateEntity();
//                    state.EntityManager.AddComponentData(e, new FloorConfigData
//                    {
//                        FloorEntity = config.floor,
//                        Center = worldCenter,
//                        Extents = worldExtents,
//                        LocalToWorld = localToWorldData
//                    });
//                }
//                else
//                {
//                    SystemAPI.SetSingleton(new FloorConfigData
//                    {
//                        FloorEntity = config.floor,
//                        Center = worldCenter,
//                        Extents = worldExtents,
//                        LocalToWorld = localToWorldData
//                    });
//                }

//                // ***** Explanation *****
//                // If setting scale to object in editor to 300, 1, 300, then we retreive that.

//                // This is figuring out how each axis is scaled:
//                // ptm.c0 ? what the X axis became
//                // ptm.c1 ? what the Y axis became
//                // ptm.c2 ? what the Z axis became
//                //****************************

//                //// ***** Commented out code *****
//                //float3 ptmScale = new float3(
//                //    math.length(ptm.c0.xyz),
//                //    math.length(ptm.c1.xyz),
//                //    math.length(ptm.c2.xyz)
//                //);
//                //// ****************************

//                //// ***** Explanation *****
//                // SIZE: RenderBounds.Extents is half-size in mesh-local space.
//                // Apply LocalTransform uniform scale AND PTM non-uniform scale.

//                // Personal Notes:
//                // bounds.Extents ? half - size, but in mesh - local space
//                // lt.Scale ? applies any uniform world scaling
//                // ptmScale ? applies non-uniform world scaling (scaling you choose in the editor)

//                // The bounds.Extends is halfsize but ONLY in its own local space. LocalTransform (lt)
//                // AND postTransformMatrix (ptmScale - scale values in editor) multiple the bounds.extends
//                // converting it to worldspace. 

//                ////****************************

//                //// ***** Commented out code *****

//                //float3 scaledExtents = bounds.Extents * lt.Scale * ptmScale;

//                //// multiply the new extents turned into worldspace by 2 because it is half-size
//                //floorSize = scaledExtents * 2f;

//                //// CENTER: local center -> PTM -> rotate -> translate
//                //float3 centerAfterPtm = math.transform(ptm, bounds.Center);
//                //floorCenter = lt.Position + math.mul(lt.Rotation, centerAfterPtm);

//                //Debug.Log("PTM Scale - " + ptmScale);
//                //Debug.Log("FloorSize - " + floorSize);
//                //Debug.Log("FloorCenter - " + floorCenter);

//                //// ****************************


//            }


//            // Algorithm for bringing in the "bots" into the world. Rows are defined then calculations
//            // to evenly distance them in the rows is made. 

//            for (int i = 0; i < config.CubeCount; i++)
//            {
//                var entity = ecb.Instantiate(config.CubePrefab);

//                float3 spawnPos;
//                int rows = config.Rows;
//                int cols = (int)math.ceil((float)config.CubeCount / rows);


//                float dx = floorSize.x / cols;
//                float dz = floorSize.z / rows;

//                int row = i / cols;
//                int col = i % cols;

//                float x = floorCenter.x - floorSize.x * 0.5f + (col + 0.5f) * dx;
//                float z = floorCenter.z - floorSize.z * 0.5f + (row + 0.5f) * dz;

//                spawnPos = new float3(x, floorCenter.y + 1.0f, z);


//                ecb.SetComponent(entity, new LocalTransform
//                {
//                    Position = spawnPos,
//                    Rotation = quaternion.identity,
//                    Scale = 1
//                });
//            }

//            state.Enabled = false;
//        }

//    }

//}