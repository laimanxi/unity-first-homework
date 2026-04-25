using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;

public class MediaPipeClient : MonoBehaviour
{
    [SerializeField] private string serverIP = "127.0.0.1";
    [SerializeField] private int serverPort = 5066;
    [SerializeField] private float reconnectInterval = 5.0f;

    // 拖拽赋值：33个关键点的Transform（你只需要用到前几个）
    public Transform[] bodyPoints = new Transform[33];

    // UI 反馈
    public Text countText;      // 显示计数的Text
    public Text feedbackText;   // 显示纠正信息的Text

    // 深蹲计数逻辑
    private int squatCount = 0;
    private bool isSquatting = false;
    private float squatThreshold = -0.2f;   // 髋部Y坐标低于此值算蹲下（根据实际显示调整）

    // Socket通信相关
    private TcpClient socketConnection;
    private Thread clientReceiveThread;
    private bool isConnected = false;
    private string receivedData = "";
    private Dictionary<string, object> poseData = new Dictionary<string, object>();

    void Start()
    {
        ConnectToServer();
    }

    private void ConnectToServer()
    {
        try
        {
            socketConnection = new TcpClient(serverIP, serverPort);
            isConnected = true;
            clientReceiveThread = new Thread(new ThreadStart(ListenForData));
            clientReceiveThread.IsBackground = true;
            clientReceiveThread.Start();
            Debug.Log("Connected to server at " + serverIP + ":" + serverPort);
        }
        catch (Exception e)
        {
            Debug.LogError($"连接服务器失败: {e.Message}，{reconnectInterval}秒后重试");
            isConnected = false;
            Invoke("ConnectToServer", reconnectInterval);
        }
    }

    private void ListenForData()
    {
        try
        {
            byte[] bytes = new byte[4096];
            NetworkStream stream = socketConnection.GetStream();
            StringBuilder messageBuilder = new StringBuilder();
            int length;

            while (isConnected && (length = stream.Read(bytes, 0, bytes.Length)) != 0)
            {
                string incomingData = Encoding.UTF8.GetString(bytes, 0, length);
                messageBuilder.Append(incomingData);
                string message = messageBuilder.ToString();
                int newlineIndex;
                while ((newlineIndex = message.IndexOf('\n')) >= 0)
                {
                    string jsonStr = message.Substring(0, newlineIndex);
                    message = message.Substring(newlineIndex + 1);
                    ProcessMessage(jsonStr);
                }
                messageBuilder = new StringBuilder(message);
            }
        }
        catch (SocketException socketException)
        {
            Debug.LogError($"Socket异常: {socketException.Message}");
        }
        catch (Exception e)
        {
            Debug.LogError($"接收数据出错: {e.Message}");
        }
        finally
        {
            isConnected = false;
            UnityMainThreadDispatcher.Instance().Enqueue(() => Invoke("ConnectToServer", reconnectInterval));
        }
    }

    private void ProcessMessage(string jsonStr)
    {
        try
        {
            var data = JsonConvert.DeserializeObject<Dictionary<string, object>>(jsonStr);
            UnityMainThreadDispatcher.Instance().Enqueue(() =>
            {
                // 创建从关键点名称到索引的映射表（根据你的小球分配）
                Dictionary<string, int> nameToIdx = new Dictionary<string, int>()
                {
                    {"nose", 0},
                    {"left_shoulder", 11}, {"right_shoulder", 12},
                    {"left_elbow", 13}, {"right_elbow", 14},
                    {"left_wrist", 15}, {"right_wrist", 16},
                    {"left_hip", 23}, {"right_hip", 24},
                    {"left_knee", 25}, {"right_knee", 26}
};

                foreach (var kvp in data)
                {
                    string key = kvp.Key;
                    if (nameToIdx.ContainsKey(key))
                    {
                        int idx = nameToIdx[key];
                        if (idx >= 0 && idx < bodyPoints.Length && bodyPoints[idx] != null)
                        {
                            var posDict = JsonConvert.DeserializeObject<Dictionary<string, float>>(kvp.Value.ToString());
                            float x = (posDict["x"] - 0.5f) * 3f;
                            float y = (1f - posDict["y"]) * 2.5f - 1.2f;
                            float z = posDict["z"] * 2f;
                            bodyPoints[idx].localPosition = new Vector3(x, y, z);
                        }
                    }
                }

                // 深蹲检测：取左右髋（索引23和24）的Y坐标平均值
                if (bodyPoints[23] != null && bodyPoints[24] != null)
                {
                    float hipY = (bodyPoints[23].localPosition.y + bodyPoints[24].localPosition.y) / 2f;
                    CheckSquat(hipY);
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogError($"JSON解析错误: {e.Message}\n数据: {jsonStr}");
        }
    }

    private void CheckSquat(float hipY)
    {
        if (hipY < squatThreshold && !isSquatting)
        {
            isSquatting = true;
            feedbackText.text = "蹲下动作 保持";
        }
        else if (hipY >= squatThreshold && isSquatting)
        {
            squatCount++;
            isSquatting = false;
            countText.text = "深蹲次数: " + squatCount;
            feedbackText.text = "很棒！ 起身完成";
            // 可选：播放简单声音
        }
        else if (hipY < squatThreshold && isSquatting)
        {
            // 正在蹲下中，可以提示保持
            feedbackText.text = "保持深蹲姿势";
        }
        else if (hipY >= squatThreshold && !isSquatting && squatCount > 0)
        {
            feedbackText.text = "准备下一次深蹲";
        }
    }

    void OnDestroy()
    {
        isConnected = false;
        if (socketConnection != null) socketConnection.Close();
        if (clientReceiveThread != null) clientReceiveThread.Abort();
    }
}