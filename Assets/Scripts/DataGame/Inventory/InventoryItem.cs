using UnityEngine;
using Unity.Entities;

public struct InventoryItem : IBufferElementData
{
    public ItemTypes type;
}
