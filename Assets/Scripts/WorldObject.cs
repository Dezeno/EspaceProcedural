using Unity.Mathematics;
using UnityEngine;

public class WorldObject : MonoBehaviour
{
    public double3 logicalPos;

    void Awake()
    {
        logicalPos = new double3(transform.position.x, transform.position.y, transform.position.z);
    }

    void OnEnable() => OriginManager.Register(this);
    void OnDisable() => OriginManager.Unregister(this);

    public void Refresh(double3 origin)
    {
        double3 r = logicalPos - origin;
        transform.position = new Vector3((float)r.x, (float)r.y, (float)r.z);
    }
}