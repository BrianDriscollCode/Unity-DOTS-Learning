using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;

public class GridProbeWriter : MonoBehaviour
{
    EntityManager em;
    Entity probeEntity;

    void Start()
    {
        em = World.DefaultGameObjectInjectionWorld.EntityManager;

        // Create singleton entity if it doesn't exist
        var query = em.CreateEntityQuery(typeof(GridProbe));
        if (query.IsEmpty)
        {
            probeEntity = em.CreateEntity(typeof(GridProbe));
        }
        else
        {
            probeEntity = query.GetSingletonEntity();
        }
    }

    void Update()
    {
        em.SetComponentData(probeEntity, new GridProbe
        {
            Position = (float3)transform.position
        });
    }
}
