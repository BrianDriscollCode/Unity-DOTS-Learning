using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public partial struct GridLogicSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridInfo>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var info = SystemAPI.GetSingleton<GridInfo>();

        int rows = math.max(1, info.rows);
        int cols = math.max(1, info.columns);

        float3 bottomLeft = info.bottomLeftTopSurface;

        float cellW = math.max(1e-6f, info.cellSize.x);
        float cellD = math.max(1e-6f, info.cellSize.z);

        foreach (var (lt, botCell) in SystemAPI.Query<RefRO<LocalTransform>, RefRW<EntityGridLocation>>())
        {
            float3 pos = lt.ValueRO.Position;

            // --- world -> grid coords ---
            float3 rel = pos - bottomLeft;

            int col = (int)math.floor(rel.x / cellW);
            int row = (int)math.floor(rel.z / cellD);

            // OPTION A: Clamp into grid (best if bots might wander off slightly)
            col = math.clamp(col, 0, cols - 1);
            row = math.clamp(row, 0, rows - 1);

            int index = row * cols + col;

            botCell.ValueRW.row = row;
            botCell.ValueRW.col = col;
            botCell.ValueRW.index = index;

            // OPTION B: Instead of clamp, you can return -1 if off-grid (see below)

        }

#if UNITY_EDITOR
        if (SystemAPI.HasSingleton<GridProbe>())
        {
            float3 p = SystemAPI.GetSingleton<GridProbe>().Position;

            float3 rel = p - bottomLeft;
            int col = (int)math.floor(rel.x / cellW);
            int row = (int)math.floor(rel.z / cellD);

            // either clamp...
            col = math.clamp(col, 0, cols - 1);
            row = math.clamp(row, 0, rows - 1);

            int idx = row * cols + col;

            UnityEngine.Debug.Log($"[Probe] pos={p} -> row={row} col={col} idx={idx}");
        }
#endif

    }
}

//using UnityEngine;
//using Unity.Entities;
//using Unity.Mathematics;
//using Unity.Transforms;

//// Grid Logic — compute logical grid (centers, neighbor indices) and provide a local mapping function.
//// This implementation does everything inside OnUpdate without adding new ECS components.
//public partial struct GridLogicSystem : ISystem
//{
//    public void OnCreate(ref SystemState state) { }

//    public void OnUpdate(ref SystemState state)
//    {
//        var info = SystemAPI.GetSingleton<GridInfo>();

//        int rows = math.max(1, info.rows);
//        int columns = math.max(1, info.columns);

//        float3 bottomLeft = info.bottomLeftTopSurface;
//        float cellWidth = math.max(1e-6f, info.cellSize.x); // columns -> X
//        float cellDepth = math.max(1e-6f, info.cellSize.z); // rows -> Z

//        // Nested loop over rows x columns — compute each cell center and neighbor indices.
//        for (int r = 0; r < rows; r++)
//        {
//            for (int c = 0; c < columns; c++)
//            {
//                int index = r * columns + c;

//                // world-space center of this cell (y uses bottomLeft.y which is top surface Y)
//                float3 center = new float3(
//                    bottomLeft.x + (c + 0.5f) * cellWidth,
//                    bottomLeft.y,
//                    bottomLeft.z + (r + 0.5f) * cellDepth
//                );

//                // Neighbor indices (or -1 when out of bounds)
//                int leftIndex = (c > 0) ? index - 1 : -1;
//                int rightIndex = (c < columns - 1) ? index + 1 : -1;
//                int upIndex = (r < rows - 1) ? index + columns : -1; // up = +row
//                int downIndex = (r > 0) ? index - columns : -1;

//                // Example use: you could (here) check occupancy, prepare adjacency lists,
//                // or perform any per-cell initialization. This example logs the first few cells.
//#if UNITY_EDITOR
//                if (r < 1 && c < 3) // small throttle for editor debug output
//                    Debug.Log($"Cell[{r},{c}] idx={index} center={center} neighbors L{leftIndex} R{rightIndex} U{upIndex} D{downIndex}");
//#endif
//            }
//        }

//        // Example mapping function usage (no components created) — map each entity position to its cell
//        // This shows how any entity can find its cell on demand using the GridInfo values.
//#if UNITY_EDITOR
//        int printCount = 0;
//        foreach (var lt in SystemAPI.Query<RefRO<LocalTransform>>())
//        {
//            float3 pos = lt.ValueRO.Position;
//            (int row, int col, int idx) = MapPositionToCell(pos, bottomLeft, cellWidth, cellDepth, rows, columns);
//            Debug.Log($"Entity at {pos} -> cell row={row} col={col} idx={idx}");
//            if (++printCount > 4) break; // avoid spamming
//        }
//#endif

//        // If you truly want this to run only once, remove the GridNotSpawned marker or call state.Enabled = false,
//        // but you requested no extra component work here so that remains your choice.
//    }

//    // Pure function: map world position -> (row, column, index). Returns -1 for out-of-grid.
//    static (int row, int col, int index) MapPositionToCell(float3 worldPos, float3 bottomLeft, float cellWidth, float cellDepth, int rows, int columns)
//    {
//        int col = (int)math.floor((worldPos.x - bottomLeft.x) / cellWidth);
//        int row = (int)math.floor((worldPos.z - bottomLeft.z) / cellDepth);

//        if (col < 0 || col >= columns || row < 0 || row >= rows)
//            return (-1, -1, -1);

//        return (row, col, row * columns + col);
//    }
//}

//using UnityEngine;
//using Unity.Entities;

//// Grid Generator System (GridGeneratorSystem.cs)
//// A) Generates the entities on scene representing the graphs
//// B) It also creates the initial grid data which this system expands

//// GridLogicSystem (This script)
//// - Will take the data from GridInfo (a singleton in the scene) and generate the
////   logical graph which entities will use to determine their position within it.

//public partial struct GridLogicSystem : ISystem
//{

//    public void OnCreate(ref SystemState state)
//    {

//    }

//    public void OnUpdate(ref SystemState state)
//    {
//        var GridInfo = SystemAPI.GetSingleton<GridInfo>();

//        var rows = GridInfo.rows;
//        var columns = GridInfo.columns;
//        var cellSize = GridInfo.cellSize;
//        var bottomLeftTopSurfacePosition = GridInfo.bottomLeftTopSurface;

//        for (int i = 0; i < System.Math.Max(rows, columns); i++)
//        {
//            var

//            if (i < rows)
//            {
//                //do logic


//            }

//            if (i < columns)
//            {
//                //do logic
//            }
//        }

//        //Generate Grid


//        // With access to this data, how do I generate the grind info

//        //Debug.Log("Rows: " + GridInfo.rows);
//        //Debug.Log("Columns: " + GridInfo.columns);
//        //Debug.Log("FloorCenter: " + GridInfo.floorCenter);
//        //Debug.Log("FloorSize: " + GridInfo.floorSize);
//        //Debug.Log("bottomLeftTopSurface " + GridInfo.bottomLeftTopSurface);
//        //Debug.Log("cellSize " + GridInfo.cellSize);
//        //Debug.Log("localToWorld: " + GridInfo.localToWorld);

//    }


//}
