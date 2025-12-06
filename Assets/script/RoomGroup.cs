using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RoomGroup
{
    [Tooltip("The name of the group (e.g., Map1, Map2)")]
    public string GroupName;
    
    [Tooltip("The camera's X position when focusing on this group")]
    public float CameraXPosition;
    
    [Tooltip("List of all Rooms (Transforms) belonging to this group")]
    public List<Transform> Rooms = new List<Transform>();
    
    [Tooltip("The initial positional offset for each Room (used to restore relative positions)")]
    public List<Vector3> RoomOffsets = new List<Vector3>();
    
    [Tooltip("Is this group currently active?")]
    public bool IsActive = false;
}