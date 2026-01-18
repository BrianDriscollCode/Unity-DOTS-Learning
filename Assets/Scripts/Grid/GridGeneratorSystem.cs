using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;
using Unity.Burst;
using static UnityEngine.Rendering.STP;
 
// Runtime grid metadata singleton (blittable)
public struct GridInfo : IComponentData
{
    public int rows;
    public int columns;
    public float3 floorCenter;
    public float3 floorSize;
    public float3 bottomLeftTopSurface;
    public float3 cellSize; // (cellWidthX, unusedY, cellDepthZ)
    public float4x4 localToWorld;
}

// Per-cell buffer element other systems can read
public struct GridCell : IBufferElementData
{
    public int row;
    public int column;
    public float3 center; // world-space center of the cell
}

[BurstCompile]
public partial struct GridGeneratorSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        // Makes sure the system won't update until the Grid singleton exists
        state.RequireForUpdate<Grid>();

        // We also want to run only once, so require that we have NOT spawned yet
        state.RequireForUpdate<GridNotSpawned>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var grid = SystemAPI.GetSingleton<Grid>();
        var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);

        // 1. Take the number of rows and columns from Grid (settings)
        var gridSettings = SystemAPI.GetSingleton<Grid>();
        var rows = math.max(1, gridSettings.rows);
        var columns = math.max(1, gridSettings.columns);

        // 2. Get the bounds of the box below to get the square plane size
        AABB bounds = SystemAPI.GetComponent<RenderBounds>(grid.floor).Value;
        LocalTransform lt = SystemAPI.GetComponent<LocalTransform>(grid.floor);

        // Non-uniform scale lives here if present
        float4x4 ptm = float4x4.identity;
        if (SystemAPI.HasComponent<PostTransformMatrix>(grid.floor))
            ptm = SystemAPI.GetComponent<PostTransformMatrix>(grid.floor).Value;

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

        // floor center and full size
        float3 floorCenter = worldCenter;
        float3 floorSize = worldExtents * 2f; // extents -> full size

        // 3. Bottom-left (on top surface)
        float3 bottomLeftTopSurface = new float3(
            floorCenter.x - floorSize.x * 0.5f,
            floorCenter.y + floorSize.y * 0.5f,
            floorCenter.z - floorSize.z * 0.5f
        );

        // 4. Number of lines: for N cells you need N+1 lines (including edges)
        var rowLines = rows + 1;
        var columnLines = columns + 1;

        // 5. Spacing: divide full size by number of cells (rows / columns)
        var horizontalSpacing = floorSize.z / rows;    // spacing between horizontal lines (along Z)
        var verticalSpacing = floorSize.x / columns;   // spacing between vertical lines (along X)

        // --- Create runtime GridInfo singleton + per-cell buffer so other systems can read logical grid ---
        var cellSize = new float3(verticalSpacing, 0f, horizontalSpacing);

        if (!SystemAPI.HasSingleton<GridInfo>())
        {
            var infoEntity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(infoEntity, new GridInfo
            {
                rows = rows,
                columns = columns,
                floorCenter = floorCenter,
                floorSize = floorSize,
                bottomLeftTopSurface = bottomLeftTopSurface,
                cellSize = cellSize,
                localToWorld = localToWorldData
            });

            // add and populate buffer with each cell center
            var buffer = state.EntityManager.AddBuffer<GridCell>(infoEntity);
            buffer.Clear();
            buffer.EnsureCapacity(rows * columns);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    float x = bottomLeftTopSurface.x + (c + 0.5f) * verticalSpacing;
                    float z = bottomLeftTopSurface.z + (r + 0.5f) * horizontalSpacing;
                    float3 center = new float3(x, bottomLeftTopSurface.y, z);
                    buffer.Add(new GridCell { row = r, column = c, center = center });
                }
            }
        }
        else
        {
            // update existing singleton; keep single entity behavior
            SystemAPI.SetSingleton(new GridInfo
            {
                rows = rows,
                columns = columns,
                floorCenter = floorCenter,
                floorSize = floorSize,
                bottomLeftTopSurface = bottomLeftTopSurface,
                cellSize = cellSize,
                localToWorld = localToWorldData
            });

            // update buffer contents
            var infoEntity = SystemAPI.GetSingletonEntity<GridInfo>();
            var buffer = state.EntityManager.GetBuffer<GridCell>(infoEntity);
            buffer.Clear();
            buffer.EnsureCapacity(rows * columns);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    float x = bottomLeftTopSurface.x + (c + 0.5f) * verticalSpacing;
                    float z = bottomLeftTopSurface.z + (r + 0.5f) * horizontalSpacing;
                    float3 center = new float3(x, bottomLeftTopSurface.y, z);
                    buffer.Add(new GridCell { row = r, column = c, center = center });
                }
            }
        }

        // 6. Spawn horizontal lines (visual)
        for (int r = 0; r < rowLines; r++)
        {
            Entity line = ecb.Instantiate(grid.horizontalPlane);

            float z = bottomLeftTopSurface.z + (r * horizontalSpacing);

            float3 pos = new float3(
                floorCenter.x,
                bottomLeftTopSurface.y + 0.15f,
                z
            );

            ecb.SetComponent(line, LocalTransform.FromPositionRotationScale(
                pos,
                quaternion.identity,
                /* uniform scale */ 1f
            ));
        }

        // 7. Spawn vertical lines (visual)
        for (int c = 0; c < columnLines; c++)
        {
            Entity line = ecb.Instantiate(grid.verticalPlane);

            float x = bottomLeftTopSurface.x + (c * verticalSpacing);

            float3 pos = new float3(
                x,
                bottomLeftTopSurface.y + 0.15f,
                floorCenter.z
            );

            ecb.SetComponent(line, LocalTransform.FromPositionRotationScale(
                pos,
                quaternion.identity,
                /* uniform scale */ 1f
            ));
        }

        // remove GridNotSpawned marker so system won't run again
        if (SystemAPI.HasSingleton<GridNotSpawned>())
            ecb.RemoveComponent<GridNotSpawned>(SystemAPI.GetSingletonEntity<GridNotSpawned>());

        // Playback once at end
        ecb.Playback(state.EntityManager);
        ecb.Dispose();

        // Optional: stop system from running again
        state.Enabled = false;
    }
}

//using Unity.Entities;
//using Unity.Mathematics;
//using Unity.Rendering;
//using Unity.Transforms;
//using Unity.Burst;
//using static UnityEngine.Rendering.STP;

//[BurstCompile]
//public partial struct GridGeneratorSystem : ISystem
//{
//    [BurstCompile]
//    public void OnCreate(ref SystemState state)
//    {
//        // Makes sure the system won't update until the Grid singleton exists
//        state.RequireForUpdate<Grid>();

//        // We also want to run only once, so require that we have NOT spawned yet
//        state.RequireForUpdate<GridNotSpawned>();
//    }

//    [BurstCompile]
//    public void OnUpdate(ref SystemState state)
//    {
//        var grid = SystemAPI.GetSingleton<Grid>();
//        var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);

//        // 1. Take the number of rows and columns from Grid (settings)
//        var gridSettings = SystemAPI.GetSingleton<Grid>();
//        var rows = math.max(1, gridSettings.rows);
//        var columns = math.max(1, gridSettings.columns);

//        // 2. Get the bounds of the box below to get the square plane size
//        AABB bounds = SystemAPI.GetComponent<RenderBounds>(grid.floor).Value;
//        LocalTransform lt = SystemAPI.GetComponent<LocalTransform>(grid.floor);

//        // Non-uniform scale lives here if present
//        float4x4 ptm = float4x4.identity;
//        if (SystemAPI.HasComponent<PostTransformMatrix>(grid.floor))
//            ptm = SystemAPI.GetComponent<PostTransformMatrix>(grid.floor).Value;

//        // LocalToWorld LocalTransform matrix * PTM
//        float4x4 localToWorldData = math.mul(lt.ToMatrix(), ptm);

//        // RenderBounds are in local space
//        float3 localCenter = bounds.Center;
//        float3 localExtents = bounds.Extents; // half-size in local

//        // Convert center to world
//        float3 worldCenter = math.transform(localToWorldData, localCenter);

//        // Approx: convert extents to world by scaling with matrix column magnitudes
//        float3 sx = new float3(localToWorldData.c0.x, localToWorldData.c0.y, localToWorldData.c0.z);
//        float3 sy = new float3(localToWorldData.c1.x, localToWorldData.c1.y, localToWorldData.c1.z);
//        float3 sz = new float3(localToWorldData.c2.x, localToWorldData.c2.y, localToWorldData.c2.z);

//        float3 worldExtents =
//            math.abs(sx) * localExtents.x +
//            math.abs(sy) * localExtents.y +
//            math.abs(sz) * localExtents.z;

//        // floor center and full size
//        float3 floorCenter = worldCenter;
//        float3 floorSize = worldExtents * 2f; // extents -> full size

//        // 3. Bottom-left (on top surface) — remove arbitrary extra offset
//        float3 bottomLeftTopSurface = new float3(
//            floorCenter.x - floorSize.x * 0.5f,
//            floorCenter.y + floorSize.y * 0.5f,
//            floorCenter.z - floorSize.z * 0.5f
//        );

//        // 4. Number of lines: for N cells you need N+1 lines (including edges)
//        var rowLines = rows + 1;
//        var columnLines = columns + 1;

//        // 5. Spacing: divide full size by number of cells (rows / columns)
//        var horizontalSpacing = floorSize.z / rows;    // spacing between horizontal lines (along Z)
//        var verticalSpacing = floorSize.x / columns;   // spacing between vertical lines (along X)

//        // 6. Spawn horizontal lines (lines running along X, varying Z)
//        for (int r = 0; r < rowLines; r++)
//        {
//            Entity line = ecb.Instantiate(grid.horizontalPlane);

//            float z = bottomLeftTopSurface.z + (r * horizontalSpacing);

//            float3 pos = new float3(
//                floorCenter.x,
//                bottomLeftTopSurface.y + 0.15f,
//                z
//            );

//            // If your horizontalPlane prefab is length 1 along X, scale uniformly by floorSize.x
//            // If it's already sized correctly you can keep FromPosition. Adjust if needed.
//            ecb.SetComponent(line, LocalTransform.FromPositionRotationScale(
//                pos,
//                quaternion.identity,
//                /* uniform scale */ 1f
//            ));
//        }

//        // 7. Spawn vertical lines (lines running along Z, varying X)
//        for (int c = 0; c < columnLines; c++)
//        {
//            Entity line = ecb.Instantiate(grid.verticalPlane);

//            float x = bottomLeftTopSurface.x + (c * verticalSpacing);

//            float3 pos = new float3(
//                x,
//                bottomLeftTopSurface.y + 0.15f,
//                floorCenter.z
//            );

//            ecb.SetComponent(line, LocalTransform.FromPositionRotationScale(
//                pos,
//                quaternion.identity,
//                /* uniform scale */ 1f
//            ));
//        }

//        // Playback once at end
//        ecb.Playback(state.EntityManager);
//        ecb.Dispose();

//        // Optional: stop system from running again
//        state.Enabled = false;
//    }
//}
