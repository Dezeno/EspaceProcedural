using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class DistanceTester : MonoBehaviour
{
    [SerializeField] WorldObject ship;        // le WorldObject de la capsule
    [SerializeField] PlayerController player; // le PlayerController de la capsule
    [SerializeField] Vector3 direction = Vector3.forward;
    [SerializeField] bool useOriginShift = false;

    static readonly double[] distances = { 0, 1e3, 1e4, 1e5, 1e6, 1e7 };

    WorldObject[] objects;
    Vector3[] startPos;
    int index;

    void Start()
    {
        objects = FindObjectsByType<WorldObject>();
        startPos = new Vector3[objects.Length];
        for (int i = 0; i < objects.Length; i++)
            startPos[i] = objects[i].transform.position;

        ApplyMode();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.eKey.wasPressedThisFrame) GoTo(Mathf.Min(index + 1, distances.Length - 1));
        if (kb.qKey.wasPressedThisFrame) GoTo(Mathf.Max(index - 1, 0));
        if (kb.rKey.wasPressedThisFrame) ResetAll();
        if (kb.tKey.wasPressedThisFrame)
        {
            useOriginShift = !useOriginShift;
            ApplyMode();
        }
    }

    void ApplyMode()
    {
        player.useOriginShift = useOriginShift;
        OriginManager.Enabled = useOriginShift;
        ResetAll();
        Debug.Log($"Mode : {(useOriginShift ? "ARCHITECTURE (origin shift)" : "NAIF")}");
    }

    void ResetAll()
    {
        index = 0;
        OriginManager.Origin = double3.zero;

        for (int i = 0; i < objects.Length; i++)
        {
            objects[i].transform.position = startPos[i];
            objects[i].logicalPos = new double3(startPos[i].x, startPos[i].y, startPos[i].z);
        }
        Debug.Log("Retour à l'origine");
    }

    void GoTo(int newIndex)
    {
        index = newIndex;
        double3 dir = math.normalize(new double3(direction.x, direction.y, direction.z));
        double3 offset = dir * distances[index];

        if (useOriginShift)
        {
            // La position logique (double) est la source de vérité,
            // puis on recentre le monde autour du vaisseau.
            for (int i = 0; i < objects.Length; i++)
            {
                objects[i].logicalPos =
                    new double3(startPos[i].x, startPos[i].y, startPos[i].z) + offset;
            }
            OriginManager.Recenter(ship.logicalPos);
        }
        else
        {
            // Mode naïf : on déplace directement les transforms (float).
            Vector3 off = new Vector3((float)offset.x, (float)offset.y, (float)offset.z);
            for (int i = 0; i < objects.Length; i++)
                objects[i].transform.position = startPos[i] + off;
        }

        Debug.Log($"D = {distances[index]:E0} m | position rendue du vaisseau = {ship.transform.position}");
    }
}