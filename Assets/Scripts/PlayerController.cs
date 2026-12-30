using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    InputAction moveAction;
    public bool useOriginShift = false;
    WorldObject worldObj;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        moveAction = InputSystem.actions.FindAction("Move");
        worldObj = GetComponent<WorldObject>();
    }

    // Update is called once per frame
    void Update()
    {
        Vector2 moveValue = moveAction.ReadValue<Vector2>() * Time.deltaTime * 10;

        if (!useOriginShift)
        {
            transform.Translate(moveValue.x, 0, moveValue.y);
        }
        else
        {
            Vector3 direction = transform.TransformDirection(new Vector3(moveValue.x, 0, moveValue.y));
            worldObj.logicalPos += new double3(direction.x, direction.y, direction.z);
            worldObj.Refresh(OriginManager.Origin);
        }
    }
}
