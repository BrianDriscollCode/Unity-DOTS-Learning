using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;

// Authoring won't exist at
public class BotRandomMovementAuthoring : MonoBehaviour
{
    public float3 direction;
    public float speed;
    public BotMoveState startState = BotMoveState.Right;
    public BotActionType startActionState = BotActionType.Eat;

}

public class BotRandomMovementBacker : Baker<BotRandomMovementAuthoring>
{
    public override void Bake(BotRandomMovementAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);
        AddComponent(entity, new BotRandomMovement
        { 
            direction = authoring.direction,
            speed = authoring.speed,
            state = authoring.startState, 
            startActionState = authoring.startActionState,
            nextSearchTime = 0f
        });

    }
}

public enum BotMoveState : byte
{
    Up,
    Down,
    Left,
    Right
}

public enum BotActionType : byte
{
    Neutral,
    Gather,
    Eat,
    Sleep
}

public struct BotRandomMovement : IComponentData
{
    public float3 direction;
    public float speed;
    public BotMoveState state;
    public BotActionType startActionState;

    public float nextSearchTime;
}
