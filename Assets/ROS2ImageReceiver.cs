using UnityEngine;
using UnityEngine.UI;
using ROS2;
using sensor_msgs.msg;
using RosImage = sensor_msgs.msg.Image;

/// <summary>
/// ROS2 Image Receiver component for displaying camera feed on UI
/// </summary>
public class ROS2ImageReceiver : MonoBehaviour
{
    public RawImage imageUI;
    private Texture2D texture;
    private ROS2Node node;
    private ISubscription<RosImage> subscription;

    void Start()
    {
        var ros2Unity = GetComponent<ROS2UnityComponent>();
        if (ros2Unity == null)
        {
            ros2Unity = FindObjectOfType<ROS2UnityComponent>();
        }

        if (ros2Unity == null || !ros2Unity.Ok())
        {
            Debug.LogError("ROS2UnityComponent not found or not ready!");
            return;
        }

        node = ros2Unity.CreateNode("image_receiver_node");

        subscription = node.CreateSubscription<RosImage>(
            "/fetch_head/rgb/image_raw",
            OnImageReceived
        );

        Debug.Log("Subscribed to /fetch_head/rgb/image_raw");
    }

    void OnImageReceived(RosImage msg)
    {
        if (msg.Encoding != "bgr8")
        {
            Debug.LogWarning($"Unsupported image encoding: {msg.Encoding}. Expected 'bgr8'.");
            return;
        }

        int width = (int)msg.Width;
        int height = (int)msg.Height;
        int pixelCount = width * height;

        if (texture == null || texture.width != width || texture.height != height)
        {
            texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            if (imageUI != null)
            {
                imageUI.texture = texture;
            }
        }

        byte[] bgrData = msg.Data;
        byte[] rgbData = new byte[bgrData.Length];

        for (int i = 0; i < pixelCount; i++)
        {
            int srcIndex = i * 3;
            rgbData[srcIndex + 0] = bgrData[srcIndex + 2];
            rgbData[srcIndex + 1] = bgrData[srcIndex + 1];
            rgbData[srcIndex + 2] = bgrData[srcIndex + 0];
        }

        texture.LoadRawTextureData(rgbData);
        texture.Apply();
    }

    void OnDestroy()
    {
        if (subscription != null)
        {
            subscription.Dispose();
            subscription = null;
        }
    }
}
