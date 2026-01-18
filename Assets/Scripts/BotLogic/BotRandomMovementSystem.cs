using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
public partial struct BotRandomMovementSystem : ISystem
{
    private bool _printedBufferOnce;
    private const float kCheckInterval = 1.2f; // average seconds between expensive searches
    private int _count;

    public void OnCreate(ref SystemState state)
    {
        _count = 0;
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var deltaTime = SystemAPI.Time.DeltaTime;
        var now = (float)SystemAPI.Time.ElapsedTime;

        bool hasPositionsSingleton = SystemAPI.HasSingleton<SweetCubeLocationsSystem.SweetCubePositionsTag>();
        Entity positionsEntity = hasPositionsSingleton ? SystemAPI.GetSingletonEntity<SweetCubeLocationsSystem.SweetCubePositionsTag>() : Entity.Null;
        DynamicBuffer<SweetCubeLocationsSystem.SweetCubePosition> positionsBuffer = default;

        if (hasPositionsSingleton)
            positionsBuffer = state.EntityManager.GetBuffer<SweetCubeLocationsSystem.SweetCubePosition>(positionsEntity);

        foreach (var (movement, transform, currentState) in
                 SystemAPI.Query<RefRW<BotRandomMovement>, RefRW<LocalTransform>, RefRW<StateManagement>>())
        {
            if (currentState.ValueRO.currentState != EntityState.GATHERING)
                continue;

            // initialize nextSearchTime with a deterministic jitter based on position
            if (movement.ValueRO.nextSearchTime <= 0f)
            {
                // jitter in range [-0.5, +0.5) * kCheckInterval derived from bot position
                float seed = math.frac(math.sin(math.dot(transform.ValueRO.Position, new float3(12.9898f, 78.233f, 45.164f))) * 43758.5453f);
                float jitter = (seed - 0.5f) * kCheckInterval;
                movement.ValueRW.nextSearchTime = now + kCheckInterval + jitter;
            }

            bool shouldSearch = now >= movement.ValueRO.nextSearchTime;

            if (shouldSearch && hasPositionsSingleton && positionsBuffer.Length > 0)
            {
                float3 botPosition = transform.ValueRO.Position;
                float closestDistance = float.MaxValue;
                float3 savedClosest = botPosition;

                // brute-force nearest - still O(n) but staggered across bots
                for (int i = 0; i < positionsBuffer.Length; i++)
                {
                    float3 sweetPos = positionsBuffer[i].Value;
                    float d = math.distance(botPosition, sweetPos);
                    if (d < closestDistance)
                    {
                        closestDistance = d;
                        savedClosest = sweetPos;
                    }
                }

                movement.ValueRW.direction = math.normalizesafe(savedClosest - botPosition);

                // schedule next search (add small random jitter so not all bots re-check same frame)
                float seed = math.frac(math.sin(math.dot(transform.ValueRO.Position + now, new float3(93.9898f, 67.345f, 21.164f))) * 43758.5453f);
                movement.ValueRW.nextSearchTime = now + kCheckInterval + (seed - 0.5f) * 0.25f * kCheckInterval;
            }

            // move every frame using the (possibly recently updated) direction
            transform.ValueRW.Position += movement.ValueRW.direction * movement.ValueRO.speed * deltaTime;
        }
            
    }


}


//using Unity.Burst;
//using Unity.Entities;
//using Unity.Mathematics;
//using Unity.Transforms;
//using UnityEngine;

//[BurstCompile]
//public partial struct BotRandomMovementSystem : ISystem
//{
//    private bool _printedBufferOnce;
//    private float _accumulator;
//    private const float kCheckInterval = 0.5f; // seconds between expensive nearest searches

//    public void OnCreate(ref SystemState state)
//    {
//        _accumulator = 0f;
//    }

//    [BurstCompile]
//    public void OnUpdate(ref SystemState state)
//    {
//        var deltaTime = SystemAPI.Time.DeltaTime;

//        // Accumulate time once per frame and decide if we should run the expensive search this update.
//        _accumulator += deltaTime;
//        bool doSearchThisFrame = false;
//        if (_accumulator >= kCheckInterval)
//        {
//            doSearchThisFrame = true;
//            _accumulator = 0f;
//        }

//        // Cache positions buffer access once this frame (guard if singleton doesn't exist yet).
//        bool hasPositionsSingleton = SystemAPI.HasSingleton<SweetCubeLocationsSystem.SweetCubePositionsTag>();
//        Entity positionsEntity = hasPositionsSingleton ? SystemAPI.GetSingletonEntity<SweetCubeLocationsSystem.SweetCubePositionsTag>() : Entity.Null;
//        DynamicBuffer<SweetCubeLocationsSystem.SweetCubePosition> positionsBuffer = default;
//        if (hasPositionsSingleton)
//            positionsBuffer = state.EntityManager.GetBuffer<SweetCubeLocationsSystem.SweetCubePosition>(positionsEntity);

//        // Iterate all bots and update movement each frame; only do expensive nearest search occasionally.
//        foreach (var (movement, transform, currentState) in
//                 SystemAPI.Query<RefRW<BotRandomMovement>, RefRW<LocalTransform>, RefRW<StateManagement>>())
//        {
//            var entityState = currentState.ValueRO.currentState;

//            if (entityState != EntityState.GATHERING)
//            {
//                // handle other states later
//                continue;
//            }

//            // Only do the expensive nearest search periodically.
//            if (doSearchThisFrame && hasPositionsSingleton && positionsBuffer.IsCreated && positionsBuffer.Length > 0)
//            {
//                float3 botPosition = transform.ValueRO.Position;
//                float closestDistance = float.MaxValue;
//                float3 savedClosest = botPosition;

//                for (int i = 0; i < positionsBuffer.Length; i++)
//                {
//                    float3 sweetPos = positionsBuffer[i].Value;
//                    float d = math.distance(botPosition, sweetPos);
//                    if (d < closestDistance)
//                    {
//                        closestDistance = d;
//                        savedClosest = sweetPos;
//                    }
//                }

//                // Update direction toward nearest sweet cube
//                movement.ValueRW.direction = math.normalizesafe(savedClosest - botPosition);
//            }

//            // Move every frame using the (possibly recently updated) direction
//            transform.ValueRW.Position += movement.ValueRW.direction * movement.ValueRO.speed * deltaTime;
//        }
//    }
//}

// ******************************************

// My version bit added delay

//using Unity.Burst;
//using Unity.Entities;
//using Unity.Mathematics;
//using Unity.Transforms;
//using UnityEngine;

//[BurstCompile]
//public partial struct BotRandomMovementSystem : ISystem
//{

//    private bool _printedBufferOnce;
//    private bool runCheck;
//    private float accumulator;


//    public void OnCreate(ref SystemState state)
//    {
//        accumulator = 0f;
//        runCheck = true;
//    }

//    [BurstCompile]
//    public void OnUpdate(ref SystemState state)
//    {
//        var deltaTime = SystemAPI.Time.DeltaTime;

//        accumulator += SystemAPI.Time.DeltaTime;

//        //foreach (var bot in SystemAPI.Query<RefRW<BotRandomMovement>>())
//        //{
//        //    bot.ValueRW.direction += new Unity.Mathematics.float3(1, 0, 0) * deltaTime;
//        //}

//        foreach (var (movement, transform, currentState) in
//             SystemAPI.Query<RefRW<BotRandomMovement>, RefRW<LocalTransform>, RefRW<StateManagement>>())
//        {

//            var entityState = currentState.ValueRO.currentState;

//            //if (entityState == EntityState.GATHERING)
//            //{
//            //    Debug.Log("Entity State is set to GATHERING");
//            //}


//            if (entityState == EntityState.GATHERING)
//            {
//                // inside another ISystem's OnUpdate
//                var posEntity = SystemAPI.GetSingletonEntity<SweetCubeLocationsSystem.SweetCubePositionsTag>();
//                var buffer = state.EntityManager.GetBuffer<SweetCubeLocationsSystem.SweetCubePosition>(posEntity);

//                // Prints positions of the sweet cubes
//                if (!_printedBufferOnce)
//                {
//                    for (int i = 0; i < buffer.Length; i++)
//                    {
//                        float3 pos = buffer[i].Value;
//                        //Debug.Log("Buffer pos " + i + ": " + buffer[i].Value.ToString());
//                        // use pos...

//                        _printedBufferOnce = true;
//                    }
//                }

//                float distance;
//                float3 savedClosestSweetCubePosition = new float3(0, 0, 0);
//                float closestDistance = 100000000;
//                float3 botPosition = transform.ValueRO.Position;

//                if (runCheck)
//                {
//                    // ****** This Algorithm, brute force, responsible for losing 140 fps.
//                    for (int i = 0; i < buffer.Length; i++)
//                    {
//                        float3 SweetCubePos = buffer[i].Value;

//                        distance = math.distance(botPosition, SweetCubePos);

//                        if (distance < closestDistance)
//                        {
//                            closestDistance = distance;
//                            savedClosestSweetCubePosition = SweetCubePos;
//                        }
//                    }
//                    // ******
//                    //runCheck = false;
//                }



//                // ***** Old Code
//                //****************
//                // Decide the direction
//                // Food Positions = buffer
//                // Bot Positions 
//                //float3 botPosition = transform.ValueRO.Position;
//                //float distance;
//                //float closestDistance = 100000000;

//                //float3 savedClosestSweetCubePosition = new float3(0,0,0);

//                //for (int i = 0; i < buffer.Length; i++)
//                //{
//                //    float3 SweetCubePos = buffer[i].Value;

//                //    distance = math.distance(botPosition, SweetCubePos);

//                //    if (distance < closestDistance)
//                //    {
//                //        closestDistance = distance;
//                //        savedClosestSweetCubePosition = SweetCubePos;
//                //    }
//                //}
//                //*****************

//                //switch (movement.ValueRW.state)
//                //{
//                //    case BotMoveState.Right:
//                //        movement.ValueRW.direction = new float3(1, 0, 0); break;
//                //    case BotMoveState.Left:
//                //        movement.ValueRW.direction = new float3(-1, 0, 0); break;
//                //    case BotMoveState.Up:
//                //        movement.ValueRW.direction = new float3(0, 0, 1); break;
//                //    case BotMoveState.Down:
//                //        movement.ValueRW.direction = new float3(0, 0, -1); break;
//                //}


//                float3 dir = savedClosestSweetCubePosition - botPosition;
//                float3 dirNormalized = math.normalizesafe(dir);

//                //transform.ValueRW.Position +=
//                //movement.ValueRO.direction * movement.ValueRO.speed * deltaTime;

//                // set the bot movement direction toward the target
//                movement.ValueRW.direction = dirNormalized;

//                // move
//                transform.ValueRW.Position +=
//                    movement.ValueRW.direction * movement.ValueRO.speed * deltaTime;



//                //make move here
//                if (accumulator < 0.5f)
//                {
//                    return;
//                }
//                else
//                {
//                    runCheck = true;

//                }
//                accumulator = 0f;
//            }
//            else if (entityState == EntityState.EATING)
//            {

//            }
//            else if (entityState == EntityState.SLEEPING)
//            {

//            }
//            else
//            {

//            }

//        }
//    }

//}
