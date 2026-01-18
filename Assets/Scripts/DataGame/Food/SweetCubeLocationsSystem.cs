using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
[UpdateInGroup(typeof(SimulationSystemGroup))]
[UpdateAfter(typeof(FoodGeneratorSpawningSystem))]
public partial struct SweetCubeLocationsSystem : ISystem
{
    // Buffer element exposed to other systems
    public struct SweetCubePosition : IBufferElementData
    {
        public float3 Value;
    }

    // Tag for the singleton entity that holds the buffer
    public struct SweetCubePositionsTag : IComponentData { }

    private NativeList<float3> sweetCubePositions;
    private Entity positionsEntity;

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<FoodGeneratorConfig>();
        state.RequireForUpdate<SweetCubesSpawned>();

        sweetCubePositions = new NativeList<float3>(Allocator.Persistent);

        // Ensure a singleton entity exists with the buffer
        if (!SystemAPI.HasSingleton<SweetCubePositionsTag>())
        {
            positionsEntity = state.EntityManager.CreateEntity();
            state.EntityManager.AddComponentData(positionsEntity, new SweetCubePositionsTag());
            state.EntityManager.AddBuffer<SweetCubePosition>(positionsEntity);
            Debug.Log("Buffer Added");
        }
        else
        {
            positionsEntity = SystemAPI.GetSingletonEntity<SweetCubePositionsTag>();
            Debug.Log("Get Singleton");
        }
    }

    public void OnDestroy(ref SystemState state)
    {
        if (sweetCubePositions.IsCreated)
            sweetCubePositions.Dispose();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // Collect positions into a temporary list
        sweetCubePositions.Clear();
        foreach (var transform in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<SweetCube>())
            sweetCubePositions.Add(transform.ValueRO.Position);

        // Copy collected positions into the singleton DynamicBuffer so other systems can read them
        var buffer = state.EntityManager.GetBuffer<SweetCubePosition>(positionsEntity);
        buffer.Clear();
        buffer.EnsureCapacity(sweetCubePositions.Length);

        //Order the sweetCubes into linear order based on closest to 0,0,0 and farthest from 0,0,0

        for (int i = 0; i < sweetCubePositions.Length; i++)
            buffer.Add(new SweetCubePosition { Value = sweetCubePositions[i] });

        //Debug.Log($"SweetCubePositions count: {buffer.Length}");

        // If you want this to run once and stop, uncomment:
        // state.Enabled = false;
    }
}





//using Unity.Burst;
//using Unity.Collections;
//using Unity.Entities;
//using Unity.Mathematics;
//using Unity.Transforms;
//using UnityEngine;

//[BurstCompile]
//[UpdateInGroup(typeof(SimulationSystemGroup))]
//[UpdateAfter(typeof(FoodGeneratorSpawningSystem))]
//public partial struct SweetCubeLocationsSystem : ISystem
//{


//    private EntityQuery sweetCubeQuery;
//    private NativeList<float3> sweetCubePositions;
//    public bool initialized;

//    public void OnCreate(ref SystemState state)
//    {
//        state.RequireForUpdate<FoodGeneratorConfig>();
//        state.RequireForUpdate<SweetCubesSpawned>();

//    sweetCubeQuery = state.GetEntityQuery(
//            ComponentType.ReadOnly<SweetCube>(),
//            ComponentType.ReadOnly<LocalTransform>()
//        );

//        sweetCubePositions = new NativeList<float3>(Allocator.Persistent);

//    }

//    public void OnDestroy(ref SystemState state)
//    {
//        if (sweetCubePositions.IsCreated)
//            sweetCubePositions.Dispose();
//    }

//    [BurstCompile]
//    public void OnUpdate(ref SystemState state)
//    {
//        initialized = false;

//        if (initialized)
//        {
//            state.Enabled = false;
//            return;
//        }

//        sweetCubePositions.Clear();

//        foreach (var transform in SystemAPI.Query<RefRO<LocalTransform>>()
//                     .WithAll<SweetCube>())
//        {
//            sweetCubePositions.Add(transform.ValueRO.Position);
//        }

//        Debug.Log($"SweetCubePositions count: {sweetCubePositions.Length}");



//        //#if UNITY_EDITOR
//        //        // Simple: log count and each position (good for debugging)
//        //        Debug.Log($"SweetCubePositions count: {sweetCubePositions.Length}");
//        //        for (int i = 0; i < sweetCubePositions.Length; i++)
//        //        {
//        //            Debug.Log($"SweetCube[{i}] = {sweetCubePositions[i]}");
//        //        }
//        //#endif


//        //initialized = true;
//        //state.Enabled = false;

//    }
//}

