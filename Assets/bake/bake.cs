using UnityEngine;
using UnityEngine.UI;
using ROS2;
using sensor_msgs.msg;
using RosImage = sensor_msgs.msg.Image;


public class ROS2ImageReceiver_bake : MonoBehaviour
{
    public RawImage imageUI;
    private Texture2D texture;
    private ROS2Node node;
    private ISubscription<RosImage> subscription;

    void Start()
    {
        // 推荐：确保 ROS2UnityComponent 挂在同一 GameObject 上
        var ros2Unity = GetComponent<ROS2UnityComponent>();
        if (ros2Unity == null)
        {
            // 如果不在同一对象，再 fallback 到全局查找
            ros2Unity = FindObjectOfType<ROS2UnityComponent>();
        }

        if (ros2Unity == null || !ros2Unity.Ok())
        {
            Debug.LogError("ROS2UnityComponent not found or not ready!");
            return;
        }

        node = ros2Unity.CreateNode("image_receiver_node");

        // ✅ 使用 RosImage 别名，避免歧义 
        subscription = node.CreateSubscription<RosImage>(
            "/fetch_head/rgb/image_raw",
            OnImageReceived
        );

        Debug.Log("Subscribed to /camera_image");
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

        // 创建或调整纹理
        if (texture == null || texture.width != width || texture.height != height)
        {
            texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            imageUI.texture = texture;
        }

        // 获取原始 BGR 数据
        byte[] bgrData = msg.Data;
        byte[] rgbData = new byte[bgrData.Length];

        // BGR -> RGB: 每3个字节一组，交换第0和第2字节（B<->R）
        for (int i = 0; i < pixelCount; i++)
        {
            int srcIndex = i * 3;
            rgbData[srcIndex + 0] = bgrData[srcIndex + 2]; // R = B
            rgbData[srcIndex + 1] = bgrData[srcIndex + 1]; // G = G
            rgbData[srcIndex + 2] = bgrData[srcIndex + 0]; // B = R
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

        // ✅ 关键：销毁节点（如果 ros2cs 支持）
        if (node != null)
        {
            // 注意：某些版本的 ros2cs 不提供 Dispose()，但可以设为 null 并依赖 GC
            // 如果 ROS2Node 实现了 IDisposable，就调用它
            (node as System.IDisposable)?.Dispose();
            node = null;
        }
    }
}