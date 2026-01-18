using UnityEngine;
using Unity.Entities;
using Unity.Burst;

public enum EntityState
{
    GATHERING,
    EATING,
    SLEEPING
}
public struct StateManagement : IComponentData
{
    public EntityState currentState;
}
public class StateManagementAuthoring : MonoBehaviour
{
    public EntityState currentState = EntityState.GATHERING;
}

public class StateManagementBaker : Baker<StateManagementAuthoring>
{
    public override void Bake(StateManagementAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new StateManagement
        {
            currentState = authoring.currentState,
        });
    }
}

public partial struct StateManagementSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<StateManagement>();
    }
}

