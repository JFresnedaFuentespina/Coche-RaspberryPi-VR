using System;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.XR;

public class RobotTCPClientVR : MonoBehaviour
{
    public string ip = "192.168.12.182";
    public int port = 12345;

    public int moveSpeed = 50;
    public int turnSpeed = 35;

    public int cameraValue = 50;
    public int cameraStep = 10;
    public int cameraMin = 0;
    public int cameraMax = 100;

    public float sendRate = 0.1f;

    private TcpClient client;
    private NetworkStream stream;

    private float timer;

    private string lastMove = "";
    private string lastTurn = "";
    private string lastCamera = "";
    private bool lastAButton = false;

    void Start()
    {
        Connect();
    }

    void Connect()
    {
        try
        {
            client = new TcpClient();
            client.Connect(ip, port);
            stream = client.GetStream();
            Debug.Log("TCP conectado VR");
        }
        catch (Exception e)
        {
            Debug.LogError("TCP error: " + e.Message);
        }
    }

    void Update()
    {
        if (stream == null) return;

        timer += Time.deltaTime;
        if (timer < sendRate) return;
        timer = 0f;

        HandleVRInput();
    }

    void HandleVRInput()
    {
        // ---------------- LEFT CONTROLLER (MOVEMENT) ----------------
        InputDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

        left.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 leftStick);

        string moveCommand = "";
        string turnCommand = "";
        string cameraCommand = "";

        // MOVIMIENTO (stick izquierdo Y)
        if (leftStick.y > 0.2f)
            moveCommand = $"Move Forward{moveSpeed}";
        else if (leftStick.y < -0.2f)
            moveCommand = $"Move Backward{moveSpeed}";
        else
            moveCommand = "Move Stop";

        // ---------------- RIGHT CONTROLLER ----------------
        InputDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        right.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 rightStick);

        // GIRO (stick derecho X)
        if (rightStick.x > 0.2f)
            turnCommand = $"Turn Right{turnSpeed}";
        else if (rightStick.x < -0.2f)
            turnCommand = $"Turn Left{turnSpeed}";
        else
            turnCommand = "Turn Center90";

        right.TryGetFeatureValue(CommonUsages.primaryButton, out bool aButton);

        // Se acaba de pulsar
        if (aButton && !lastAButton)
        {
            SendRaw("Buzzer Alarm1");
        }

        // Se acaba de soltar
        if (!aButton && lastAButton)
        {
            SendRaw("Buzzer Alarm");
        }

        lastAButton = aButton;

        // ---------------- CAMERA (triggers o grip opcional) ----------------

        // ---------------- CÁMARA (GATILLOS) ----------------

        InputDevice leftInput = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        InputDevice rightInput = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        leftInput.TryGetFeatureValue(CommonUsages.triggerButton, out bool leftTrigger);
        rightInput.TryGetFeatureValue(CommonUsages.triggerButton, out bool rightTrigger);

        if (leftTrigger)
        {
            cameraValue += cameraStep;
            cameraValue = Mathf.Clamp(cameraValue, cameraMin, cameraMax);

            cameraCommand = $"Camera Left{cameraValue}";
        }
        else if (rightTrigger)
        {
            cameraValue -= cameraStep;
            cameraValue = Mathf.Clamp(cameraValue, cameraMin, cameraMax);

            cameraCommand = $"Camera Left{cameraValue}";
        }
        else
        {
            cameraCommand = "Camera Stop";
        }
        // ---------------- SEND ----------------
        Send(moveCommand, ref lastMove);
        Send(turnCommand, ref lastTurn);
        Send(cameraCommand, ref lastCamera);
    }

    void Send(string msg, ref string last)
    {
        try
        {
            if (stream == null) return;

            if (msg == last) return;
            last = msg;

            byte[] data = Encoding.UTF8.GetBytes(msg + ">");
            stream.Write(data, 0, data.Length);

            Debug.Log("Sent: " + msg);
        }
        catch (Exception e)
        {
            Debug.LogError("Send error: " + e.Message);
        }
    }
    void SendRaw(string msg)
    {
        try
        {
            if (stream == null) return;

            byte[] data = Encoding.UTF8.GetBytes(msg + ">");
            stream.Write(data, 0, data.Length);

            Debug.Log("Sent: " + msg);
        }
        catch (Exception e)
        {
            Debug.LogError("Send error: " + e.Message);
        }
    }

    void OnApplicationQuit()
    {
        stream?.Close();
        client?.Close();
    }
}