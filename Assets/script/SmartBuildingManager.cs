using System.Collections.Generic;
using UnityEngine;

public class SmartBuildingManager : MonoBehaviour
{
    [Header("All Floors in the Building")]
    public List<Floor> Floors = new List<Floor>();

    [Header("Line Renderer Settings")]
    public float LineWidth = 0.2f;
    public Color PathColor = Color.cyan;

    private LineRenderer line;

    void Start()
    {
        // إعداد خط واحد فقط يرسم المسارات
        line = gameObject.AddComponent<LineRenderer>();
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startWidth = LineWidth;
        line.endWidth = LineWidth;
        line.startColor = PathColor;
        line.endColor = PathColor;
        line.positionCount = 0;
    }

    // يرسم Path بين نقطتين
    public void DrawPath(Transform A, Transform B)
    {
        line.positionCount = 2;
        line.SetPosition(0, A.position);
        line.SetPosition(1, B.position);
    }

    // ترسمي Path بين غرفتين بالاسم
    public void DrawRoomPath(string roomA, string roomB)
    {
        Transform A = FindRoom(roomA);
        Transform B = FindRoom(roomB);

        if (A == null || B == null)
        {
            Debug.LogWarning("Room not found");
            return;
        }

        DrawPath(A, B);
    }

    // يبحث عن غرفة في كل الأدوار
    public Transform FindRoom(string roomName)
    {
        foreach (var floor in Floors)
        {
            foreach (var room in floor.Rooms)
            {
                if (room.RoomName == roomName)
                    return room.Point;
            }
        }
        return null;
    }
}
