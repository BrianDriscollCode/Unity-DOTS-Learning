using UnityEngine;
using Unity.Entities;

public class InventoryAuthoring : MonoBehaviour
{
    public ItemTypes[] typeList;
}

public struct InventoryTypeElement : IBufferElementData
{
    public ItemTypes Value;
}

public struct Inventory : IComponentData
{

}

public class InventoryBaker : Baker<InventoryAuthoring>
{
    public override void Bake(InventoryAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);

        AddComponent(entity, new Inventory());

        var buffer = AddBuffer<InventoryTypeElement>(entity);
        if (authoring.typeList != null)
        {
            for (int i = 0; i < authoring.typeList.Length; i++)
            {
                buffer.Add(new InventoryTypeElement { Value = authoring.typeList[i] });
            }
        }
    }
}