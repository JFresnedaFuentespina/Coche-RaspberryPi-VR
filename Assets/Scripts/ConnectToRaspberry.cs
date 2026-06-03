using System;
using System.IO;
using System.Net;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

public class RaspberryCamera : MonoBehaviour
{
    [Header("UI")]
    public RawImage image;

    [Header("Stream")]
    public string streamUrl = "http://192.168.12.182:8090/?action=stream";

    [Header("Settings")]
    public int targetFPS = 15;

    private Texture2D texture;

    private volatile byte[] currentFrame;
    private readonly object frameLock = new object();

    private Thread streamThread;
    private bool running;

    private float lastFrameTime;

    void Start()
    {
        texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        image.texture = texture;

        running = true;
        streamThread = new Thread(StreamThread);
        streamThread.IsBackground = true;
        streamThread.Start();
    }

    void Update()
    {
        // Limitador de FPS de render
        if (Time.time - lastFrameTime < 1f / targetFPS)
            return;

        byte[] frame = null;

        lock (frameLock)
        {
            if (currentFrame != null)
            {
                frame = currentFrame;
                currentFrame = null; // importante: evita repetir frames
            }
        }

        if (frame != null)
        {
            texture.LoadImage(frame);
            lastFrameTime = Time.time;
        }
    }

    void StreamThread()
    {
        try
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(streamUrl);
            request.Timeout = 5000;
            request.KeepAlive = true;

            using HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            using Stream stream = response.GetResponseStream();

            MemoryStream buffer = new MemoryStream();

            while (running)
            {
                buffer.SetLength(0);

                int b;

                // Buscar inicio JPEG (FFD8)
                while (running && (b = stream.ReadByte()) != -1)
                {
                    if (b == 0xFF && stream.ReadByte() == 0xD8)
                    {
                        buffer.WriteByte(0xFF);
                        buffer.WriteByte(0xD8);
                        break;
                    }
                }

                // Leer hasta fin JPEG (FFD9)
                while (running && (b = stream.ReadByte()) != -1)
                {
                    buffer.WriteByte((byte)b);

                    if (b == 0xFF)
                    {
                        int b2 = stream.ReadByte();
                        buffer.WriteByte((byte)b2);

                        if (b2 == 0xD9)
                            break;
                    }
                }

                // Guardar solo último frame (sin acumulación)
                lock (frameLock)
                {
                    currentFrame = buffer.ToArray();
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Stream error: " + e.Message);
        }
    }

    void OnDestroy()
    {
        running = false;

        if (streamThread != null && streamThread.IsAlive)
            streamThread.Abort();
    }
}