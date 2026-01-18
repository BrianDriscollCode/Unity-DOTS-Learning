using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Physics;
using Unity.Physics.Systems;

[BurstCompile]
[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
[UpdateAfter(typeof(PhysicsSystemGroup))]
public partial struct SweetCubePickupSystem : ISystem
{
    ComponentLookup<SweetCube> _sweet;
    ComponentLookup<BotTag> _bot;

    public void OnCreate(ref SystemState state)
    {
        _sweet = state.GetComponentLookup<SweetCube>(true);
        _bot = state.GetComponentLookup<BotTag>(true);

        state.RequireForUpdate<SimulationSingleton>();
        state.RequireForUpdate<PhysicsWorldSingleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        _sweet.Update(ref state);
        _bot.Update(ref state);

        var sim = SystemAPI.GetSingleton<SimulationSingleton>();

        // Track which sweet entities have already been processed during this job.
        // Capacity should be >= expected number of sweets; adjust if needed.
        var processed = new NativeParallelHashMap<int, byte>(2048, Allocator.TempJob);

        var ecb = new EntityCommandBuffer(Allocator.TempJob);

        var job = new CollisionJob
        {
            Sweet = _sweet,
            Bot = _bot,
            ECB = ecb.AsParallelWriter(),
            Processed = processed.AsParallelWriter()
        };

        state.Dependency = job.Schedule(sim, state.Dependency);
        state.Dependency.Complete();

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
        processed.Dispose();
    }

    public struct Collected : IComponentData { public Entity By; }

    [BurstCompile]
    public struct CollisionJob : ICollisionEventsJob
    {
        [ReadOnly] public ComponentLookup<SweetCube> Sweet;
        [ReadOnly] public ComponentLookup<BotTag> Bot;
        public EntityCommandBuffer.ParallelWriter ECB;

        // Threadsafe write-only handle
        // ParallelWriter is a thread-safe "write-only handle"
        // It is a C# job-friendly native container that ECS/Burst can use safely in parallel.
        public NativeParallelHashMap<int, byte>.ParallelWriter Processed;

        public void Execute(CollisionEvent ev)
        {
            var a = ev.EntityA;
            var b = ev.EntityB;

            bool aSweet = Sweet.HasComponent(a);
            bool bSweet = Sweet.HasComponent(b);
            bool aBot = Bot.HasComponent(a);
            bool bBot = Bot.HasComponent(b);

            if (aSweet && bBot)
            {
                // Use entity.Index as sort key and unique id to prevent double-handling
                // This buffer can
                if (Processed.TryAdd(a.Index, 1))
                {
                    ECB.AddComponent(a.Index, a, new Collected { By = b });
                    ECB.DestroyEntity(a.Index, a);
                }
            }
            else if (bSweet && aBot)
            {
                if (Processed.TryAdd(b.Index, 1))
                {
                    ECB.AddComponent(b.Index, b, new Collected { By = a });
                    ECB.DestroyEntity(b.Index, b);
                }
            }
        }
    }
}


//using Unity.Burst;
//using Unity.Collections;
//using Unity.Entities;
//using Unity.Physics;
//using Unity.Physics.Systems;

//[BurstCompile]
//[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
//[UpdateAfter(typeof(PhysicsSystemGroup))]
//public partial struct SweetCubePickupSystem : ISystem
//{
//    ComponentLookup<SweetCube> _sweet;
//    ComponentLookup<BotTag> _bot;

//    public void OnCreate(ref SystemState state)
//    {
//        _sweet = state.GetComponentLookup<SweetCube>(true);
//        _bot = state.GetComponentLookup<BotTag>(true);

//        state.RequireForUpdate<SimulationSingleton>();
//        state.RequireForUpdate<PhysicsWorldSingleton>();
//    }

//    [BurstCompile]
//    public void OnUpdate(ref SystemState state)
//    {
//        _sweet.Update(ref state);
//        _bot.Update(ref state);

//        var sim = SystemAPI.GetSingleton<SimulationSingleton>();
//        var ecb = new EntityCommandBuffer(Allocator.TempJob);

//        var job = new CollisionJob
//        {
//            Sweet = _sweet,
//            Bot = _bot,
//            ECB = ecb.AsParallelWriter()
//        };

//        state.Dependency = job.Schedule(sim, state.Dependency);
//        state.Dependency.Complete();

//        ecb.Playback(state.EntityManager);
//        ecb.Dispose();
//    }

//    public struct Collected : IComponentData { public Entity By; }

//    [BurstCompile]
//    public struct CollisionJob : ICollisionEventsJob
//    {
//        [ReadOnly] public ComponentLookup<SweetCube> Sweet;
//        [ReadOnly] public ComponentLookup<BotTag> Bot;
//        public EntityCommandBuffer.ParallelWriter ECB;

//        public void Execute(CollisionEvent ev)
//        {
//            var a = ev.EntityA;
//            var b = ev.EntityB;

//            bool aSweet = Sweet.HasComponent(a);
//            bool bSweet = Sweet.HasComponent(b);
//            bool aBot = Bot.HasComponent(a);
//            bool bBot = Bot.HasComponent(b);


//            if (aSweet && bBot)
//            {
//                ECB.AddComponent(0, a, new Collected { By = b });
//                ECB.DestroyEntity(0, a);
//            }
//            else if (bSweet && aBot)
//            {
//                ECB.AddComponent(0, b, new Collected { By = a });
//                ECB.DestroyEntity(0, b);
//            }
//        }
//    }
//}