using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class RaspberryCameraVR : MonoBehaviour
{
    public RawImage img;

    string baseUrl = "http://192.168.12.182:8090/?action=snapshot&n=";

    public float fps = 10f;

    private Texture2D texture;
    private int counter = 0;

    void Start()
    {
        texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
        img.texture = texture;

        StartCoroutine(Load());
    }

    IEnumerator Load()
    {
        while (true)
        {
            string url = baseUrl + counter++;

            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log("Imagen recibida: " + req.downloadHandler.data.Length);
                    byte[] data = req.downloadHandler.data;

                    texture.LoadImage(data);
                }
            }

            yield return new WaitForSeconds(1f / fps);
        }
    }
}