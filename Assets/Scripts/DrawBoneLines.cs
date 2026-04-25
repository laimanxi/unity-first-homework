using System.Collections.Generic;
using UnityEngine;

public class DrawBoneLines : MonoBehaviour
{
    public Transform bodyRoot;  // 拖拽 BodyPoints 物体
    private LineRenderer lineRenderer;

    // 定义需要连接的骨骼对（起始物体名，结束物体名）
    private List<(string, string)> bonePairs = new List<(string, string)>
    {
        ("left_shoulder", "left_elbow"),
        ("left_elbow", "left_wrist"),
        ("right_shoulder", "right_elbow"),
        ("right_elbow", "right_wrist"),
        ("left_shoulder", "right_shoulder"),
        ("left_shoulder", "left_hip"),
        ("right_shoulder", "right_hip"),
        ("left_hip", "right_hip"),
        ("left_hip", "left_knee"),
        ("right_hip", "right_knee"),
        ("left_knee", "left_ankle"),    // 如果你没有 left_ankle 小球，可以删除这一行
        ("right_knee", "right_ankle")   // 同理
    };

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            Debug.LogError("请添加 LineRenderer 组件");
            return;
        }
        // 设置线条顶点数量 = 骨骼对数 * 2
        lineRenderer.positionCount = bonePairs.Count * 2;
    }

    void Update()
    {
        if (bodyRoot == null) return;

        int idx = 0;
        foreach (var pair in bonePairs)
        {
            Transform start = bodyRoot.Find(pair.Item1);
            Transform end = bodyRoot.Find(pair.Item2);
            if (start != null && end != null)
            {
                lineRenderer.SetPosition(idx, start.position);
                lineRenderer.SetPosition(idx + 1, end.position);
            }
            idx += 2;
        }
    }
}