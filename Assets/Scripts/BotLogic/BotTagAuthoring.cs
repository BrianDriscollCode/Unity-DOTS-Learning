using UnityEngine;
using Unity.Entities;

public struct BotTag : IComponentData
{
    
}

public class BotTagAuthoring : MonoBehaviour
{

}

public class BotTagBaker : Baker<BotTagAuthoring>
{
    public override void Bake(BotTagAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new BotTag());
    }
}
