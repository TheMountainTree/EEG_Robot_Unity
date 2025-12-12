using UnityEngine;
using UnityEngine.UI;
using ROS2;
using sensor_msgs.msg;
using RosImage = sensor_msgs.msg.Image;

public class ROS2ImageReceiver : MonoBehaviour
{
    public RawImage imageUI;

    private Texture2D texture;
    private ROS2Node node;
    private ISubscription<RosImage> subscription;

    private byte[] latestData;
    private bool newImageReceived = false;
    private int width, height;

    void Start()
    {
        var ros2Unity = GetComponent<ROS2UnityComponent>()
                        ?? FindObjectOfType<ROS2UnityComponent>();

        node = ros2Unity.CreateNode("image_receiver_node");

        subscription = node.CreateSubscription<RosImage>(
            "/fetch_head/rgb/image_raw",
            OnImageReceived
        );
    }

    // ROS callback pro，in which Unity API is not allowed
    void OnImageReceived(RosImage msg)
    {
        if (msg.Encoding != "bgr8")
        {
            Debug.LogWarning("Expected BGR8 encoding");
            return;
        }

        width = (int)msg.Width;
        height = (int)msg.Height;

        if (latestData == null || latestData.Length != msg.Data.Length)
            latestData = new byte[msg.Data.Length];

        // save pics for main thread
        System.Buffer.BlockCopy(msg.Data, 0, latestData, 0, msg.Data.Length);

        newImageReceived = true;
    }

    void Update()
    {
        if (!newImageReceived) return;

        // Unity main thread
        if (texture == null || texture.width != width || texture.height != height)
        {
            texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            imageUI.texture = texture;
        }

        // BGR -> RGB
        int pixelCount = width * height;
        byte[] rgbData = new byte[latestData.Length];

        for (int i = 0; i < pixelCount; i++)
        {
            int idx = i * 3;
            rgbData[idx + 0] = latestData[idx + 2]; // R
            rgbData[idx + 1] = latestData[idx + 1]; // G
            rgbData[idx + 2] = latestData[idx + 0]; // B
        }

        texture.LoadRawTextureData(rgbData);
        texture.Apply();

        newImageReceived = false;
    }

    void OnDestroy()
    {
        subscription?.Dispose();
        (node as System.IDisposable)?.Dispose();
    }
}
