using UnityEngine;
using Unity.Entities;
using Unity.Collections;

public enum AgentAction : byte
{
    Gather,
    Eat,
    Sleep
}

public class SeekFoodAuthoring : MonoBehaviour
{
    public AgentAction action;
    public GameObject item;   // authoring only (GameObject is fine here)
    public string type;       // authoring only (string is fine here)
}

public class SeekFoodBaker : Baker<SeekFoodAuthoring>
{
    public override void Bake(SeekFoodAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        // Convert referenced GameObject -> Entity (if it exists / is bakeable)
        Entity itemEntity = authoring.item != null
            ? GetEntity(authoring.item, TransformUsageFlags.Dynamic)
            : Entity.Null;

        AddComponent(entity, new SeekFood
        {
            action = authoring.action,
            item = itemEntity,
            type = new FixedString64Bytes(authoring.type ?? "")
        });
    }
}

public struct SeekFood : IComponentData
{
    public AgentAction action;
    public Entity item;
    public FixedString64Bytes type;
}
