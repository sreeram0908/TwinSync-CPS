using UnityEngine;
using UnityEngine.InputSystem;

public class RobotController : MonoBehaviour
{
    [Header("Robot Joints")]
    public ArticulationBody joint1;
    public ArticulationBody joint2;
    public ArticulationBody joint3;
    public ArticulationBody joint4;

    [Header("Gripper")]
    public ArticulationBody gripperLeft;
    public ArticulationBody gripperRight;
    public bool gripperClosed = false;

    [Header("Gripper Grabber")]
    public GripperGrabber gripperGrabber;

    [Header("Gripper Angles")]
    public float gripperOpenLeft = 10f;
    public float gripperOpenRight = -10f;

    public float gripperCloseLeft = -10f;
    public float gripperCloseRight = 10f;

    [Header("Target Angles")]
    public float joint1Target = 0f;
    public float joint2Target = 0f;
    public float joint3Target = 0f;
    public float joint4Target = 0f;

    [Header("Movement")]
    public float step = 1f;

    [Header("Automatic Movement Smoothing")]
    public float automaticSpeed = 40f;

    [Header("Joint Drive Settings")]
    public float stiffness = 100f;
    public float damping = 30f;
    public float forceLimit = 300f;

    [Header("Safety Stop")]
    public bool safetyStop = false;

    [Header("Automatic Mode")]
    public bool automaticMode = false;


    // =====================================================
    // START
    // =====================================================

    void Start()
    {
        ApplyAllDriveSettings();
    }


    // =====================================================
    // KEEP DRIVE SETTINGS
    // =====================================================

    void FixedUpdate()
    {
        ApplyAllDriveSettings();
    }


    // =====================================================
    // UPDATE
    // =====================================================

    void Update()
    {
        if (safetyStop)
            return;


        // =================================================
        // AUTOMATIC / UDP MODE
        // =================================================

        if (automaticMode)
        {
            ApplyAutomaticJoint(joint1, joint1Target);
            ApplyAutomaticJoint(joint2, joint2Target);
            ApplyAutomaticJoint(joint3, joint3Target);
            ApplyAutomaticJoint(joint4, joint4Target);

            return;
        }


        // =================================================
        // MANUAL MODE
        // =================================================

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.aKey.isPressed)
            joint1Target -= step;

        if (Keyboard.current.dKey.isPressed)
            joint1Target += step;

        if (Keyboard.current.wKey.isPressed)
            joint2Target += step;

        if (Keyboard.current.sKey.isPressed)
            joint2Target -= step;

        if (Keyboard.current.qKey.isPressed)
            joint3Target += step;

        if (Keyboard.current.eKey.isPressed)
            joint3Target -= step;

        if (Keyboard.current.zKey.isPressed)
            joint4Target += step;

        if (Keyboard.current.xKey.isPressed)
            joint4Target -= step;


        if (Keyboard.current.oKey.wasPressedThisFrame)
            OpenGripper();

        if (Keyboard.current.cKey.wasPressedThisFrame)
            CloseGripper();


        ApplyJointTarget(joint1, joint1Target);
        ApplyJointTarget(joint2, joint2Target);
        ApplyJointTarget(joint3, joint3Target);
        ApplyJointTarget(joint4, joint4Target);
    }


    // =====================================================
    // AUTOMATIC SMOOTH MOVEMENT
    // =====================================================

    void ApplyAutomaticJoint(
        ArticulationBody joint,
        float desiredTarget
    )
    {
        if (joint == null)
            return;

        ArticulationDrive drive = joint.xDrive;

        float currentTarget = drive.target;

        float newTarget = Mathf.MoveTowards(
            currentTarget,
            desiredTarget,
            automaticSpeed * Time.deltaTime
        );

        drive.target = newTarget;

        joint.xDrive = drive;
    }


    // =====================================================
    // DRIVE SETTINGS
    // =====================================================

    void ApplyAllDriveSettings()
    {
        ApplyDriveSettings(joint1);
        ApplyDriveSettings(joint2);
        ApplyDriveSettings(joint3);
        ApplyDriveSettings(joint4);

        ApplyDriveSettings(gripperLeft);
        ApplyDriveSettings(gripperRight);
    }


    void ApplyDriveSettings(ArticulationBody joint)
    {
        if (joint == null)
            return;

        ArticulationDrive drive = joint.xDrive;

        drive.stiffness = stiffness;
        drive.damping = damping;
        drive.forceLimit = forceLimit;

        joint.xDrive = drive;
    }


    // =====================================================
    // MANUAL TARGET
    // =====================================================

    void ApplyJointTarget(
        ArticulationBody joint,
        float target
    )
    {
        if (joint == null)
            return;

        ArticulationDrive drive = joint.xDrive;

        drive.target = target;

        joint.xDrive = drive;
    }


    // =====================================================
    // OPEN GRIPPER
    // =====================================================

    public void OpenGripper()
    {
        gripperClosed = false;

        SetGripperTarget(
            gripperLeft,
            gripperOpenLeft
        );

        SetGripperTarget(
            gripperRight,
            gripperOpenRight
        );

        if (gripperGrabber != null)
            gripperGrabber.Release();
    }


    // =====================================================
    // CLOSE GRIPPER
    // =====================================================

    public void CloseGripper()
    {
        gripperClosed = true;

        SetGripperTarget(
            gripperLeft,
            gripperCloseLeft
        );

        SetGripperTarget(
            gripperRight,
            gripperCloseRight
        );

        // IMPORTANT:
        // Do NOT grab here.
        // TwinSyncUDPReceiver will call GrabObject()
        // after the fingers have closed.
    }


    // =====================================================
    // GRAB OBJECT
    // =====================================================

    public void GrabObject()
    {
        if (gripperGrabber != null)
            gripperGrabber.TryGrab();
    }


    // =====================================================
    // RELEASE OBJECT
    // =====================================================

    public void ReleaseObject()
    {
        if (gripperGrabber != null)
            gripperGrabber.Release();
    }


    // =====================================================
    // GRIPPER TARGET
    // =====================================================

    void SetGripperTarget(
        ArticulationBody joint,
        float target
    )
    {
        if (joint == null)
            return;

        ArticulationDrive drive = joint.xDrive;

        drive.target = target;

        joint.xDrive = drive;
    }
}