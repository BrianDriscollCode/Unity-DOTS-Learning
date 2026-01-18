using UnityEngine;
using Unity.Entities;


public partial struct GridLoggerSystem : ISystem 
{

    private int _count;

    public void OnCreate(ref SystemState state)
    {
        _count = 0;
    }

    public void OnUpdate(ref SystemState state)
    {

        var GridInfo = SystemAPI.GetSingleton<GridInfo>();

        if (_count > 1000)
        {
            _count = 0;
            Debug.Log("Rows: " + GridInfo.rows);
            Debug.Log("Columns: " + GridInfo.columns);
            Debug.Log("FloorCenter: " + GridInfo.floorCenter);
            Debug.Log("FloorSize: " + GridInfo.floorSize);
            Debug.Log("bottomLeftTopSurface " + GridInfo.bottomLeftTopSurface);
            Debug.Log("cellSize " + GridInfo.cellSize);
            Debug.Log("localToWorld: " + GridInfo.localToWorld);
        }
        else
        {
            _count += 1;
        }
    }



}
