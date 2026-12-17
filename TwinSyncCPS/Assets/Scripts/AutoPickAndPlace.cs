using UnityEngine;
using System.Collections;

public class AutoPickAndPlace : MonoBehaviour
{
    [Header("Robot")]
    public RobotController robot;

    [Header("Timing")]
    public float gripWait = 1f;
    public float tableWait = 15f;

    [Header("Movement")]
    public float positionTolerance = 1f;
    public float maxMoveTime = 6f;

    [Header("Start")]
    public bool startAutomatically = false;

    private bool sequenceRunning = false;


    // =========================================================
    // START
    // =========================================================

    void Start()
    {
        if (startAutomatically)
        {
            StartSequence();
        }
    }


    // =========================================================
    // START SEQUENCE
    // =========================================================

    public void StartSequence()
    {
        if (!sequenceRunning)
        {
            StartCoroutine(PickAndPlaceSequence());
        }
    }


    // =========================================================
    // MAIN SEQUENCE
    // =========================================================

    IEnumerator PickAndPlaceSequence()
    {
        if (robot == null)
        {
            Debug.LogError("RobotController is not assigned!");
            yield break;
        }

        sequenceRunning = true;

        robot.automaticMode = true;


        // =====================================================
        // 1. CONVEYOR 1
        // =====================================================

        Debug.Log("=== CONVEYOR 1 ===");

        robot.OpenGripper();

        // J1 → -104
        yield return MoveJoint1(-104f);

        // J2 → 49
        yield return MoveJoint2(49f);

        // J4 → 74
        yield return MoveJoint4(74f);


        // =====================================================
        // 2. PICK FROM CONVEYOR 1
        // =====================================================

        Debug.Log("=== PICKING FROM CONVEYOR 1 ===");

        robot.OpenGripper();

        yield return new WaitForSeconds(gripWait);

        robot.CloseGripper();

        yield return new WaitForSeconds(gripWait);

        robot.GrabObject();

        yield return new WaitForSeconds(1f);


        // =====================================================
        // 3. MOVE TO TABLE
        // =====================================================

        Debug.Log("=== MOVING TO TABLE ===");

        // J2 → 8
        yield return MoveJoint2(8f);

        // J1 → 107
        yield return MoveJoint1(121f);

        // J2 → 49
        yield return MoveJoint2(43f);

        // J4 → 90
        yield return MoveJoint4(72f);


        // =====================================================
        // 4. PLACE ON TABLE
        // =====================================================

        Debug.Log("=== PLACING ON TABLE ===");

        robot.OpenGripper();

        yield return new WaitForSeconds(1f);


        // =====================================================
        // 5. MOVE AWAY FROM TABLE
        // =====================================================

        Debug.Log("=== MOVING AWAY FROM TABLE ===");

        // J2 → -2
        yield return MoveJoint2(-2f);

        // J1 → -13
        yield return MoveJoint1(-13f);


        // =====================================================
        // 6. WAIT 15 SECONDS
        // =====================================================

        Debug.Log("=== WAITING 15 SECONDS ===");

        yield return new WaitForSeconds(tableWait);


        // =====================================================
        // 7. RETURN TO TABLE
        // =====================================================

        Debug.Log("=== RETURNING TO TABLE ===");

        // J1 → 81
        yield return MoveJoint1(81f);

        // J2 → 53
        yield return MoveJoint2(53f);


        // =====================================================
        // 8. PICK FROM TABLE
        // =====================================================

        Debug.Log("=== PICKING FROM TABLE ===");

        robot.OpenGripper();

        yield return new WaitForSeconds(gripWait);

        robot.CloseGripper();

        yield return new WaitForSeconds(gripWait);

        robot.GrabObject();

        yield return new WaitForSeconds(1f);


        // =====================================================
        // 9. MOVE TO CONVEYOR 2
        // =====================================================

        Debug.Log("=== MOVING TO CONVEYOR 2 ===");

        // J2 → 4
        yield return MoveJoint2(4f);

        // J1 → 8
        yield return MoveJoint1(8f);

        // J2 → 38
        yield return MoveJoint2(38f);

        // J4 → 100
        yield return MoveJoint4(100f);


        // =====================================================
        // 10. PLACE ON CONVEYOR 2
        // =====================================================

        Debug.Log("=== PLACING ON CONVEYOR 2 ===");

        robot.OpenGripper();

        yield return new WaitForSeconds(1f);


        // =====================================================
        // 11. RETURN HOME
        // =====================================================

        Debug.Log("=== RETURNING HOME ===");

        // J1 → 0
        yield return MoveJoint1(0f);

        // J2 → 0
        yield return MoveJoint2(0f);

        // J3 → 0
        yield return MoveJoint3(0f);

        // J4 → 0
        yield return MoveJoint4(0f);


        // =====================================================
        // 12. FINISHED
        // =====================================================

        Debug.Log("=================================");
        Debug.Log("ROBOT REACHED HOME");
        Debug.Log("STARTING OBJECT RESET");
        Debug.Log("=================================");

        sequenceRunning = false;

        ObjectLoopManager loopManager =
            GetComponent<ObjectLoopManager>();

        if (loopManager != null)
        {
            loopManager.ReturnObjectToConveyor1();
        }
        else
        {
            Debug.LogError("ObjectLoopManager not found!");
        }
    }


    // =========================================================
    // JOINT 1
    // =========================================================

    IEnumerator MoveJoint1(float target)
    {
        robot.joint1Target = target;

        yield return WaitForJoint(
            robot.joint1,
            target
        );
    }


    // =========================================================
    // JOINT 2
    // =========================================================

    IEnumerator MoveJoint2(float target)
    {
        robot.joint2Target = target;

        yield return WaitForJoint(
            robot.joint2,
            target
        );
    }


    // =========================================================
    // JOINT 3
    // =========================================================

    IEnumerator MoveJoint3(float target)
    {
        robot.joint3Target = target;

        yield return WaitForJoint(
            robot.joint3,
            target
        );
    }


    // =========================================================
    // JOINT 4
    // =========================================================

    IEnumerator MoveJoint4(float target)
    {
        robot.joint4Target = target;

        yield return WaitForJoint(
            robot.joint4,
            target
        );
    }


    // =========================================================
    // WAIT FOR JOINT TO REACH TARGET
    // =========================================================

    IEnumerator WaitForJoint(
        ArticulationBody joint,
        float target
    )
    {
        if (joint == null)
        {
            Debug.LogWarning("Joint is not assigned.");
            yield break;
        }

        float timer = 0f;

        while (timer < maxMoveTime)
        {
            float currentAngle =
                joint.jointPosition[0] *
                Mathf.Rad2Deg;

            float difference =
                Mathf.Abs(
                    Mathf.DeltaAngle(
                        currentAngle,
                        target
                    )
                );

            if (difference <= positionTolerance)
            {
                // Give the joint a little time to settle
                yield return new WaitForSeconds(0.2f);
                yield break;
            }

            timer += Time.deltaTime;

            yield return null;
        }

        Debug.LogWarning(
            "Joint did not reach target " +
            target +
            " within " +
            maxMoveTime +
            " seconds."
        );
    }
}