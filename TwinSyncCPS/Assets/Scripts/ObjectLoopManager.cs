using UnityEngine;
using System.Collections;

public class ObjectLoopManager : MonoBehaviour
{
    [Header("Object")]
    public Transform objectToLoop;

    [Header("Conveyor 1 Spawn Point")]
    public Transform conveyor1SpawnPoint;

    [Header("Timing")]
    public float restartDelay = 2f;
    public float settleTime = 1f;

    [Header("Spawn")]
    public float spawnHeightOffset = 0.15f;

    private bool resetting = false;


    // =========================================================
    // CALLED WHEN ROBOT RETURNS HOME
    // =========================================================

    public void ReturnObjectToConveyor1()
    {
        if (resetting)
            return;

        StartCoroutine(ReturnAndRestart());
    }


    // =========================================================
    // RESET OBJECT
    // =========================================================

    IEnumerator ReturnAndRestart()
    {
        resetting = true;

        Debug.Log("=================================");
        Debug.Log("PREPARING NEXT CYCLE");
        Debug.Log("=================================");


        // -----------------------------------------------------
        // 1. WAIT AFTER ROBOT RETURNS HOME
        // -----------------------------------------------------

        yield return new WaitForSeconds(restartDelay);


        // -----------------------------------------------------
        // 2. CHECK REFERENCES
        // -----------------------------------------------------

        if (objectToLoop == null)
        {
            Debug.LogError("Object To Loop is NOT assigned!");
            resetting = false;
            yield break;
        }

        if (conveyor1SpawnPoint == null)
        {
            Debug.LogError("Conveyor 1 Spawn Point is NOT assigned!");
            resetting = false;
            yield break;
        }


        // -----------------------------------------------------
        // 3. FIND PICKABLE OBJECT
        // -----------------------------------------------------

        PickableObject pickable =
            objectToLoop.GetComponent<PickableObject>();

        if (pickable == null)
            pickable =
                objectToLoop.GetComponentInChildren<PickableObject>();

        if (pickable == null)
            pickable =
                objectToLoop.GetComponentInParent<PickableObject>();


        if (pickable != null)
            pickable.isHeld = false;


        // -----------------------------------------------------
        // 4. DETACH FROM GRIPPER / ANY PARENT
        // -----------------------------------------------------

        objectToLoop.SetParent(null);


        // -----------------------------------------------------
        // 5. FIND RIGIDBODY
        // -----------------------------------------------------

        Rigidbody rb =
            objectToLoop.GetComponent<Rigidbody>();

        if (rb == null)
            rb =
                objectToLoop.GetComponentInChildren<Rigidbody>();

        if (rb == null)
            rb =
                objectToLoop.GetComponentInParent<Rigidbody>();


        // -----------------------------------------------------
        // 6. STOP PHYSICS
        // -----------------------------------------------------

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }


        // -----------------------------------------------------
        // 7. TELEPORT TO CONVEYOR 1
        // -----------------------------------------------------

        Vector3 spawnPosition =
            conveyor1SpawnPoint.position;

        spawnPosition.y += spawnHeightOffset;

        objectToLoop.position = spawnPosition;
        objectToLoop.rotation =
            conveyor1SpawnPoint.rotation;


        Debug.Log(
            "OBJECT RESPAWNED ON CONVEYOR 1"
        );


        // -----------------------------------------------------
        // 8. WAIT FOR OBJECT TO SETTLE
        // -----------------------------------------------------

        yield return new WaitForSeconds(settleTime);


        // -----------------------------------------------------
        // 9. ENABLE PHYSICS
        // -----------------------------------------------------

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = false;
        }


        Debug.Log("=================================");
        Debug.Log("OBJECT READY FOR NEXT CYCLE");
        Debug.Log("=================================");

        resetting = false;
    }
}