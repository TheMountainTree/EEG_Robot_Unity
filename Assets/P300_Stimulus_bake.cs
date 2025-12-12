using UnityEngine;
using UnityEngine.UI;
using ROS2;
using sensor_msgs.msg;
using RosImage = sensor_msgs.msg.Image;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Net;

public class ROS2P300ImageStimulator2 : MonoBehaviour
{
    public RawImage[] imageUIs;      
    public UnityEngine.UI.Image[] frameUIs;         
    public GameObject stimulusPanel; // 拖拽 StimulusPanel 到这里

    public int stimRounds = 3;
    public float flashDuration = 0.1f;
    public float interFlashInterval = 0.075f;

    // === UDP Trigger Settings (替代 COM) ===
    public string udpTargetIP = "192.168.10.3"; // 接收端的 IP 地址
    public int udpTargetPort = 9999;             // 接收端监听的 UDP 端口

    private UdpClient udpSender;

    private GameObject[] stimulusCells;

    private ROS2Node node;
    private ISubscription<RosImage> subscription;
    private byte[] latestData;
    private bool newImageReceived = false;
    private int width, height;
    private Texture2D texture;

    private readonly int[][] rows = new int[][] {
        new int[] {0, 1, 2},
        new int[] {3, 4, 5}
    };

    private readonly int[][] cols = new int[][] {
        new int[] {0, 3},
        new int[] {1, 4},
        new int[] {2, 5}
    };

    void Start()
    {
         if (stimulusPanel == null || imageUIs == null || frameUIs == null)
        {
            Debug.LogError("请在 Inspector 中为 imageUIs、frameUIs 和 stimulusPanel 赋值！");
            enabled = false;
            return;
        }

        // 确保初始隐藏
        stimulusPanel.SetActive(false);

        // 初始化 frame 为透明
        SetAllFramesAlpha(0f);
        
                      
        // 初始化 UDP 发送器
        try
        {
            udpSender = new UdpClient();
            Debug.Log($"UDP sender initialized to {udpTargetIP}:{udpTargetPort}");
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to initialize UDP client: " + e.Message);
            udpSender = null;
        }

        var ros2Unity = GetComponent<ROS2UnityComponent>() ??
                        FindObjectOfType<ROS2UnityComponent>();
        node = ros2Unity.CreateNode("p300_image_receiver");
        var imageQos = new QualityOfServiceProfile();
        imageQos.SetHistory(HistoryPolicy.QOS_POLICY_HISTORY_KEEP_LAST, 10);
        imageQos.SetReliability(ReliabilityPolicy.QOS_POLICY_RELIABILITY_BEST_EFFORT);
        subscription = node.CreateSubscription<RosImage>(
            "/image_seg",
            OnImageReceived,
            imageQos
        );
    }


    void OnImageReceived(RosImage msg)
    {
        if (msg.Encoding != "bgr8")
        {
            Debug.LogWarning("Expected BGR8 encoding");
            return;
        }
        width = (int)msg.Width;
        height = (int)msg.Height;
        Debug.LogWarning($"got image with width {width} and height {height}");
        if (latestData == null || latestData.Length != msg.Data.Length)
            latestData = new byte[msg.Data.Length];
        System.Buffer.BlockCopy(msg.Data, 0, latestData, 0, msg.Data.Length);
        newImageReceived = true;
        Debug.Log($"newImageReceived {newImageReceived}");
    }

    void Update()
    {
        if (!newImageReceived) return;

        if (stimulusPanel != null)
        {
            stimulusPanel.SetActive(true); // 显示面板
            Debug.Log("StimulusPanel show");
        }

        if (texture == null || texture.width != width || texture.height != height)
        {
            texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        }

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

        for (int i = 0; i < 4 && i < imageUIs.Length; i++)
        {
            frameUIs[0].color = Color.red;
            imageUIs[i].texture = texture;
        }

        // 显示面板
        stimulusPanel.SetActive(true);

        StopAllCoroutines();
        StartCoroutine(P300RowColumnFlashing());

        newImageReceived = false;
    }

    IEnumerator P300RowColumnFlashing()
    {
        List<int[]> sequence = new List<int[]>();
        for (int r = 0; r < rows.Length; r++) sequence.Add(rows[r]);
        for (int c = 0; c < cols.Length; c++) sequence.Add(cols[c]);

        for (int round = 0; round < stimRounds; round++)
        {
            List<int[]> shuffledSeq = new List<int[]>(sequence);
            ShuffleList(shuffledSeq);
            
            foreach (var group in shuffledSeq)
            {
                int triggerId = GetTriggerId(group);
                Debug.Log($"Flashing group: [{string.Join(", ", group)}]");
                // === 通过 UDP 发送 triggerId ===
                if (udpSender != null)
                {
                    try
                    {
                        byte[] data = new byte[] { (byte)triggerId }; // 只发一个字节
                        udpSender.Send(data, data.Length, udpTargetIP, udpTargetPort);
                        // Debug.Log($"Sent UDP trigger: {triggerId} to {udpTargetIP}:{udpTargetPort}");
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError("UDP send failed: " + e.Message);
                    }
                }

                SetAllFramesAlpha(0.1f);
                foreach (int idx in group)
                {
                    if (idx < frameUIs.Length)
                        frameUIs[idx].color = new Color(1, 1, 1, 1);
                }

                yield return new WaitForSeconds(flashDuration);

                SetAllFramesAlpha(0.1f);

                yield return new WaitForSeconds(interFlashInterval);
            }
        }

        SetAllFramesAlpha(0f);
    }

    void SetAllFramesAlpha(float alpha)
    {
        for (int i = 0; i < frameUIs.Length; i++)
        {
            frameUIs[i].color = new Color(1, 1, 1, alpha);
        }
    }

    int GetTriggerId(int[] group)
    {
        for (int i = 0; i < rows.Length; i++)
        {
            if (ArraysEqual(group, rows[i])) return i + 1;
        }
        for (int i = 0; i < cols.Length; i++)
        {
            if (ArraysEqual(group, cols[i])) return rows.Length + i + 1;
        }
        return 0;
    }

    bool ArraysEqual(int[] a, int[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    void OnDestroy()
    {
        subscription?.Dispose();
        (node as System.IDisposable)?.Dispose();
        udpSender?.Close(); // 关闭 UDP
    }
}