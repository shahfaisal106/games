using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float paddingPercent = 0.1f; // 10% padding around the grid
    [SerializeField] private float defaultOrthographicSize = 10.0f; // Default size for small grids (width <= 8)
    [SerializeField] private int smallGridThreshold = 8; // Grid width threshold for using default size
    
    [Header("Zoom Settings")]
    [SerializeField] private float[] zoomLevels = new float[] { 1.0f, 1.5f, 2.0f }; // Zoom levels (1x, 1.5x, 2x)
    [SerializeField] private float zoomTransitionDuration = 0.3f; // Duration of zoom animation
    [SerializeField] private int minGridSizeForZoom = 8; // Minimum grid size to enable zoom
    [SerializeField] private KeyCode zoomKey = KeyCode.Z; // Key to cycle through zoom levels
    
    [Header("Drag Settings")]
    [SerializeField] [Range(0.1f, 10.0f)] [Tooltip("Tốc độ di chuyển camera khi drag (1.0 = bình thường, >1.0 = nhanh hơn, <1.0 = chậm hơn). Điều chỉnh để thay đổi tốc độ drag")]
    private float dragSpeed = 2.0f; // Drag speed multiplier (controls how fast camera moves when dragging)
    [SerializeField] private float dragMovementThreshold = 0.5f; // Minimum mouse movement (in world units) to consider as drag
    [SerializeField] private float tapTimeThreshold = 0.2f; // Maximum time for quick tap (200ms)
    [SerializeField] [Range(1f, 30f)] [Tooltip("Độ mượt của camera khi drag (cao hơn = mượt hơn nhưng phản hồi chậm hơn)")]
    private float dragSmoothing = 10f; // Smoothing factor for camera drag (higher = smoother but slower response)
    [SerializeField] [Range(0f, 10f)] [Tooltip("Phạm vi drag X khi camera view lớn hơn grid (0 = không drag, 0.5 = 50% grid width, 1.0 = 100% grid width, >1.0 = lớn hơn grid)")]
    private float dragRangeX = 0.5f; // Drag range multiplier for X axis when camera view is larger than grid
    [SerializeField] [Range(0f, 2f)] [Tooltip("Phạm vi drag Y khi camera view lớn hơn grid (0 = không drag, 0.5 = 50% grid height, 1.0 = 100% grid height, >1.0 = lớn hơn grid)")]
    private float dragRangeY = 0.5f; // Drag range multiplier for Y axis when camera view is larger than grid
    
    private float originalCameraSize;
    private Vector3 originalCameraPosition;
    private int currentZoomLevelIndex = 0; // Current zoom level (0 = 1x, 1 = 1.5x, 2 = 2x)
    private bool canZoom = false;
    
    private bool isZooming = false;
    
    // Pinch zoom tracking variables
    private float lastPinchDistance = 0f; // Last pinch distance for mobile zoom
    private bool isPinching = false; // Is currently pinching
    
    // Input tracking variables
    private bool isMouseDown = false; // Is mouse currently pressed
    private float mouseDownTime = 0f; // Time when mouse was pressed
    private Vector3 mouseDownPosition; // Mouse position when pressed (world space)
    private Vector3 cameraStartPosition; // Camera position when mouse pressed
    
    // Drag state
    private bool isDragging = false; // Currently dragging
    private bool hasDragged = false; // Has dragged during this mouse press
    private Vector3 targetCameraPosition; // Target position for smooth camera movement
    private Vector3 lastMousePosition; // Last mouse position for delta calculation
    
    private Bounds gridBounds;
    private bool hasBounds = false;
    
    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = GetComponent<Camera>();
        }
        
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
    }
    
    private void Update()
    {
        // Handle zoom key input
        if (canZoom && !isZooming && Input.GetKeyDown(zoomKey))
        {
            CycleZoom();
        }
        
        // Handle mouse scroll wheel zoom (Editor/Desktop)
        if (canZoom && !isZooming)
        {
            HandleMouseScrollZoom();
        }
        
        // Handle pinch zoom (Mobile)
        if (canZoom && !isZooming)
        {
            HandlePinchZoom();
        }
        
        // Handle drag when not at original zoom level
        if (currentZoomLevelIndex > 0 && !isZooming)
        {
            HandleDrag();
            
            // Smooth camera movement towards target position
            if (isDragging)
            {
                SmoothCameraToTarget();
            }
        }
        else
        {
            // Track mouse input even when not zoomed (for tap detection in BoardManager)
            // Only track if not pinching (to avoid conflicts)
            if (!isPinching && Input.GetMouseButtonDown(0))
            {
                isMouseDown = true;
                mouseDownTime = Time.time;
                // Use mainCamera and set Z to camera's distance from world plane
                Vector3 mousePos = Input.mousePosition;
                mousePos.z = mainCamera.nearClipPlane + (mainCamera.farClipPlane - mainCamera.nearClipPlane) * 0.5f;
                mouseDownPosition = mainCamera.ScreenToWorldPoint(mousePos);
                hasDragged = false;
            }
            
            if (Input.GetMouseButtonUp(0) && isMouseDown)
            {
                isMouseDown = false;
            }
        }
    }
    
    /// <summary>
    /// Initialize camera to fit the entire grid
    /// Called after BoardManager finishes spawning nodes
    /// </summary>
    /// <param name="gridWidth">Width of the grid in grid units</param>
    /// <param name="gridHeight">Height of the grid in grid units</param>
    /// <param name="nodeSpacing">Spacing between nodes</param>
    /// <param name="gridOffset">Grid offset from center</param>
    public void InitCamera(int gridWidth, int gridHeight, float nodeSpacing, Vector3 gridOffset)
    {
        if (mainCamera == null)
        {
            Debug.LogError("Main camera not found!");
            return;
        }
        
        float targetSize;
        
        // If grid is small (width <= threshold), use default size
        if (gridWidth <= smallGridThreshold)
        {
            targetSize = defaultOrthographicSize;
        }
        else
        {
            // Calculate the world size of the grid
            float gridWorldWidth = (gridWidth - 1) * nodeSpacing;
            float gridWorldHeight = (gridHeight - 1) * nodeSpacing;
            
            // Add padding
            float paddedWidth = gridWorldWidth * (1 + paddingPercent);
            float paddedHeight = gridWorldHeight * (1 + paddingPercent);
            
            // Get camera aspect ratio
            float screenAspect = (float)Screen.width / (float)Screen.height;
            
            // Calculate required orthographic size
            // Orthographic size is half the height that the camera can see
            float requiredHeightSize = paddedHeight / 2f;
            float requiredWidthSize = paddedWidth / (2f * screenAspect);
            
            // Use the larger size to ensure entire grid is visible
            targetSize = Mathf.Max(requiredHeightSize, requiredWidthSize);
        }
        
        // Set camera orthographic size
        mainCamera.orthographicSize = targetSize;
        
        // Position camera at grid center
        Vector3 cameraPosition = new Vector3(
            gridOffset.x,
            gridOffset.y,
            mainCamera.transform.position.z
        );
        mainCamera.transform.position = cameraPosition;
        
        // Store original values
        originalCameraSize = targetSize;
        originalCameraPosition = cameraPosition;
        
        // Calculate grid bounds for drag limits
        CalculateGridBounds(gridWidth, gridHeight, nodeSpacing, gridOffset);
        
        // Enable zoom if grid is large enough
        canZoom = gridWidth >= minGridSizeForZoom && gridHeight >= minGridSizeForZoom;
        currentZoomLevelIndex = 0; // Start at 1x zoom
        
        // Initialize input tracking states
        isMouseDown = false;
        mouseDownTime = 0f;
        isDragging = false;
        hasDragged = false;
        
        string sizeInfo = gridWidth <= smallGridThreshold ? $"Default {defaultOrthographicSize}" : $"Calculated";
        Debug.Log($"Camera initialized: Size={targetSize} ({sizeInfo}), Position={cameraPosition}, Grid={gridWidth}x{gridHeight}, CanZoom={canZoom}");
    }
    
    /// <summary>
    /// Initialize camera with custom bounds
    /// </summary>
    /// <param name="bounds">World bounds to fit in camera</param>
    public void InitCameraWithBounds(Bounds bounds)
    {
        if (mainCamera == null)
        {
            Debug.LogError("Main camera not found!");
            return;
        }
        
        // Add padding to bounds
        Vector3 paddedSize = bounds.size * (1 + paddingPercent);
        
        // Get camera aspect ratio
        float screenAspect = (float)Screen.width / (float)Screen.height;
        
        // Calculate required orthographic size
        float requiredHeightSize = paddedSize.y / 2f;
        float requiredWidthSize = paddedSize.x / (2f * screenAspect);
        
        // Use the larger size to ensure entire bounds is visible
        float targetSize = Mathf.Max(requiredHeightSize, requiredWidthSize);
        
        // Set camera orthographic size
        mainCamera.orthographicSize = targetSize;
        
        // Position camera at bounds center
        Vector3 cameraPosition = new Vector3(
            bounds.center.x,
            bounds.center.y,
            mainCamera.transform.position.z
        );
        mainCamera.transform.position = cameraPosition;
        
        Debug.Log($"Camera initialized with bounds: Size={targetSize}, Center={bounds.center}");
    }
    
    /// <summary>
    /// Set camera padding percent
    /// </summary>
    public void SetPadding(float padding)
    {
        paddingPercent = Mathf.Clamp(padding, 0f, 1f);
    }
    
    /// <summary>
    /// Get current camera padding
    /// </summary>
    public float GetPadding()
    {
        return paddingPercent;
    }
    
    /// <summary>
    /// Set drag speed
    /// </summary>
    public void SetDragSpeed(float speed)
    {
        dragSpeed = Mathf.Clamp(speed, 0.1f, 10.0f);
    }
    
    /// <summary>
    /// Get drag speed
    /// </summary>
    public float GetDragSpeed()
    {
        return dragSpeed;
    }
    
    /// <summary>
    /// Set drag sensitivity (legacy method - now uses dragSpeed)
    /// </summary>
    public void SetDragSensitivity(float sensitivity)
    {
        dragSpeed = Mathf.Clamp(sensitivity, 0.1f, 10.0f);
    }
    
    /// <summary>
    /// Get drag sensitivity (legacy method - now returns dragSpeed)
    /// </summary>
    public float GetDragSensitivity()
    {
        return dragSpeed;
    }
    
    /// <summary>
    /// Handle mouse scroll wheel zoom (Editor/Desktop)
    /// </summary>
    private void HandleMouseScrollZoom()
    {
        if (!canZoom || isZooming || zoomLevels.Length == 0)
        {
            return;
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        
        if (scroll > 0f)
        {
            // Scroll up - zoom in
            ZoomIn();
        }
        else if (scroll < 0f)
        {
            // Scroll down - zoom out
            ZoomOut();
        }
    }
    
    /// <summary>
    /// Handle pinch zoom (Mobile - 2 finger gesture)
    /// </summary>
    private void HandlePinchZoom()
    {
        if (!canZoom || isZooming || zoomLevels.Length == 0)
        {
            return;
        }

        // Check if we have exactly 2 touches
        if (Input.touchCount == 2)
        {
            Touch touchZero = Input.GetTouch(0);
            Touch touchOne = Input.GetTouch(1);

            // Calculate distance between two touches
            Vector2 touchZeroPrevPos = touchZero.position - touchZero.deltaPosition;
            Vector2 touchOnePrevPos = touchOne.position - touchOne.deltaPosition;
            
            float prevDistance = Vector2.Distance(touchZeroPrevPos, touchOnePrevPos);
            float currentDistance = Vector2.Distance(touchZero.position, touchOne.position);
            
            float deltaDistance = currentDistance - prevDistance;

            // If this is the first frame of pinch, initialize
            if (!isPinching)
            {
                isPinching = true;
                lastPinchDistance = currentDistance;
                return;
            }

            // Calculate zoom change threshold (to avoid too sensitive zoom)
            float zoomThreshold = Screen.height * 0.05f; // 5% of screen height

            if (Mathf.Abs(deltaDistance) > zoomThreshold)
            {
                if (deltaDistance > 0)
                {
                    // Pinch out - zoom in
                    ZoomIn();
                    lastPinchDistance = currentDistance;
                }
                else
                {
                    // Pinch in - zoom out
                    ZoomOut();
                    lastPinchDistance = currentDistance;
                }
            }
        }
        else
        {
            // Reset pinch state when not pinching
            isPinching = false;
            lastPinchDistance = 0f;
        }
    }
    
    /// <summary>
    /// Cycle through zoom levels (1x -> 1.5x -> 2x -> 1x)
    /// </summary>
    public void CycleZoom()
    {
        if (!canZoom || isZooming || zoomLevels.Length == 0)
        {
            return;
        }
        
        // Move to next zoom level
        currentZoomLevelIndex = (currentZoomLevelIndex + 1) % zoomLevels.Length;
        
        float zoomLevel = zoomLevels[currentZoomLevelIndex];
        float targetSize = originalCameraSize / zoomLevel; // Divide to zoom in (smaller orthographic size = closer view)
        
        Vector3 targetPosition;
        
        // If returning to 1x (original), reset position
        if (currentZoomLevelIndex == 0)
        {
            targetPosition = originalCameraPosition;
            isDragging = false; // Reset drag state
        }
        else
        {
            // Keep current position when zooming in
            targetPosition = mainCamera.transform.position;
        }
        
        StartCoroutine(SmoothZoom(mainCamera.orthographicSize, targetSize, mainCamera.transform.position, targetPosition));
        
        Debug.Log($"Cycling to zoom level {zoomLevel}x (index {currentZoomLevelIndex})");
    }
    
    /// <summary>
    /// Smooth zoom transition using coroutine
    /// </summary>
    private IEnumerator SmoothZoom(float fromSize, float toSize, Vector3 fromPosition, Vector3 toPosition)
    {
        isZooming = true;
        float elapsedTime = 0f;
        
        while (elapsedTime < zoomTransitionDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / zoomTransitionDuration;
            
            // Smooth interpolation using ease in-out
            t = Mathf.SmoothStep(0f, 1f, t);
            
            mainCamera.orthographicSize = Mathf.Lerp(fromSize, toSize, t);
            mainCamera.transform.position = Vector3.Lerp(fromPosition, toPosition, t);
            
            yield return null;
        }
        
        // Ensure final values are exact
        mainCamera.orthographicSize = toSize;
        mainCamera.transform.position = toPosition;
        
        isZooming = false;
    }
    
    /// <summary>
    /// Check if camera can zoom
    /// </summary>
    public bool CanZoom()
    {
        return canZoom;
    }
    
    /// <summary>
    /// Check if currently zoomed in (not at 1x)
    /// </summary>
    public bool IsZoomedIn()
    {
        return currentZoomLevelIndex > 0;
    }
    
    /// <summary>
    /// Get current zoom level
    /// </summary>
    public float GetCurrentZoomLevel()
    {
        if (zoomLevels.Length == 0 || currentZoomLevelIndex >= zoomLevels.Length)
        {
            return 1.0f;
        }
        return zoomLevels[currentZoomLevelIndex];
    }
    
    /// <summary>
    /// Get current zoom level index
    /// </summary>
    public int GetCurrentZoomLevelIndex()
    {
        return currentZoomLevelIndex;
    }
    
    /// <summary>
    /// Set zoom levels array
    /// </summary>
    public void SetZoomLevels(float[] levels)
    {
        if (levels != null && levels.Length > 0)
        {
            zoomLevels = levels;
            currentZoomLevelIndex = 0;
        }
    }

    /// <summary>
    /// Zoom in to next level
    /// </summary>
    public void ZoomIn()
    {
        if (!canZoom || isZooming || zoomLevels.Length == 0)
        {
            return;
        }

        // Check if already at max zoom
        if (currentZoomLevelIndex >= zoomLevels.Length - 1)
        {
            return; // Already at maximum zoom
        }

        // Move to next zoom level
        currentZoomLevelIndex++;

        float zoomLevel = zoomLevels[currentZoomLevelIndex];
        float targetSize = originalCameraSize / zoomLevel;

        // Keep current position when zooming in
        Vector3 targetPosition = mainCamera.transform.position;

        StartCoroutine(SmoothZoom(mainCamera.orthographicSize, targetSize, mainCamera.transform.position, targetPosition));

        Debug.Log($"Zooming in to level {zoomLevel}x (index {currentZoomLevelIndex})");
    }

    /// <summary>
    /// Zoom out to previous level
    /// </summary>
    public void ZoomOut()
    {
        if (!canZoom || isZooming || zoomLevels.Length == 0)
        {
            return;
        }

        // Check if already at min zoom (1x)
        if (currentZoomLevelIndex <= 0)
        {
            return; // Already at minimum zoom
        }

        // Move to previous zoom level
        currentZoomLevelIndex--;

        float zoomLevel = zoomLevels[currentZoomLevelIndex];
        float targetSize = originalCameraSize / zoomLevel;

        Vector3 targetPosition;

        // If returning to 1x (original), reset position
        if (currentZoomLevelIndex == 0)
        {
            targetPosition = originalCameraPosition;
            isDragging = false; // Reset drag state
        }
        else
        {
            // Keep current position when zooming out
            targetPosition = mainCamera.transform.position;
        }

        StartCoroutine(SmoothZoom(mainCamera.orthographicSize, targetSize, mainCamera.transform.position, targetPosition));

        Debug.Log($"Zooming out to level {zoomLevel}x (index {currentZoomLevelIndex})");
    }
    
    /// <summary>
    /// Calculate grid bounds for drag limits
    /// </summary>
    private void CalculateGridBounds(int gridWidth, int gridHeight, float nodeSpacing, Vector3 gridOffset)
    {
        // Calculate the world size of the grid
        float gridWorldWidth = (gridWidth - 1) * nodeSpacing;
        float gridWorldHeight = (gridHeight - 1) * nodeSpacing;
        
        // Center of the grid
        Vector3 gridCenter = gridOffset;
        
        // Create bounds
        gridBounds = new Bounds(gridCenter, new Vector3(gridWorldWidth, gridWorldHeight, 0f));
        hasBounds = true;
        
        Debug.Log($"Grid bounds calculated: Center={gridCenter}, Size={gridBounds.size}");
    }
    
    /// <summary>
    /// Handle camera drag input (only when zoomed)
    /// </summary>
    private void HandleDrag()
    {
        // Mouse button down - start tracking
        if (Input.GetMouseButtonDown(0))
        {
            isMouseDown = true;
            mouseDownTime = Time.time;
            // For orthographic camera, use camera's world Z position as reference
            Vector3 mousePos = Input.mousePosition;
            mousePos.z = mainCamera.transform.position.z; // Use camera's Z position
            mouseDownPosition = mainCamera.ScreenToWorldPoint(mousePos);
            lastMousePosition = mouseDownPosition;
            cameraStartPosition = mainCamera.transform.position;
            targetCameraPosition = cameraStartPosition;
            isDragging = false;
            hasDragged = false;
        }
        
        // During hold
        if (Input.GetMouseButton(0) && isMouseDown)
        {
            float holdTime = Time.time - mouseDownTime;
            // For orthographic camera, use same Z reference
            Vector3 mousePos = Input.mousePosition;
            mousePos.z = mainCamera.transform.position.z; // Use camera's Z position
            Vector3 currentMousePosition = mainCamera.ScreenToWorldPoint(mousePos);
            float mouseMovement = Vector3.Distance(mouseDownPosition, currentMousePosition);
            
            // After tap time threshold, allow drag if mouse moved
            if (holdTime >= tapTimeThreshold && mouseMovement >= dragMovementThreshold)
            {
                if (!isDragging)
                {
                    isDragging = true;
                    hasDragged = true;
                    // Initialize target position when starting to drag
                    targetCameraPosition = mainCamera.transform.position;
                    // Re-initialize lastMousePosition to current position to avoid jump
                    lastMousePosition = currentMousePosition;
                }
            }
            
            // Apply drag if dragging
            if (isDragging)
            {
                // Calculate mouse delta (movement since last frame)
                Vector3 mouseDelta = lastMousePosition - currentMousePosition;
                
                // Debug log to check if Y is being calculated (uncomment to debug)
                // Debug.Log($"MouseDelta: X={mouseDelta.x:F3}, Y={mouseDelta.y:F3}, Z={mouseDelta.z:F3}");
                // Debug.Log($"CurrentMousePos: X={currentMousePosition.x:F3}, Y={currentMousePosition.y:F3}");
                // Debug.Log($"LastMousePos: X={lastMousePosition.x:F3}, Y={lastMousePosition.y:F3}");
                
                // Update target position based on mouse delta (both X and Y)
                // Use dragSpeed to control how fast camera moves when dragging
                // Only apply X and Y, ignore Z
                targetCameraPosition.x += mouseDelta.x * dragSpeed;
                targetCameraPosition.y += mouseDelta.y * dragSpeed;
                
                // Keep Z position unchanged
                targetCameraPosition.z = mainCamera.transform.position.z;
                
                // Clamp target position within bounds
                Vector3 clampedPosition = ClampCameraPosition(targetCameraPosition);
                
                // Debug log to check clamping (uncomment to debug)
                // if (Mathf.Abs(clampedPosition.y - targetCameraPosition.y) > 0.001f)
                // {
                //     Debug.Log($"Y was clamped: {targetCameraPosition.y:F3} -> {clampedPosition.y:F3}");
                // }
                
                targetCameraPosition = clampedPosition;
                
                // Update last mouse position for next frame
                lastMousePosition = currentMousePosition;
            }
        }
        
        // Mouse button up - reset states
        if (Input.GetMouseButtonUp(0) && isMouseDown)
        {
            isMouseDown = false;
            isDragging = false;
        }
    }
    
    /// <summary>
    /// Smoothly move camera towards target position
    /// </summary>
    private void SmoothCameraToTarget()
    {
        if (mainCamera == null)
        {
            return;
        }
        
        // Use Lerp with delta time for smooth movement
        Vector3 currentPosition = mainCamera.transform.position;
        Vector3 smoothedPosition = Vector3.Lerp(currentPosition, targetCameraPosition, dragSmoothing * Time.deltaTime);
        
        // Keep Z position unchanged
        smoothedPosition.z = currentPosition.z;
        
        mainCamera.transform.position = smoothedPosition;
    }
    
    /// <summary>
    /// Clamp camera position within grid bounds
    /// Allow free drag even when camera view is larger than grid
    /// </summary>
    private Vector3 ClampCameraPosition(Vector3 position)
    {
        if (!hasBounds)
        {
            return position;
        }
        
        // Calculate visible area based on camera size
        float cameraHeight = mainCamera.orthographicSize * 2f;
        float cameraWidth = cameraHeight * mainCamera.aspect;
        
        // Calculate bounds limits
        float minX = gridBounds.min.x + cameraWidth / 2f;
        float maxX = gridBounds.max.x - cameraWidth / 2f;
        float minY = gridBounds.min.y + cameraHeight / 2f;
        float maxY = gridBounds.max.y - cameraHeight / 2f;
        
        // Handle X axis
        // When zoomed in (currentZoomLevelIndex > 0), always use drag range for more freedom
        if (currentZoomLevelIndex > 0 || minX >= maxX)
        {
            // When zoomed in OR camera view is larger than grid width - use drag range
            float gridWidth = gridBounds.size.x;
            float dragRangeXValue = gridWidth * dragRangeX; // Use configurable drag range
            position.x = Mathf.Clamp(position.x, gridBounds.center.x - dragRangeXValue, gridBounds.center.x + dragRangeXValue);
            
            // Debug log (uncomment to check)
            // Debug.Log($"X drag range: center={gridBounds.center.x:F2}, range=±{dragRangeXValue:F2}, current={position.x:F2}, minX={minX:F2}, maxX={maxX:F2}");
        }
        else
        {
            // Normal clamping when camera view is smaller than grid and not zoomed
            position.x = Mathf.Clamp(position.x, minX, maxX);
        }
        
        // Handle Y axis - allow free drag even when camera view is larger than grid
        // When zoomed in (currentZoomLevelIndex > 0), always use drag range for more freedom
        if (currentZoomLevelIndex > 0 || minY >= maxY)
        {
            // When zoomed in OR camera view is larger than grid height - use drag range
            float gridHeight = gridBounds.size.y;
            float dragRangeYValue = gridHeight * dragRangeY; // Use configurable drag range
            position.y = Mathf.Clamp(position.y, gridBounds.center.y - dragRangeYValue, gridBounds.center.y + dragRangeYValue);
        }
        else
        {
            // Normal clamping when camera view is smaller than grid and not zoomed
            position.y = Mathf.Clamp(position.y, minY, maxY);
        }
        
        return position;
    }
    
    /// <summary>
    /// Check if currently dragging
    /// </summary>
    public bool IsDragging()
    {
        return isDragging;
    }
    
    /// <summary>
    /// Check if has dragged during current mouse press
    /// </summary>
    public bool HasDragged()
    {
        return hasDragged;
    }
    
    /// <summary>
    /// Check if mouse is currently down
    /// </summary>
    public bool IsMouseDown()
    {
        return isMouseDown;
    }
    
    /// <summary>
    /// Get mouse down time
    /// </summary>
    public float GetMouseDownTime()
    {
        return mouseDownTime;
    }
    
    /// <summary>
    /// Get current hold time
    /// </summary>
    public float GetCurrentHoldTime()
    {
        if (!isMouseDown)
        {
            return 0f;
        }
        return Time.time - mouseDownTime;
    }
    
    /// <summary>
    /// Get tap time threshold
    /// </summary>
    public float GetTapTimeThreshold()
    {
        return tapTimeThreshold;
    }
    
    /// <summary>
    /// Get mouse movement since mouse down
    /// </summary>
    public float GetMouseMovementDistance()
    {
        if (!isMouseDown)
        {
            return 0f;
        }
        
        // Use mainCamera and set Z to camera's distance from world plane
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = mainCamera.nearClipPlane + (mainCamera.farClipPlane - mainCamera.nearClipPlane) * 0.5f;
        Vector3 currentMousePosition = mainCamera.ScreenToWorldPoint(mousePos);
        return Vector3.Distance(mouseDownPosition, currentMousePosition);
    }
    
    /// <summary>
    /// Check if this was a quick tap (short hold time and minimal movement)
    /// Call this in GetMouseButtonUp event
    /// </summary>
    public bool IsQuickTap()
    {
        float holdTime = Time.time - mouseDownTime;
        
        // Quick tap: hold time < threshold AND has not dragged
        return holdTime < tapTimeThreshold && !hasDragged;
    }
    
    /// <summary>
    /// Reset drag state
    /// </summary>
    public void ResetDrag()
    {
        isDragging = false;
        hasDragged = false;
        isMouseDown = false;
    }
}

