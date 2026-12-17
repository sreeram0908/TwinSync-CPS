using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections;

public class TwinSyncUDPReceiver : MonoBehaviour
{
    [Header("Robot Controller")]
    public RobotController robotController;

    [Header("UDP Settings")]
    public int port = 6000;

    [Header("Grabbing")]
    public float grabDelay = 0.5f;

    [Header("Object Loop")]
    public ObjectLoopManager objectLoopManager;

    // =====================================================
    // UDP
    // =====================================================

    private UdpClient udpClient;
    private Thread receiveThread;

    private volatile bool running = false;


    // =====================================================
    // LATEST RECEIVED VALUES
    // =====================================================

    private float j1;
    private float j2;
    private float j3;
    private float j4;

    private float v1;
    private float v2;
    private float v3;
    private float v4;

    private string gripper = "open";

    private readonly object dataLock = new object();


    // =====================================================
    // GRIPPER STATE
    // =====================================================

    private string lastGripperState = "";


    // =====================================================
    // CYCLE DETECTION
    // =====================================================

    private bool cycleStarted = false;
    private bool homeTriggered = false;


    // =====================================================
    // START
    // =====================================================

    void Start()
    {
        if (robotController == null)
        {
            robotController =
                GetComponent<RobotController>();
        }

        if (robotController == null)
        {
            Debug.LogError(
                "TwinSyncUDPReceiver: RobotController not found!"
            );

            return;
        }


        // -------------------------------------------------
        // FIND OBJECT LOOP MANAGER
        // -------------------------------------------------

        if (objectLoopManager == null)
        {
            objectLoopManager =
                FindFirstObjectByType<ObjectLoopManager>();
        }


        if (objectLoopManager == null)
        {
            Debug.LogWarning(
                "TwinSyncUDPReceiver: ObjectLoopManager not found!"
            );
        }


        StartUDP();
    }


    // =====================================================
    // START UDP
    // =====================================================

    void StartUDP()
    {
        try
        {
            udpClient =
                new UdpClient(port);

            running = true;

            receiveThread =
                new Thread(ReceiveData);

            receiveThread.IsBackground = true;

            receiveThread.Start();


            Debug.Log("=================================");
            Debug.Log("TwinSync UDP Receiver started");
            Debug.Log(
                "Listening on UDP port " + port
            );
            Debug.Log("=================================");
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "UDP Start Error: " + e.Message
            );
        }
    }


    // =====================================================
    // RECEIVE UDP DATA
    // =====================================================

    void ReceiveData()
    {
        IPEndPoint remoteEndPoint =
            new IPEndPoint(
                IPAddress.Any,
                0
            );


        while (running)
        {
            try
            {
                byte[] data =
                    udpClient.Receive(
                        ref remoteEndPoint
                    );


                string message =
                    Encoding.UTF8.GetString(data);


                TwinSyncPacket packet =
                    JsonUtility.FromJson<TwinSyncPacket>(
                        message
                    );


                if (packet == null)
                    continue;


                lock (dataLock)
                {
                    j1 = packet.j1;
                    j2 = packet.j2;
                    j3 = packet.j3;
                    j4 = packet.j4;

                    v1 = packet.v1;
                    v2 = packet.v2;
                    v3 = packet.v3;
                    v4 = packet.v4;

                    gripper = packet.gripper;
                }
            }
            catch (System.Exception e)
            {
                if (running)
                {
                    Debug.LogError(
                        "UDP Receive Error: " +
                        e.Message
                    );
                }
            }
        }
    }


    // =====================================================
    // UPDATE UNITY ROBOT
    // =====================================================

    void Update()
    {
        if (robotController == null)
            return;


        // =================================================
        // COPY LATEST UDP VALUES
        // =================================================

        float targetJ1;
        float targetJ2;
        float targetJ3;
        float targetJ4;

        string targetGripper;


        lock (dataLock)
        {
            targetJ1 = j1;
            targetJ2 = j2;
            targetJ3 = j3;
            targetJ4 = j4;

            targetGripper = gripper;
        }


        // =================================================
        // ENABLE UDP AUTOMATIC MODE
        // =================================================

        robotController.automaticMode = true;


        // =================================================
        // SEND JOINT TARGETS
        // =================================================

        robotController.joint1Target =
            targetJ1;

        robotController.joint2Target =
            targetJ2;

        robotController.joint3Target =
            targetJ3;

        robotController.joint4Target =
            targetJ4;


        // =================================================
        // DETECT ROBOT CYCLE
        // =================================================

        DetectCycleEnd(
            targetJ1,
            targetJ2,
            targetJ3,
            targetJ4,
            targetGripper
        );


        // =================================================
        // GRIPPER STATE CHANGED?
        // =================================================

        if (targetGripper != lastGripperState)
        {
            Debug.Log(
                "UDP Gripper State: " +
                lastGripperState +
                " → " +
                targetGripper
            );


            // ---------------------------------------------
            // OPEN
            // ---------------------------------------------

            if (targetGripper == "open")
            {
                robotController.OpenGripper();

                // Release the object
                robotController.ReleaseObject();
            }


            // ---------------------------------------------
            // CLOSED
            // ---------------------------------------------

            else if (targetGripper == "closed")
            {
                // First close the fingers
                robotController.CloseGripper();


                // Then wait before grabbing
                StartCoroutine(
                    GrabAfterDelay(
                        grabDelay
                    )
                );
            }


            lastGripperState =
                targetGripper;
        }
    }


    // =====================================================
    // DETECT CYCLE START / END
    // =====================================================

    void DetectCycleEnd(
        float targetJ1,
        float targetJ2,
        float targetJ3,
        float targetJ4,
        string targetGripper
    )
    {
        // =================================================
        // ROBOT HOME CONDITION
        // =================================================

        bool robotAtHome =
            IsRobotAtHome(
                targetJ1,
                targetJ2,
                targetJ3,
                targetJ4,
                targetGripper
            );


        // =================================================
        // ROBOT LEFT HOME
        // =================================================

        if (!robotAtHome)
        {
            cycleStarted = true;

            homeTriggered = false;
        }


        // =================================================
        // ROBOT RETURNED HOME
        // =================================================

        if (
            cycleStarted &&
            !homeTriggered &&
            robotAtHome
        )
        {
            homeTriggered = true;


            Debug.Log("=================================");
            Debug.Log("ROBOT RETURNED HOME");
            Debug.Log("TRAJECTORY CYCLE COMPLETED");
            Debug.Log("RESETTING OBJECT TO CONVEYOR 1");
            Debug.Log("=================================");


            if (objectLoopManager != null)
            {
                objectLoopManager
                    .ReturnObjectToConveyor1();
            }
            else
            {
                Debug.LogError(
                    "ObjectLoopManager NOT FOUND!"
                );
            }
        }
    }


    // =====================================================
    // CHECK WHETHER ROBOT IS HOME
    // =====================================================

    bool IsRobotAtHome(
        float j1,
        float j2,
        float j3,
        float j4,
        string gripperState
    )
    {
        return
            Mathf.Abs(j1) < 2f &&
            Mathf.Abs(j2) < 2f &&
            Mathf.Abs(j3) < 2f &&
            Mathf.Abs(j4) < 2f &&
            gripperState == "open";
    }


    // =====================================================
    // GRAB AFTER FINGERS CLOSE
    // =====================================================

    IEnumerator GrabAfterDelay(
        float delay
    )
    {
        yield return new WaitForSeconds(
            delay
        );


        // -------------------------------------------------
        // CHECK UDP STILL SAYS CLOSED
        // -------------------------------------------------

        string currentGripper;


        lock (dataLock)
        {
            currentGripper =
                gripper;
        }


        if (currentGripper == "closed")
        {
            Debug.Log(
                "UDP: Grabbing object"
            );


            robotController.GrabObject();
        }
        else
        {
            Debug.Log(
                "UDP: Grab cancelled because gripper opened"
            );
        }
    }


    // =====================================================
    // STOP
    // =====================================================

    void OnApplicationQuit()
    {
        running = false;


        if (udpClient != null)
        {
            udpClient.Close();
        }


        if (
            receiveThread != null &&
            receiveThread.IsAlive
        )
        {
            receiveThread.Abort();
        }
    }
}


// =========================================================
// UDP PACKET STRUCTURE
// =========================================================

[System.Serializable]
public class TwinSyncPacket
{
    public double timestamp;

    public float j1;
    public float j2;
    public float j3;
    public float j4;

    public float v1;
    public float v2;
    public float v3;
    public float v4;

    public string gripper;
}