using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class OriginManager : MonoBehaviour
{
    static readonly List<WorldObject> objects = new();
    public static double3 Origin;
    public static bool Enabled;

    [SerializeField] WorldObject ship;
    [SerializeField] float threshold = 1000f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        objects.Clear();
        Origin = double3.zero;
        Enabled = false;
    }

    public static void Register(WorldObject o)
    {
        if (!objects.Contains(o)) objects.Add(o);
    }

    public static void Unregister(WorldObject o) => objects.Remove(o);

    public static void Recenter(double3 newOrigin)
    {
        Origin = newOrigin;
        for (int i = objects.Count - 1; i >= 0; i--)
        {
            if (objects[i] == null) { objects.RemoveAt(i); continue; }
            objects[i].Refresh(Origin);
        }
        Debug.Log($"Recentrage, origine = {Origin}");
    }

    void LateUpdate()
    {
        if (!Enabled) return;
        if (ship.transform.position.magnitude > threshold)
            Recenter(ship.logicalPos);
    }
}