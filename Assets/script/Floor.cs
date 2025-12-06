using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Floor
{
    public string FloorName;       // اسم الدور
    public List<Room> Rooms;       // كل الأوض اللي في الدور
}
