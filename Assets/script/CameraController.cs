using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    [Tooltip("The main camera to control. If not assigned, will use Camera.main")]
    public Camera mainCamera;
    
    [Header("Floor Positions")]
    [Tooltip("Transform representing Floor 0 camera position")]
    public Transform Floor0;
    
    [Tooltip("Transform representing Floor 1 camera position")]
    public Transform Floor1;
    
    [Tooltip("Transform representing Floor 2 camera position")]
    public Transform Floor2;
    
    [Header("Transition Settings")]
    [Tooltip("Enable smooth movement - the camera will move smoothly between floors")]
    public bool useSmoothTransition = true;
    
    [Tooltip("Movement speed - higher values = faster movement (recommended: 2-5)")]
    [Range(0.5f, 10f)]
    public float transitionSpeed = 3f;
    
    [Tooltip("Use curved path for a more natural movement")]
    public bool useCurvedPath = true;
    
    [Tooltip("Curve height - makes the camera rise during movement (recommended: 2-5)")]
    [Range(0f, 10f)]
    public float curveHeight = 3f;
    
    [Header("Manual Camera Control")]
    [Tooltip("Enable manual camera control (WASD or arrow keys)")]
    public bool enableManualControl = true;
    
    [Tooltip("Manual camera movement speed")]
    [Range(1f, 20f)]
    public float manualMoveSpeed = 5f;
    
    [Tooltip("Mouse look sensitivity")]
    [Range(1f, 10f)]
    public float mouseSensitivity = 3f;
    
    [Tooltip("Enable mouse look")]
    public bool enableMouseLook = true;
    
    [Tooltip("Top Down View - الكاميرا تنظر من الأعلى مباشرة للأسفل (عمودية)")]
    public bool isTopDownView = true;
    
    [Header("Room Groups System")]
    [Tooltip("تفعيل نظام Groups للـ Rooms - عند تحريك الكاميرا تتحرك الـ Rooms معها")]
    public bool enableRoomGroups = false;
    
    [Tooltip("قائمة بكل الـ Groups (Map1, Map2, إلخ)")]
    public List<RoomGroup> RoomGroups = new List<RoomGroup>();
    
    [Tooltip("الـ Group النشط حالياً")]
    public int activeGroupIndex = 0;
    
    [Header("Mouse Control for Groups")]
    [Tooltip("تفعيل التحكم بالماوس للانتقال بين Groups")]
    public bool enableMouseGroupControl = true;
    
    [Tooltip("استخدام السحب بالماوس للانتقال (يمين/شمال)")]
    public bool useMouseDrag = true;
    
    [Tooltip("حساسية السحب - قيم أعلى = حساسية أقل")]
    [Range(0.1f, 5f)]
    public float dragSensitivity = 1f;
    
    [Tooltip("استخدام عجلة الماوس للانتقال بين Groups")]
    public bool useMouseWheel = true;
    
    [Tooltip("استخدام النقر على الجانبين للانتقال (يمين الشاشة = Group التالي، يسار = السابق)")]
    public bool useClickToSwitch = false;
    
    [Tooltip("عرض الشاشة للتحكم بالنقر (0 = يسار، 1 = يمين)")]
    [Range(0f, 0.5f)]
    public float screenEdgeWidth = 0.2f;
    
    private bool isMoving = false; // Prevent multiple movements at the same time
    private Vector3 savedPosition; // Save position when switching floors
    private Quaternion savedRotation; // Save rotation when switching floors
    private float verticalRotation = 0f; // Vertical camera rotation
    private Vector3 lastCameraPosition; // Last camera position to track movement
    private Vector3 mouseStartPosition; // Mouse position when starting drag
    private bool isDragging = false; // Is user currently dragging
    private float dragDistance = 0f; // Distance traveled by dragging
    
    private void Start()
    {
        // Auto-find main camera if not assigned
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            
            if (mainCamera == null)
                 mainCamera = FindFirstObjectByType<Camera>();
            
            if (mainCamera == null)
                Debug.LogError("CameraController: No camera found! Please assign a camera or ensure there's a camera tagged 'MainCamera'.");
        }
        
        // Save initial position and rotation
        if (mainCamera != null)
        {
            savedPosition = mainCamera.transform.position;
            savedRotation = mainCamera.transform.rotation;
            lastCameraPosition = mainCamera.transform.position;
            verticalRotation = mainCamera.transform.eulerAngles.x;
            // Convert from 0-360 to -180-180
            if (verticalRotation > 180f)
                verticalRotation -= 360f;
        }
        
        // Initialize Room Groups system
        if (enableRoomGroups)
        {
            InitializeRoomGroups();
        }
    }
    
    /// <summary>
    /// Initialize Room Groups - save initial offsets for each Room
    /// </summary>
    private void InitializeRoomGroups()
    {
        foreach (var group in RoomGroups)
        {
            group.RoomOffsets.Clear();
            
            foreach (var room in group.Rooms)
            {
                if (room != null)
                {
                    group.RoomOffsets.Add(room.position);
                }
            }
            
            // Activate first group by default
            if (RoomGroups.IndexOf(group) == activeGroupIndex)
            {
                group.IsActive = true;
                // Move camera to group position
                if (mainCamera != null)
                {
                    Vector3 camPos = mainCamera.transform.position;
                    camPos.x = group.CameraXPosition;
                    mainCamera.transform.position = camPos;
                    lastCameraPosition = camPos;
                }
            }
        }
    }
    
    private void Update()
    {
        // Mouse control for Groups switching
        if (enableRoomGroups && enableMouseGroupControl && !isMoving)
        {
            HandleMouseGroupControl();
        }
        
        // Manual camera control
        if (enableManualControl && mainCamera != null && !isMoving)
        {
            HandleManualMovement();
            
            if (enableMouseLook && !enableMouseGroupControl)
                HandleMouseLook();
        }
        else
        {
            // Debug messages
            if (!enableManualControl && Time.frameCount % 300 == 0)
                Debug.LogWarning("CameraController: Manual control is disabled! Enable it in Inspector.");
            
            if (mainCamera == null && Time.frameCount % 300 == 0)
                Debug.LogError("CameraController: Main camera is null!");
        }
    }
    
    /// <summary>
    /// Handle mouse control for switching between Groups
    /// </summary>
    private void HandleMouseGroupControl()
    {
        // Mouse drag
        if (useMouseDrag)
        {
            if (Input.GetMouseButtonDown(0)) // Start drag
            {
                mouseStartPosition = Input.mousePosition;
                isDragging = true;
                dragDistance = 0f;
            }
            
            if (Input.GetMouseButton(0) && isDragging) // During drag
            {
                float deltaX = Input.mousePosition.x - mouseStartPosition.x;
                dragDistance += Mathf.Abs(deltaX) * dragSensitivity * Time.deltaTime;
                
                // If distance threshold reached, switch to next/previous group
                if (dragDistance > 100f) // Required drag distance
                {
                    if (deltaX > 0) // Drag right = next group
                    {
                        SwitchToNextGroup();
                    }
                    else if (deltaX < 0) // Drag left = previous group
                    {
                        SwitchToPreviousGroup();
                    }
                    
                    isDragging = false;
                    dragDistance = 0f;
                }
            }
            
            if (Input.GetMouseButtonUp(0)) // End drag
            {
                isDragging = false;
                dragDistance = 0f;
            }
        }
        
        // Mouse wheel
        if (useMouseWheel)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll > 0.1f) // Scroll up = next group
            {
                SwitchToNextGroup();
            }
            else if (scroll < -0.1f) // Scroll down = previous group
            {
                SwitchToPreviousGroup();
            }
        }
        
        // Click on edges
        if (useClickToSwitch && Input.GetMouseButtonDown(0))
        {
            float mouseX = Input.mousePosition.x / Screen.width; // Mouse position as ratio of screen width (0-1)
            
            if (mouseX > (1f - screenEdgeWidth)) // Click on right edge
            {
                SwitchToNextGroup();
            }
            else if (mouseX < screenEdgeWidth) // Click on left edge
            {
                SwitchToPreviousGroup();
            }
        }
    }
    
    /// <summary>
    /// Switch to next group
    /// </summary>
    public void SwitchToNextGroup()
    {
        if (RoomGroups.Count == 0) return;
        
        int nextIndex = activeGroupIndex + 1;
        if (nextIndex >= RoomGroups.Count)
        {
            nextIndex = 0; // Loop back to start
        }
        
        SwitchToGroup(nextIndex);
    }
    
    /// <summary>
    /// Switch to previous group
    /// </summary>
    public void SwitchToPreviousGroup()
    {
        if (RoomGroups.Count == 0) return;
        
        int prevIndex = activeGroupIndex - 1;
        if (prevIndex < 0)
        {
            prevIndex = RoomGroups.Count - 1; // Loop to end
        }
        
        SwitchToGroup(prevIndex);
    }
    
    /// <summary>
    /// Handle manual camera movement (WASD or arrow keys)
    /// </summary>
    private void HandleManualMovement()
    {
        float horizontal = 0f;
        float vertical = 0f;
        
        // Direct key checks
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            horizontal = -1f;
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            horizontal = 1f;
        else
            horizontal = Input.GetAxis("Horizontal");
        
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
            vertical = 1f;
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            vertical = -1f;
        else
            vertical = Input.GetAxis("Vertical");
        
        if (Mathf.Abs(horizontal) > 0.01f || Mathf.Abs(vertical) > 0.01f)
        {
            Vector3 moveDirection;
            
            if (isTopDownView)
            {
                // في Top Down View: الحركة في المستوى الأفقي فقط (X, Z)
                // W/S = للأمام/الخلف (Z axis)
                // A/D = لليسار/اليمين (X axis)
                moveDirection = new Vector3(horizontal, 0f, vertical);
            }
            else
            {
                // في First Person View: الحركة بناءً على اتجاه الكاميرا
                moveDirection = mainCamera.transform.right * horizontal + mainCamera.transform.forward * vertical;
                moveDirection.y = 0f; // إزالة الحركة العمودية
                moveDirection.Normalize();
            }
            
            Vector3 movement = moveDirection * manualMoveSpeed * Time.deltaTime;
            mainCamera.transform.position += movement;
            
            // If Room Groups enabled, move Rooms with camera
            if (enableRoomGroups)
            {
                MoveRoomsWithCamera(movement);
            }
            
            savedPosition = mainCamera.transform.position;
            lastCameraPosition = mainCamera.transform.position;
            
            if (Time.frameCount % 60 == 0)
                Debug.Log($"CameraController: Moving - H:{horizontal:F2}, V:{vertical:F2}, Speed:{manualMoveSpeed}, Pos:{mainCamera.transform.position}");
        }
    }
    
    /// <summary>
    /// Handle mouse look
    /// </summary>
    private void HandleMouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        
        if (Mathf.Abs(mouseX) > 0.01f || Mathf.Abs(mouseY) > 0.01f)
        {
            mainCamera.transform.Rotate(Vector3.up * mouseX);
            
            verticalRotation -= mouseY;
            verticalRotation = Mathf.Clamp(verticalRotation, -90f, 90f);
            
            float currentYRotation = mainCamera.transform.eulerAngles.y;
            
            mainCamera.transform.rotation = Quaternion.Euler(verticalRotation, currentYRotation, 0f);
            
            savedRotation = mainCamera.transform.rotation;
        }
    }
    
    /// <param name="floorIndex">Floor index: 0, 1, or 2</param>
    public void SwitchFloor(int floorIndex)
    {
        if (mainCamera == null)
        {
            Debug.LogError("CameraController: Main camera is not assigned!");
            return;
        }
        
        if (isMoving)
        {
            Debug.Log("CameraController: Camera is already moving, please wait...");
            return;
        }
        
        Transform targetPosition = null;
        
        switch (floorIndex)
        {
            case 0: targetPosition = Floor0; break;
            case 1: targetPosition = Floor1; break;
            case 2: targetPosition = Floor2; break;
            default:
                Debug.LogWarning($"CameraController: Invalid floor index {floorIndex}. Use 0, 1, or 2.");
                return;
        }
        
        if (targetPosition == null)
        {
            Debug.LogWarning($"CameraController: Floor {floorIndex} position is not assigned in Inspector!");
            return;
        }
        
        savedPosition = mainCamera.transform.position;
        savedRotation = mainCamera.transform.rotation;
        
        if (useSmoothTransition)
            StartCoroutine(SmoothMoveCamera(targetPosition));
        else
        {
            mainCamera.transform.position = targetPosition.position;
            mainCamera.transform.rotation = targetPosition.rotation;
            savedPosition = targetPosition.position;
            savedRotation = targetPosition.rotation;
        }
    }
    
    public void ReturnToSavedPosition()
    {
        if (mainCamera == null || isMoving) return;
        
        if (useSmoothTransition)
        {
            GameObject tempTarget = new GameObject("TempReturnTarget");
            tempTarget.transform.position = savedPosition;
            tempTarget.transform.rotation = savedRotation;
            StartCoroutine(SmoothMoveCamera(tempTarget.transform));
            Destroy(tempTarget, 2f);
        }
        else
        {
            mainCamera.transform.position = savedPosition;
            mainCamera.transform.rotation = savedRotation;
        }
    }
    
    private IEnumerator SmoothMoveCamera(Transform target)
    {
        isMoving = true;
        
        Vector3 startPosition = mainCamera.transform.position;
        Quaternion startRotation = mainCamera.transform.rotation;
        Vector3 endPosition = target.position;
        Quaternion endRotation = target.rotation;
        
        float elapsedTime = 0f;
        float journeyLength = Vector3.Distance(startPosition, endPosition);
        if (transitionSpeed <= 0f) transitionSpeed = 3f;
        float journeyTime = journeyLength / transitionSpeed;
        if (journeyTime < 0.1f) journeyTime = 0.5f;
        
        Debug.Log($"CameraController: Moving camera from {startPosition} to {endPosition}, time: {journeyTime}s");
        
        while (elapsedTime < journeyTime)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(elapsedTime / journeyTime);
            float smoothTime = normalizedTime * normalizedTime * (3f - 2f * normalizedTime);
            
            Vector3 currentPosition;
            if (useCurvedPath && curveHeight > 0f)
            {
                Vector3 linearPosition = Vector3.Lerp(startPosition, endPosition, smoothTime);
                float arcHeight = Mathf.Sin(smoothTime * Mathf.PI) * curveHeight;
                currentPosition = linearPosition + Vector3.up * arcHeight;
            }
            else
                currentPosition = Vector3.Lerp(startPosition, endPosition, smoothTime);
            
            Quaternion currentRotation = Quaternion.Lerp(startRotation, endRotation, smoothTime);
            
            if (mainCamera != null)
            {
                mainCamera.transform.position = currentPosition;
                mainCamera.transform.rotation = currentRotation;
            }
            
            yield return null;
        }
        
        if (mainCamera != null)
        {
            mainCamera.transform.position = endPosition;
            mainCamera.transform.rotation = endRotation;
        }
        
        isMoving = false;
        Debug.Log("CameraController: Camera movement completed!");
    }
    
    /// <summary>
    /// Move all Rooms in active group with camera
    /// </summary>
    private void MoveRoomsWithCamera(Vector3 cameraMovement)
    {
        if (activeGroupIndex >= 0 && activeGroupIndex < RoomGroups.Count)
        {
            RoomGroup activeGroup = RoomGroups[activeGroupIndex];
            
            if (activeGroup.IsActive)
            {
                // Move each Room in the group
                for (int i = 0; i < activeGroup.Rooms.Count && i < activeGroup.RoomOffsets.Count; i++)
                {
                    if (activeGroup.Rooms[i] != null)
                    {
                        activeGroup.Rooms[i].position += cameraMovement;
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Switch to a specific group by name
    /// </summary>
    public void SwitchToGroup(string groupName)
    {
        for (int i = 0; i < RoomGroups.Count; i++)
        {
            if (RoomGroups[i].GroupName == groupName)
            {
                SwitchToGroup(i);
                return;
            }
        }
        
        Debug.LogWarning($"CameraController: Group '{groupName}' not found!");
    }
    
    /// <summary>
    /// Switch to a specific group by index
    /// </summary>
    public void SwitchToGroup(int groupIndex)
    {
        if (groupIndex < 0 || groupIndex >= RoomGroups.Count)
        {
            Debug.LogWarning($"CameraController: Invalid group index {groupIndex}!");
            return;
        }
        
        if (isMoving)
        {
            Debug.Log("CameraController: Camera is already moving, please wait...");
            return;
        }
        
        // Deactivate current group
        if (activeGroupIndex >= 0 && activeGroupIndex < RoomGroups.Count)
        {
            RoomGroups[activeGroupIndex].IsActive = false;
        }
        
        // Activate new group
        activeGroupIndex = groupIndex;
        RoomGroup targetGroup = RoomGroups[activeGroupIndex];
        targetGroup.IsActive = true;
        
        // Move camera to group position
        if (mainCamera != null)
        {
            Vector3 targetPosition = mainCamera.transform.position;
            targetPosition.x = targetGroup.CameraXPosition;
            
            if (useSmoothTransition)
            {
                StartCoroutine(SmoothMoveCameraToX(targetPosition.x));
            }
            else
            {
                mainCamera.transform.position = targetPosition;
                lastCameraPosition = targetPosition;
                
                // Move all Rooms in new group
                UpdateRoomsPosition(targetGroup);
            }
        }
        
        Debug.Log($"CameraController: Switched to group '{targetGroup.GroupName}' at X={targetGroup.CameraXPosition}");
    }
    
    /// <summary>
    /// Update Rooms positions in group based on camera position
    /// </summary>
    private void UpdateRoomsPosition(RoomGroup group)
    {
        if (mainCamera == null) return;
        
        float cameraX = mainCamera.transform.position.x;
        float offsetX = cameraX - group.CameraXPosition;
        
        for (int i = 0; i < group.Rooms.Count && i < group.RoomOffsets.Count; i++)
        {
            if (group.Rooms[i] != null)
            {
                Vector3 newPosition = group.RoomOffsets[i];
                newPosition.x += offsetX;
                group.Rooms[i].position = newPosition;
            }
        }
    }
    
    /// <summary>
    /// Smoothly move camera to specific X position
    /// </summary>
    private IEnumerator SmoothMoveCameraToX(float targetX)
    {
        isMoving = true;
        
        float startX = mainCamera.transform.position.x;
        float elapsedTime = 0f;
        float journeyLength = Mathf.Abs(targetX - startX);
        
        if (transitionSpeed <= 0f)
        {
            transitionSpeed = 3f;
        }
        
        float journeyTime = journeyLength / transitionSpeed;
        
        if (journeyTime < 0.1f)
        {
            journeyTime = 0.5f;
        }
        
        RoomGroup activeGroup = RoomGroups[activeGroupIndex];
        
        while (elapsedTime < journeyTime)
        {
            elapsedTime += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(elapsedTime / journeyTime);
            
            // Smooth curve
            float smoothTime = normalizedTime * normalizedTime * (3f - 2f * normalizedTime);
            
            // Update camera X position
            Vector3 currentPos = mainCamera.transform.position;
            currentPos.x = Mathf.Lerp(startX, targetX, smoothTime);
            mainCamera.transform.position = currentPos;
            
            // Update Rooms positions during movement
            float currentX = currentPos.x;
            float offsetX = currentX - activeGroup.CameraXPosition;
            
            for (int i = 0; i < activeGroup.Rooms.Count && i < activeGroup.RoomOffsets.Count; i++)
            {
                if (activeGroup.Rooms[i] != null)
                {
                    Vector3 newPosition = activeGroup.RoomOffsets[i];
                    newPosition.x += offsetX;
                    activeGroup.Rooms[i].position = newPosition;
                }
            }
            
            lastCameraPosition = currentPos;
            yield return null;
        }
        
        // Ensure final position is exact
        Vector3 finalPos = mainCamera.transform.position;
        finalPos.x = targetX;
        mainCamera.transform.position = finalPos;
        lastCameraPosition = finalPos;
        
        // Update Rooms positions to final position
        UpdateRoomsPosition(activeGroup);
        
        isMoving = false;
        Debug.Log($"CameraController: Camera moved to X={targetX}");
    }
    
    // Public methods for UI buttons
    public void SwitchToFloor0() => SwitchFloor(0);
    public void SwitchToFloor1() => SwitchFloor(1);
    public void SwitchToFloor2() => SwitchFloor(2);
}
