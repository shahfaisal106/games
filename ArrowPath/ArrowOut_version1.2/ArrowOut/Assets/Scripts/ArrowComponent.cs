using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArrowComponent : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private LineRenderer lineRenderer; // LineRenderer component
    [SerializeField] private LineRenderer tracerRenderer; // LineRenderer tracer component
    [SerializeField] private Transform head; // Head GameObject transform

    private EdgeCollider2D edgeCollider; // EdgeCollider2D component

    [Header("Color Settings")]
    [SerializeField] private Color originalColor = Color.white; // Màu ban đầu của arrow (sprite)
    [SerializeField] private Color damageColor = Color.red;     // Màu khi bị damage
    [SerializeField] private Color movingColor = Color.yellow;  // Màu khi đang di chuyển (dự phòng sử dụng sau)

    private List<SpriteRenderer> spriteRenderers = new List<SpriteRenderer>(); // Tất cả SpriteRenderer của arrow
    private Color originalLineStartColor;
    private Color originalLineEndColor;
    private Coroutine damageCoroutine;
    private Coroutine hintCoroutine;

    [Header("Movement Settings")]
    [SerializeField] private float moveOutDistance = 1.0f; // Distance multiplier for moveOutPosition
    [SerializeField] private float moveSpeed = 5f; // Units per second
    [SerializeField] private float boostSpeed = 5f; // Speed multiplier when returning
    [SerializeField] private float segmentSpacing = 0.3f; // Distance between segments on path

    [Header("Grid / Escape Settings")]
    [SerializeField] private BoardManager boardManager; // Reference to BoardManager for grid bounds checking
    [SerializeField] private float moveOutDelta = 0.5f; // Minimum distance from tail to grid border to consider moved out
    private bool hasMovedOut = false; // Flag to track if arrow has moved out

    [Header("Obstacle Detection")]
    [SerializeField] private bool showObstacleRaycast = true; // Show raycast in Scene view
    [SerializeField] private Color raycastColor = Color.red; // Color of raycast line
    [SerializeField] private int obstacleCount = 0; // Number of arrow obstacles detected (read-only, updated when needed)
    private Vector3 raycastEndPosition; // End position of raycast for visualization

    [Header("Gizmos Debug Settings")]
    [SerializeField] private bool drawMovePath = true; // Draw move path in Scene view
    [SerializeField] private bool drawObstacleCount = true; // Draw obstacle count text in Scene view

    private Arrow arrowData; // Arrow data từ level file
    private List<Vector3> pathPositions; // World positions của các node
    private List<Transform> bodyNodeList = new List<Transform>(); // List các Transform body nodes từ node tiếp theo Head đến hết
    private Vector3 moveOutPosition; // Point ahead of head position for exit movement
    private Vector3 headDirection; // Hướng của head (normalized direction vector)
    [SerializeField] private List<Vector3> movePath = new List<Vector3>(); // Path from moveOutPosition to Head to bodyNodeList
    [SerializeField] private float arrowLength; // Độ dài từ head đến node cuối (tail), đơn vị tính theo 1 cell grid

    [Header("Movement State")]
    private bool isMoving = false;
    private float currentDistance = 0f; // Current distance along path
    private List<float> segmentDistances = new List<float>(); // Distance of each segment on path
    private bool moveForward = true; // True = to end, False = to start
    private Vector3 startPosition; // Initial position of head for return
    private float targetDistance = 0f; // Target distance when returning
    private bool isShrinking = false; // Flag to prevent multiple shrink calls

    // Initialize arrow with data
    // Initialize arrow with data
    public void Init(Arrow data, GridSize gridSize, float nodeSpacing, Vector3 gridOffset)
    {
        arrowData = data;

        // Calculate world positions from grid positions
        pathPositions = CalculatePathPositions(data.nodes, gridSize, nodeSpacing, gridOffset);

        // Setup Head
        SetupHead();

        // Calculate moveOutPosition
        CalculateMoveOutPosition(nodeSpacing);

        // Setup Body Nodes
        SetupBodyNodes();

        // Setup movePath: moveOutPosition -> Head -> bodyNodeList
        SetupMovePath();

        // Setup Renderer (LineRenderer) - vẽ từ head đến bodyNodeList
        SetupRenderer();

        // Setup EdgeCollider2D với points từ head đến tail
        SetupEdgeCollider();

        // Calculate arrowLength: độ dài từ head đến tail (node cuối), đơn vị cell grid
        CalculateArrowLength();

        // Cache sprite & line colors
        CacheRenderersAndColors();
    }

    // Set BoardManager reference for grid bounds checking
    public void SetBoardManager(BoardManager manager)
    {
        boardManager = manager;
        
        // Tính toán raycastEndPosition ngay sau khi set boardManager
        // để tránh trả về zero khi vẽ Gizmos
        CalculateRaycastEndPosition();
        
        // Gọi FindObstacle() để cập nhật obstacle count và raycastEndPosition
        FindObstacle();
    }

    /// <summary>
    /// Calculate raycast end position for visualization (không cần raycast thực sự)
    /// </summary>
    private void CalculateRaycastEndPosition()
    {
        if (head == null || boardManager == null)
        {
            raycastEndPosition = Vector3.zero;
            return;
        }

        // Get grid size from BoardManager
        LevelData levelData = boardManager.GetLevelData();
        if (levelData == null || levelData.size == null)
        {
            raycastEndPosition = Vector3.zero;
            return;
        }

        // Calculate raycast distance: max(gridWidth, gridHeight) * nodeSpacing
        float nodeSpacing = boardManager.GetNodeSpacing();
        int gridWidth = levelData.size.x;
        int gridHeight = levelData.size.y;
        float raycastDistance = Mathf.Max(gridWidth, gridHeight) * nodeSpacing;

        // Get head position and direction
        Vector3 headPosition = head.position;
        // Use headDirection directly (already normalized)
        Vector3 rayDirection = headDirection;

        // Calculate raycast end position for visualization
        raycastEndPosition = headPosition + rayDirection * raycastDistance;
    }

    // Calculate world positions from grid positions
    private List<Vector3> CalculatePathPositions(List<GridPosition> nodes, GridSize gridSize, float nodeSpacing, Vector3 gridOffset)
    {
        List<Vector3> positions = new List<Vector3>();

        int gridWidth = gridSize.x;
        int gridHeight = gridSize.y;

        Vector3 centerOffset = new Vector3(
            -(gridWidth - 1) * nodeSpacing / 2f,
            -(gridHeight - 1) * nodeSpacing / 2f,
            0
        );

        foreach (GridPosition gridPos in nodes)
        {
            Vector3 worldPos = new Vector3(
                gridPos.x * nodeSpacing,
                gridPos.y * nodeSpacing,
                0
            ) + centerOffset + gridOffset;

            positions.Add(worldPos);
        }

        return positions;
    }

    // Setup LineRenderer với positions từ head đến bodyNodeList
    private void SetupRenderer()
    {
        if (lineRenderer == null)
        {
            Debug.LogError("LineRenderer is not assigned!");
            return;
        }

        if (head == null)
        {
            Debug.LogError("Head Transform is not assigned!");
            return;
        }

        if (bodyNodeList == null || bodyNodeList.Count == 0)
        {
            Debug.LogWarning("Body node list is empty! Cannot setup renderer.");
            return;
        }

        // Tạo list positions: head position + tất cả bodyNodeList positions
        List<Vector3> rendererPositions = new List<Vector3>();
        
        // Thêm head position đầu tiên
        rendererPositions.Add(head.position);
        
        // Thêm tất cả bodyNodeList positions
        foreach (Transform bodyNode in bodyNodeList)
        {
            if (bodyNode != null)
            {
                rendererPositions.Add(bodyNode.position);
            }
        }

        // Set position count
        lineRenderer.positionCount = rendererPositions.Count;

        // Set positions
        for (int i = 0; i < rendererPositions.Count; i++)
        {
            lineRenderer.SetPosition(i, rendererPositions[i]);
        }
    }

    // Setup Head position and direction
    private void SetupHead()
    {
        if (head == null)
        {
            Debug.LogError("Head Transform is not assigned!");
            return;
        }

        if (arrowData == null || arrowData.nodes == null || arrowData.nodes.Count < 2)
        {
            Debug.LogError("Arrow data is invalid! Cannot setup head.");
            return;
        }

        if (pathPositions == null || pathPositions.Count < 2)
        {
            Debug.LogError("Path positions are invalid! Cannot setup head.");
            return;
        }

        // Head spawn tại node cuối cùng (head node)
        int headNodeIndex = pathPositions.Count - 1;
        Vector3 headPosition = pathPositions[headNodeIndex];
        head.position = headPosition;

        // Calculate direction from adjacent body node to head position (node thứ 2 từ cuối)
        // Head cần hướng ra ngoài (từ body node đến head), không phải vào trong
        int adjacentBodyNodeIndex = pathPositions.Count - 2;
        Vector3 adjacentBodyNodePosition = pathPositions[adjacentBodyNodeIndex];
        
        // Calculate direction vector from body node to head (head hướng ra ngoài)
        Vector3 directionVector = (headPosition - adjacentBodyNodePosition).normalized;
        
        // Store headDirection as normalized direction vector
        headDirection = directionVector;
        
        // Calculate rotation angle from direction vector using Atan2
        // Atan2 returns angle in radians, convert to degrees
        // Unity's Z-axis rotation: 0° = up, 90° = left, 180° = down, 270° = right
        // Atan2(y, x) returns angle from positive x-axis, so we need to adjust for Unity's coordinate system
        float rotationAngle = Mathf.Atan2(directionVector.y, directionVector.x) * Mathf.Rad2Deg;
        
        // Adjust for Unity's sprite rotation (0° should point up, not right)
        // Unity's default sprite points up (0°), so subtract 90° to align with Atan2 result
        rotationAngle -= 90f;
        
        // Apply rotation directly to head transform
        head.rotation = Quaternion.Euler(0, 0, rotationAngle);
    }

    // Calculate total length of the path
    private float CalculateTotalPathLength(List<Vector3> pathPositions)
    {
        float totalLength = 0f;

        for (int i = 0; i < pathPositions.Count - 1; i++)
        {
            totalLength += Vector3.Distance(pathPositions[i], pathPositions[i + 1]);
        }

        return totalLength;
    }

    // Calculate and set the moveOutPosition
    // This point is ahead of the head position at distance: moveOutDistance * nodeSpacing
    // Direction is based on the head's direction
    private void CalculateMoveOutPosition(float nodeSpacing)
    {
        if (head == null)
        {
            Debug.LogWarning("Cannot calculate moveOutPosition: head is null!");
            return;
        }

        // Get head position
        Vector3 headPosition = head.position;

        // Use headDirection directly (already normalized)
        // moveOutPosition is ahead of the head at distance: moveOutDistance * nodeSpacing
        moveOutPosition = headPosition + headDirection * (moveOutDistance * nodeSpacing);
    }

    // Get the moveOutPosition
    public Vector3 GetMoveOutPosition()
    {
        return moveOutPosition;
    }

    // Set the moveOutPosition manually
    public void SetMoveOutPosition(Vector3 position)
    {
        moveOutPosition = position;
    }

    // Setup movePath: bodyNodeList (ngược) -> Head -> moveOutPosition
    // Thứ tự này giúp arrow di chuyển từ Head đến moveOutPosition khi Run()
    private void SetupMovePath()
    {
        if (head == null)
        {
            Debug.LogWarning("Cannot setup movePath: head is null!");
            return;
        }

        if (bodyNodeList == null || bodyNodeList.Count == 0)
        {
            Debug.LogWarning("Cannot setup movePath: bodyNodeList is empty!");
            return;
        }

        // Clear existing movePath
        movePath.Clear();

        // Add bodyNodeList positions (theo thứ tự từ cuối về đầu, vì bodyNodeList đã được tạo ngược)
        // bodyNodeList[0] là node tiếp theo Head, bodyNodeList[n] là node đầu tiên
        for (int i = bodyNodeList.Count - 1; i >= 0; i--)
        {
            if (bodyNodeList[i] != null)
            {
                movePath.Add(bodyNodeList[i].position);
            }
        }

        // Add head position
        movePath.Add(head.position);

        // Add moveOutPosition last (điểm đích khi Run())
        movePath.Add(moveOutPosition);
    }

    // Set the movePath
    public void SetMovePath(List<Vector3> path)
    {
        movePath.Clear();
        if (path != null)
        {
            movePath.AddRange(path);
        }
    }

    // Get the movePath
    public List<Vector3> GetMovePath()
    {
        return movePath;
    }

    // Get arrow data
    public Arrow GetArrowData()
    {
        return arrowData;
    }

    // Setup Body Nodes - tạo list Transform từ node tiếp theo Head đến hết
    private void SetupBodyNodes()
    {
        if (arrowData == null || arrowData.nodes == null || arrowData.nodes.Count < 2)
        {
            Debug.LogWarning("Arrow data is invalid! Cannot setup body nodes.");
            return;
        }

        if (pathPositions == null || pathPositions.Count == 0)
        {
            Debug.LogWarning("Path positions are invalid! Cannot setup body nodes.");
            return;
        }

        // Clear existing body nodes
        ClearBodyNodes();

        // Tìm hoặc tạo GameObject "Body" để làm parent
        Transform bodyParent = transform.Find("Body");
        if (bodyParent == null)
        {
            GameObject bodyObj = new GameObject("Body");
            bodyObj.transform.SetParent(transform);
            bodyObj.transform.localPosition = Vector3.zero;
            bodyParent = bodyObj.transform;
        }

        // Head ở node cuối cùng (index = arrowData.nodes.Count - 1)
        // Body nodes từ node tiếp theo Head (index arrowData.nodes.Count - 2) đến node đầu tiên (index 0)
        // Thứ tự: từ node thứ 2 từ cuối xuống đến node đầu tiên
        for (int i = arrowData.nodes.Count - 2; i >= 0; i--)
        {
            Vector3 bodyNodePosition = pathPositions[i];
            
            // Tạo empty GameObject cho body node
            GameObject bodyNodeObj = new GameObject($"BodyNode_{i}");
            bodyNodeObj.transform.SetParent(bodyParent);
            bodyNodeObj.transform.position = bodyNodePosition;

            // Thêm vào list
            bodyNodeList.Add(bodyNodeObj.transform);
        }

        //Debug.Log($"Created {bodyNodeList.Count} body nodes from node next to Head to the end");
    }

    // Clear all body nodes
    private void ClearBodyNodes()
    {
        foreach (Transform bodyNode in bodyNodeList)
        {
            if (bodyNode != null)
            {
                Destroy(bodyNode.gameObject);
            }
        }
        bodyNodeList.Clear();
    }

    // Get body node list
    public List<Transform> GetBodyNodeList()
    {
        return bodyNodeList;
    }

    // Get path positions
    public List<Vector3> GetPathPositions()
    {
        return pathPositions;
    }

    // Cache tất cả SpriteRenderer và màu ban đầu
    private void CacheRenderersAndColors()
    {
        // Cache sprite renderers
        spriteRenderers.Clear();
        GetComponentsInChildren(spriteRenderers);

        if (spriteRenderers.Count > 0)
        {
            originalColor = spriteRenderers[0].color;
        }

        // Cache line renderer colors
        if (lineRenderer != null)
        {
            originalLineStartColor = lineRenderer.startColor;
            originalLineEndColor = lineRenderer.endColor;
        }
    }

    // Calculate arrowLength: độ dài từ head đến tail (node cuối), đơn vị cell grid
    // Tính tổng khoảng cách grid giữa các nodes từ head (node cuối cùng) đến tail (node đầu tiên)
    private void CalculateArrowLength()
    {
        if (arrowData == null || arrowData.nodes == null || arrowData.nodes.Count < 2)
        {
            Debug.LogWarning("Cannot calculate arrowLength: arrow data is invalid!");
            arrowLength = 0f;
            return;
        }

        // Head node là node cuối cùng (index = arrowData.nodes.Count - 1)
        // Tail node là node đầu tiên (index = 0)
        // Tính tổng khoảng cách grid từ head đến tail
        float totalGridDistance = 0f;

        // Tính khoảng cách grid giữa các nodes liên tiếp từ tail đến head
        for (int i = 0; i < arrowData.nodes.Count - 1; i++)
        {
            GridPosition currentNode = arrowData.nodes[i];
            GridPosition nextNode = arrowData.nodes[i + 1];

            // Tính khoảng cách grid (Manhattan distance hoặc Euclidean distance)
            // Sử dụng Manhattan distance để tính số cells
            int deltaX = Mathf.Abs(nextNode.x - currentNode.x);
            int deltaY = Mathf.Abs(nextNode.y - currentNode.y);
            
            // Khoảng cách grid = max(deltaX, deltaY) vì di chuyển theo grid (ưu tiên hướng lớn hơn)
            // Hoặc có thể dùng deltaX + deltaY cho Manhattan distance
            // Nhưng theo ví dụ: (0,0) đến (0,2) = 2, nên dùng max(deltaX, deltaY)
            float gridDistance = Mathf.Max(deltaX, deltaY);
            
            totalGridDistance += gridDistance;
        }

        arrowLength = totalGridDistance;

        //Debug.Log($"Arrow length calculated: {arrowLength} cells (from head node to tail node)");
    }

    // Get arrowLength
    public float GetArrowLength()
    {
        return arrowLength;
    }

    // ---------------- DAMAGE COLOR EFFECT ----------------

    // Gọi khi arrow bị damage: đổi màu sprite & lineRenderer sang damageColor rồi fade về originalColor
    public void GetDamage()
    {
        if (!gameObject.activeInHierarchy)
        {
            return;
        }

        if (damageCoroutine != null)
        {
            StopCoroutine(damageCoroutine);
        }

        damageCoroutine = StartCoroutine(DamageColorRoutine());
    }

    private IEnumerator DamageColorRoutine()
    {
        float halfDuration = 0.15f; // Thời gian cho mỗi pha fade

        // Fade từ originalColor -> damageColor
        float t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float lerp = Mathf.Clamp01(t / halfDuration);

            Color spriteColor = Color.Lerp(originalColor, damageColor, lerp);
            ApplyColorToSprites(spriteColor);

            if (lineRenderer != null)
            {
                Color start = Color.Lerp(originalLineStartColor, damageColor, lerp);
                Color end = Color.Lerp(originalLineEndColor, damageColor, lerp);
                lineRenderer.startColor = start;
                lineRenderer.endColor = end;
            }

            yield return null;
        }

        // Fade từ damageColor -> originalColor
        t = 0f;
        while (t < halfDuration)
        {
            t += Time.deltaTime;
            float lerp = Mathf.Clamp01(t / halfDuration);

            Color spriteColor = Color.Lerp(damageColor, originalColor, lerp);
            ApplyColorToSprites(spriteColor);

            if (lineRenderer != null)
            {
                Color start = Color.Lerp(damageColor, originalLineStartColor, lerp);
                Color end = Color.Lerp(damageColor, originalLineEndColor, lerp);
                lineRenderer.startColor = start;
                lineRenderer.endColor = end;
            }

            yield return null;
        }

        // Đảm bảo set lại đúng màu gốc
        ResetToOriginalVisualColor();

        damageCoroutine = null;
    }

    // Áp dụng màu cho tất cả sprite renderers của arrow
    private void ApplyColorToSprites(Color color)
    {
        for (int i = 0; i < spriteRenderers.Count; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].color = color;
            }
        }
    }

    /// <summary>
    /// Set color for arrow (head and all body nodes) and set originalColor
    /// Called from BoardManager when spawning arrow
    /// </summary>
    public void SetArrowColor(Color color)
    {
        // Set originalColor
        originalColor = color;

        // Apply color to all sprite renderers (head and body nodes)
        ApplyColorToSprites(color);

        // Apply color to line renderer (arrow trail)
        if (lineRenderer != null)
        {
            originalLineStartColor = color;
            originalLineEndColor = color;
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }
    }

    // Áp dụng màu moving cho sprite & lineRenderer
    private void ApplyMovingColor()
    {
        ApplyColorToSprites(movingColor);

        if (lineRenderer != null)
        {
            lineRenderer.startColor = movingColor;
            lineRenderer.endColor = movingColor;
        }
    }

    // Reset sprite & lineRenderer về màu gốc
    private void ResetToOriginalVisualColor()
    {
        ApplyColorToSprites(originalColor);

        if (lineRenderer != null)
        {
            lineRenderer.startColor = originalLineStartColor;
            lineRenderer.endColor = originalLineEndColor;
        }
    }

    // Start moving arrow along path (Run button)
    public void Run()
    {
        if (head == null)
        {
            Debug.LogWarning("Cannot run: head is null!");
            return;
        }

        if (movePath == null || movePath.Count < 2)
        {
            Debug.LogWarning("Cannot run: movePath is not set or too short!");
            return;
        }

        // Ẩn tracer trước khi Run
        HideTracer();

        // Find obstacles và kiểm tra số lượng
        FindObstacle();
        
        // Chỉ chuyển sang movingColor nếu không có obstacle (obstacleCount == 0)
        if (obstacleCount == 0)
        {
            ApplyMovingColor();
        }
        // Nếu obstacleCount >= 1, giữ nguyên màu gốc (không chuyển màu)

        float totalLength = GetTotalPathLength();

        // Initialize segment distances based on current positions
        InitializeSegmentDistances();

        // Save start position for return
        if (head != null)
        {
            startPosition = head.position;
        }

        // Check if already at or past the end
        if (currentDistance >= totalLength)
        {
            Debug.Log("Already at the end of path!");
            return;
        }

        moveForward = true;
        hasMovedOut = false;
        isMoving = true;
        
        // Disable EdgeCollider2D when starting to move
        if (edgeCollider != null)
        {
            edgeCollider.enabled = false;
        }
        
        Debug.Log($"Arrow started moving forward! Obstacle count: {obstacleCount}");
    }

    // Start moving arrow backward along path (Return button)
    public void Return()
    {
        if (head == null)
        {
            Debug.LogWarning("Cannot return: head is null!");
            return;
        }

        if (movePath == null || movePath.Count < 2)
        {
            Debug.LogWarning("Cannot return: movePath is not set or too short!");
            return;
        }

        // Initialize segment distances based on current positions BEFORE calculating target
        // This ensures body nodes maintain their current spacing when returning
        InitializeSegmentDistances();

        // Calculate current distance based on head's current position
        currentDistance = GetClosestDistanceOnPath(head.position);

        // Calculate target distance (closest point to start position on path)
        targetDistance = GetClosestDistanceOnPath(startPosition);

        // If already at or before the target position, do nothing
        if (currentDistance <= targetDistance + 0.01f)
        {
            Debug.Log("Already at the start position!");
            return;
        }

        moveForward = false;
        hasMovedOut = false;
        isMoving = true;
        
        // Disable EdgeCollider2D when starting to return
        if (edgeCollider != null)
        {
            edgeCollider.enabled = false;
        }

        // Đổi màu sang movingColor khi bắt đầu Return
        ApplyMovingColor();
        
        Debug.Log("Arrow started moving backward!");
    }

    // Stop moving arrow
    public void Stop()
    {
        isMoving = false;
        Debug.Log("Arrow stopped!");
    }

    // Shrink arrow (co body nodes về head) và destroy
    public void ShrinkAndDestroy()
    {
        if (!gameObject.activeInHierarchy || isShrinking)
        {
            return; // Đã đang shrink hoặc object không active
        }

        // Stop movement immediately
        isMoving = false;

        // Disable collider to prevent further collisions
        if (edgeCollider != null)
        {
            edgeCollider.enabled = false;
        }

        // Disable all colliders in children
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D col in colliders)
        {
            if (col != null)
            {
                col.enabled = false;
            }
        }

        // Start shrink coroutine
        StartCoroutine(ShrinkAndDestroyRoutine());
    }

    // Coroutine để co lại arrow và destroy
    private IEnumerator ShrinkAndDestroyRoutine()
    {
        isShrinking = true; // Set flag để tránh gọi nhiều lần

        float shrinkDuration = 0.3f; // Thời gian co lại (có thể điều chỉnh)
        float elapsedTime = 0f;

        // Lưu vị trí ban đầu của head
        Vector3 headStartPosition = head != null ? head.position : Vector3.zero;

        // Lưu vị trí ban đầu của các body nodes
        List<Vector3> bodyStartPositions = new List<Vector3>();
        foreach (Transform bodyNode in bodyNodeList)
        {
            if (bodyNode != null)
            {
                bodyStartPositions.Add(bodyNode.position);
            }
        }

        // Lưu màu ban đầu của LineRenderer để fade out
        Color lineStartColor = originalLineStartColor;
        Color lineEndColor = originalLineEndColor;
        if (lineRenderer != null)
        {
            lineStartColor = lineRenderer.startColor;
            lineEndColor = lineRenderer.endColor;
        }

        // Animate co lại: body nodes và LineRenderer di chuyển về head
        while (elapsedTime < shrinkDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / shrinkDuration);

            // Sử dụng ease-in curve để tạo hiệu ứng mượt mà
            float easedT = 1f - Mathf.Pow(1f - t, 3f); // Ease-in cubic

            if (head != null)
            {
                // Head giữ nguyên vị trí (hoặc có thể scale nhỏ lại nếu muốn)
                // head.position = headStartPosition;
            }

            // Di chuyển body nodes về head
            for (int i = 0; i < bodyNodeList.Count && i < bodyStartPositions.Count; i++)
            {
                if (bodyNodeList[i] != null && head != null)
                {
                    Vector3 targetPosition = head.position;
                    bodyNodeList[i].position = Vector3.Lerp(bodyStartPositions[i], targetPosition, easedT);
                }
            }

            // Update LineRenderer: co lại và fade out
            if (lineRenderer != null && head != null)
            {
                // Tính số điểm còn lại trên LineRenderer (co lại)
                int totalBodyNodes = bodyNodeList.Count;
                int remainingPoints = Mathf.Max(2, Mathf.RoundToInt(totalBodyNodes * (1f - easedT)) + 1);
                
                // Tạo list positions cho LineRenderer (từ tail về head)
                List<Vector3> rendererPositions = new List<Vector3>();
                
                // Thêm head position
                rendererPositions.Add(head.position);
                
                // Thêm các body nodes còn lại (từ gần head nhất)
                int startIndex = Mathf.Max(0, totalBodyNodes - remainingPoints + 1);
                for (int i = startIndex; i < bodyNodeList.Count; i++)
                {
                    if (bodyNodeList[i] != null)
                    {
                        rendererPositions.Add(bodyNodeList[i].position);
                    }
                }
                
                // Đảm bảo có ít nhất 2 điểm (head và 1 body node hoặc tail)
                if (rendererPositions.Count < 2 && bodyNodeList.Count > 0)
                {
                    // Nếu không đủ điểm, thêm tail position
                    Transform tail = bodyNodeList[bodyNodeList.Count - 1];
                    if (tail != null)
                    {
                        rendererPositions.Add(tail.position);
                    }
                }
                
                // Set position count và positions
                lineRenderer.positionCount = rendererPositions.Count;
                for (int i = 0; i < rendererPositions.Count; i++)
                {
                    lineRenderer.SetPosition(i, rendererPositions[i]);
                }
                
                // Fade out LineRenderer (alpha giảm dần)
                float alpha = 1f - easedT;
                Color fadedStartColor = new Color(lineStartColor.r, lineStartColor.g, lineStartColor.b, lineStartColor.a * alpha);
                Color fadedEndColor = new Color(lineEndColor.r, lineEndColor.g, lineEndColor.b, lineEndColor.a * alpha);
                lineRenderer.startColor = fadedStartColor;
                lineRenderer.endColor = fadedEndColor;
            }
            else
            {
                // Fallback: update LineRenderer bình thường nếu không có lineRenderer
                UpdateRenderer();
            }

            yield return null;
        }

        // Đảm bảo tất cả body nodes đã về đúng vị trí head
        if (head != null)
        {
            foreach (Transform bodyNode in bodyNodeList)
            {
                if (bodyNode != null)
                {
                    bodyNode.position = head.position;
                }
            }
        }

        // LineRenderer cuối cùng: chỉ còn head (hoặc ẩn hoàn toàn)
        if (lineRenderer != null)
        {
            // Set LineRenderer về chỉ có head (hoặc ẩn)
            lineRenderer.positionCount = 2;
            if (head != null)
            {
                lineRenderer.SetPosition(0, head.position);
                lineRenderer.SetPosition(1, head.position);
            }
            
            // Fade out hoàn toàn
            lineRenderer.startColor = new Color(lineStartColor.r, lineStartColor.g, lineStartColor.b, 0f);
            lineRenderer.endColor = new Color(lineEndColor.r, lineEndColor.g, lineEndColor.b, 0f);
        }

        // Đợi một chút trước khi destroy (optional)
        yield return new WaitForSeconds(0.1f);

        // Notify BoardManager that arrow has escaped (into Hole)
        // This will increment escapedArrowCount and update UI
        if (boardManager != null)
        {
            boardManager.OnArrowEscaped(this);
        }

        // Destroy arrow
        Destroy(gameObject);
    }

    // Check if arrow is currently moving
    public bool IsMoving()
    {
        return isMoving;
    }

    // Check if arrow is moving forward (to end) or backward (to start)
    public bool IsMovingForward()
    {
        return moveForward;
    }

    // Update movement in Update loop
    private void Update()
    {
        if (isMoving)
        {
            MoveAlongPath();

            // Kiểm tra arrow đã thoát khỏi khu vực grid hay chưa (chỉ khi đang đi ra ngoài – moveForward)
            if (moveForward && !hasMovedOut)
            {
                CheckMoveOut();
            }
        }
    }

    // Initialize segment distances on path based on current positions
    private void InitializeSegmentDistances()
    {
        segmentDistances.Clear();

        // Add head distance
        if (head != null)
        {
            float distance = GetClosestDistanceOnPath(head.position);
            segmentDistances.Add(distance);
        }

        // Add body node distances
        foreach (Transform bodyNode in bodyNodeList)
        {
            if (bodyNode != null)
            {
                float distance = GetClosestDistanceOnPath(bodyNode.position);
                segmentDistances.Add(distance);
            }
        }

        // Set current distance to head distance
        if (segmentDistances.Count > 0)
        {
            currentDistance = segmentDistances[0];
        }
    }

    // Move arrow along path with constant speed
    private void MoveAlongPath()
    {
        float totalLength = GetTotalPathLength();

        // Apply boost speed when returning (backward movement)
        float currentSpeed = moveForward ? moveSpeed : moveSpeed * boostSpeed;
        float deltaMove = currentSpeed * Time.deltaTime;

        // Move forward or backward
        if (moveForward)
        {
            currentDistance += deltaMove;

            // Check if reached end
            if (currentDistance >= totalLength)
            {
                currentDistance = totalLength;
                isMoving = false;
                Debug.Log("Arrow reached end of path!");
                //ShrinkAndDestroy();
            }
        }
            else
            {
                currentDistance -= deltaMove;

                // Check if reached start position
                if (currentDistance <= targetDistance)
                {
                    currentDistance = targetDistance;
                    isMoving = false;
                    
                    // Enable EdgeCollider2D when Return finishes
                    if (edgeCollider != null)
                    {
                        edgeCollider.enabled = true;
                    }

                    // Khi Return kết thúc, trả màu về originalColor
                    ResetToOriginalVisualColor();
                    
                    Debug.Log("Arrow reached start position!");
                }
            }

        // Update all segment distances
        UpdateSegmentDistances(deltaMove, totalLength);

        // Update all segment positions
        UpdateAllSegments();
    }

    // Update segment distances
    private void UpdateSegmentDistances(float deltaMove, float totalLength)
    {
        if (segmentDistances.Count == 0)
            return;

        // Update head distance
        segmentDistances[0] = currentDistance;

        // Update body node distances (follow behind head with spacing)
        int bodyNodeCount = bodyNodeList.Count;
        for (int i = 1; i < segmentDistances.Count && i <= bodyNodeCount; i++)
        {
            float targetSegmentDistance = currentDistance - i * segmentSpacing;
            float previousSegmentDistance = (i > 1) ? segmentDistances[i - 1] : currentDistance;
            float minDistanceFromPrevious = previousSegmentDistance - segmentSpacing;

            if (moveForward)
            {
                // Move each segment forward
                segmentDistances[i] += deltaMove;

                // But keep it behind the previous segment
                if (segmentDistances[i] > targetSegmentDistance)
                {
                    segmentDistances[i] = targetSegmentDistance;
                }
            }
            else
            {
                // When returning, move each segment backward with the same speed
                segmentDistances[i] -= deltaMove;

                // Only constrain if the segment gets too close to the previous segment
                // This allows body nodes to maintain their natural spacing when returning
                // Don't force them to targetSegmentDistance immediately - let them move naturally backward
                if (segmentDistances[i] > minDistanceFromPrevious)
                {
                    segmentDistances[i] = minDistanceFromPrevious;
                }
            }

            // Clamp to path bounds
            segmentDistances[i] = Mathf.Clamp(segmentDistances[i], 0, totalLength);
        }
    }

    // Update all segment positions based on their stored distances
    private void UpdateAllSegments()
    {
        if (segmentDistances.Count == 0)
            return;

        float totalLength = GetTotalPathLength();

        // Update head position
        if (head != null && segmentDistances.Count > 0)
        {
            float distance = segmentDistances[0];
            float t = distance / totalLength;
            head.position = GetPositionOnPath(t);
        }

        // Update body node positions
        for (int i = 0; i < bodyNodeList.Count && i + 1 < segmentDistances.Count; i++)
        {
            if (bodyNodeList[i] != null)
            {
                float distance = segmentDistances[i + 1];
                float t = distance / totalLength;
                bodyNodeList[i].position = GetPositionOnPath(t);
            }
        }

        // Update LineRenderer
        UpdateRenderer();
    }

    // Update LineRenderer: nối từ tail (bodyNodeList cuối cùng) đến các điểm của quỹ đạo movePath và cuối cùng là head
    // Bỏ qua các điểm đã đi qua trên movePath để tạo cảm giác lineRenderer di chuyển mượt mà
    private void UpdateRenderer()
    {
        if (lineRenderer == null || head == null)
            return;

        if (movePath == null || movePath.Count < 2)
            return;

        if (segmentDistances == null || segmentDistances.Count == 0)
            return;

        // Tìm distance của tail (bodyNodeList cuối cùng)
        // segmentDistances[0] = head, segmentDistances[1..n] = bodyNodeList[0..n-1]
        float tailDistance = 0f;
        if (bodyNodeList != null && bodyNodeList.Count > 0)
        {
            // Tail là bodyNodeList cuối cùng (index bodyNodeList.Count - 1)
            // Distance tương ứng là segmentDistances[bodyNodeList.Count]
            int tailDistanceIndex = bodyNodeList.Count;
            if (tailDistanceIndex < segmentDistances.Count)
            {
                tailDistance = segmentDistances[tailDistanceIndex];
            }
            else
            {
                // Nếu không có đủ segmentDistances, tính từ vị trí tail hiện tại
                Transform tail = bodyNodeList[bodyNodeList.Count - 1];
                if (tail != null)
                {
                    tailDistance = GetClosestDistanceOnPath(tail.position);
                }
            }
        }

        // Tìm distance của head
        float headDistance = segmentDistances[0];

        // Đảm bảo tailDistance <= headDistance
        if (tailDistance > headDistance)
        {
            tailDistance = headDistance;
        }

        // Tạo list positions từ tail đến head trên movePath
        List<Vector3> rendererPositions = new List<Vector3>();

        float totalLength = GetTotalPathLength();
        if (totalLength <= 0)
            return;

        // Tính accumulated distances cho các waypoints trong movePath
        List<float> waypointDistances = new List<float>();
        float accumulatedDistance = 0f;
        for (int i = 0; i < movePath.Count - 1; i++)
        {
            waypointDistances.Add(accumulatedDistance);
            accumulatedDistance += Vector3.Distance(movePath[i], movePath[i + 1]);
        }
        waypointDistances.Add(accumulatedDistance); // Distance của điểm cuối

        // Thêm tail position đầu tiên
        float tailT = tailDistance / totalLength;
        rendererPositions.Add(GetPositionOnPath(tailT));

        // Thêm các waypoints trong movePath mà tail chưa đi qua (waypoint distance > tailDistance)
        for (int i = 0; i < movePath.Count; i++)
        {
            float waypointDistance = waypointDistances[i];
            
            // Chỉ thêm waypoint nếu nó nằm giữa tail và head
            if (waypointDistance > tailDistance && waypointDistance < headDistance)
            {
                rendererPositions.Add(movePath[i]);
            }
        }

        // Thêm head position cuối cùng
        rendererPositions.Add(head.position);

        // Đảm bảo có ít nhất 2 điểm
        if (rendererPositions.Count < 2)
        {
            rendererPositions.Clear();
            if (bodyNodeList != null && bodyNodeList.Count > 0)
            {
                Transform tail = bodyNodeList[bodyNodeList.Count - 1];
                if (tail != null)
                {
                    rendererPositions.Add(tail.position);
                }
            }
            rendererPositions.Add(head.position);
        }

        // Set position count
        lineRenderer.positionCount = rendererPositions.Count;

        // Set positions
        for (int i = 0; i < rendererPositions.Count; i++)
        {
            lineRenderer.SetPosition(i, rendererPositions[i]);
        }
    }

    // Setup EdgeCollider2D với points từ head đến tail (node cuối của body)
    private void SetupEdgeCollider()
    {
        if (head == null)
        {
            Debug.LogWarning("Cannot setup EdgeCollider: head is null!");
            return;
        }

        if (bodyNodeList == null || bodyNodeList.Count == 0)
        {
            Debug.LogWarning("Cannot setup EdgeCollider: bodyNodeList is empty!");
            return;
        }

        // Tìm hoặc tạo EdgeCollider2D component
        edgeCollider = GetComponent<EdgeCollider2D>();
        if (edgeCollider == null)
        {
            edgeCollider = gameObject.AddComponent<EdgeCollider2D>();
        }

        // Tạo list points từ head đến tail (bodyNodeList cuối cùng)
        List<Vector2> points = new List<Vector2>();

        // Thêm head position đầu tiên
        Vector2 headLocalPos = transform.InverseTransformPoint(head.position);
        points.Add(headLocalPos);

        // Thêm tất cả bodyNodeList positions (từ đầu đến cuối)
        foreach (Transform bodyNode in bodyNodeList)
        {
            if (bodyNode != null)
            {
                Vector2 bodyLocalPos = transform.InverseTransformPoint(bodyNode.position);
                points.Add(bodyLocalPos);
            }
        }

        // Set points cho EdgeCollider2D
        if (points.Count >= 2)
        {
            edgeCollider.points = points.ToArray();
            //Debug.Log($"EdgeCollider setup with {points.Count} points from head to tail");
        }
        else
        {
            Debug.LogWarning("EdgeCollider needs at least 2 points!");
        }
    }

    // Get position on path at normalized position (0 to 1)
    private Vector3 GetPositionOnPath(float t)
    {
        if (movePath == null || movePath.Count == 0)
        {
            return Vector3.zero;
        }

        if (movePath.Count == 1)
        {
            return movePath[0];
        }

        // Clamp t between 0 and 1
        t = Mathf.Clamp01(t);

        // Calculate total path length
        float totalLength = GetTotalPathLength();
        float targetLength = totalLength * t;

        // Find which segment we're on
        float currentLength = 0f;
        for (int i = 0; i < movePath.Count - 1; i++)
        {
            Vector3 start = movePath[i];
            Vector3 end = movePath[i + 1];
            float segmentLength = Vector3.Distance(start, end);

            if (currentLength + segmentLength >= targetLength)
            {
                // We're on this segment
                float segmentT = (targetLength - currentLength) / segmentLength;
                return Vector3.Lerp(start, end, segmentT);
            }

            currentLength += segmentLength;
        }

        // Return last point if we somehow get here
        return movePath[movePath.Count - 1];
    }

    // Calculate total length of movePath
    private float GetTotalPathLength()
    {
        if (movePath == null || movePath.Count < 2)
        {
            return 0f;
        }

        float length = 0f;
        for (int i = 0; i < movePath.Count - 1; i++)
        {
            length += Vector3.Distance(movePath[i], movePath[i + 1]);
        }
        return length;
    }

    // Find closest distance on path from a given position
    private float GetClosestDistanceOnPath(Vector3 position)
    {
        if (movePath == null || movePath.Count < 2)
        {
            return 0f;
        }

        float closestDistance = 0f;
        float minDistance = float.MaxValue;
        float accumulatedLength = 0f;

        for (int i = 0; i < movePath.Count - 1; i++)
        {
            Vector3 segmentStart = movePath[i];
            Vector3 segmentEnd = movePath[i + 1];
            float segmentLength = Vector3.Distance(segmentStart, segmentEnd);

            // Find closest point on this segment
            Vector3 segmentDir = (segmentEnd - segmentStart).normalized;
            Vector3 toPosition = position - segmentStart;
            float projectionLength = Mathf.Clamp(Vector3.Dot(toPosition, segmentDir), 0f, segmentLength);
            Vector3 closestPoint = segmentStart + segmentDir * projectionLength;
            float distanceToSegment = Vector3.Distance(position, closestPoint);

            if (distanceToSegment < minDistance)
            {
                minDistance = distanceToSegment;
                closestDistance = accumulatedLength + projectionLength;
            }

            accumulatedLength += segmentLength;
        }

        return closestDistance;
    }

    // ---------------- CHECK MOVE OUT (tham khảo SnakeManager.CheckMoveOut) ----------------

    /// <summary>
    /// Check if arrow has moved out of grid area.
    /// Arrow is considered moved out when tail's shortest distance to grid border >= moveOutDelta.
    /// </summary>
    private void CheckMoveOut()
    {
        if (boardManager == null)
        {
            return;
        }

        // Lấy tail: bodyNodeList phần tử cuối, nếu không có body thì dùng head
        Transform tailTransform = null;
        if (bodyNodeList != null && bodyNodeList.Count > 0)
        {
            tailTransform = bodyNodeList[bodyNodeList.Count - 1];
        }
        else
        {
            tailTransform = head;
        }

        if (tailTransform == null)
        {
            return;
        }

        // Get grid bounds from BoardManager
        Bounds gridBounds = boardManager.GetGridBounds();
        Vector3 tailPosition = tailTransform.position;

        // Calculate shortest distance from tail to grid border
        float distanceToBorder = GetDistanceToGridBorder(tailPosition, gridBounds);

        // Check if tail is outside grid by at least moveOutDelta
        if (distanceToBorder >= moveOutDelta)
        {
            hasMovedOut = true;

            // Play a random escape sound from snakeEscapeClip array (tái sử dụng sound của snake)
            if (SoundManager.Instance.snakeEscapeClip != null && SoundManager.Instance.snakeEscapeClip.Length > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, SoundManager.Instance.snakeEscapeClip.Length);
                SoundManager.Instance.PlaySFX(SoundManager.Instance.snakeEscapeClip[randomIndex]);
            }

            // Giải phóng arrow: tắt collider, hủy object sau delay
            ReleaseArrow();

            // Notify BoardManager khi arrow thoát để cập nhật level progress
            if (boardManager != null)
            {
                boardManager.OnArrowEscaped(this);
            }
        }
    }

    /// <summary>
    /// Calculate shortest distance from a point to grid border.
    /// Returns positive value if outside, negative if inside.
    /// </summary>
    private float GetDistanceToGridBorder(Vector3 position, Bounds bounds)
    {
        // Calculate distance to each border
        float distanceToRight = position.x - bounds.max.x;
        float distanceToLeft = bounds.min.x - position.x;
        float distanceToTop = position.y - bounds.max.y;
        float distanceToBottom = bounds.min.y - position.y;

        // Find the maximum distance (most outside)
        float maxDistance = Mathf.Max(distanceToRight, distanceToLeft, distanceToTop, distanceToBottom);

        return maxDistance;
    }

    /// <summary>
    /// Release arrow by disabling all colliders.
    /// Called when arrow has moved out of grid area.
    /// </summary>
    private void ReleaseArrow()
    {
        // Disable EdgeCollider2D on arrow root
        if (edgeCollider != null)
        {
            edgeCollider.enabled = false;
        }

        // Disable all Collider2D in children (nếu có)
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D col in colliders)
        {
            if (col != null)
            {
                col.enabled = false;
            }
        }

        Debug.Log($"Arrow {gameObject.name} released - all colliders disabled");

        // Destroy arrow after a short delay
        StartCoroutine(DestroyArrowAfterDelay(2f));
    }

    /// <summary>
    /// Destroy arrow after a delay.
    /// </summary>
    private IEnumerator DestroyArrowAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        Destroy(gameObject);
    }

    /// <summary>
    /// Reset move out state (call when arrow returns or resets).
    /// </summary>
    public void ResetMoveOutState()
    {
        hasMovedOut = false;

        // Re-enable all colliders
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        foreach (Collider2D col in colliders)
        {
            if (col != null)
            {
                col.enabled = true;
            }
        }
    }

    /// <summary>
    /// Show tracer LineRenderer - tạo đường thẳng có độ dài 100 theo hướng của head
    /// </summary>
    public void ShowTracer()
    {
        if (tracerRenderer == null)
        {
            Debug.LogWarning("TracerRenderer is not assigned! Cannot show tracer.");
            return;
        }

        if (head == null)
        {
            Debug.LogWarning("Head is null! Cannot show tracer.");
            return;
        }

        // Active tracer LineRenderer
        tracerRenderer.gameObject.SetActive(true);

        // Tính toán điểm đầu và điểm cuối dựa trên headDirection (Vector3)
        // headDirection đã được normalized, nên chỉ cần nhân với 100 để có độ dài 100
        Vector3 startPoint = head.position;
        Vector3 endPoint = head.position + headDirection * 100f;

        // Set 2 điểm cho tracer
        tracerRenderer.positionCount = 2;
        tracerRenderer.SetPosition(0, startPoint);
        tracerRenderer.SetPosition(1, endPoint);
    }

    public void  HideTracer()
    {
        if (tracerRenderer == null)
        {
            Debug.LogWarning("TracerRenderer is not assigned! Cannot hide tracer.");
            return;
        }

        tracerRenderer.gameObject.SetActive(false);
    }

    /// <summary>
    /// Show hint - head và lineRenderer chớp chớp từ originalColor sang movingColor trong 5 giây
    /// </summary>
    public void ShowHint()
    {
        if (!gameObject.activeInHierarchy)
        {
            return;
        }

        // Stop existing hint coroutine if any
        if (hintCoroutine != null)
        {
            StopCoroutine(hintCoroutine);
        }

        hintCoroutine = StartCoroutine(HintBlinkRoutine());
    }

    /// <summary>
    /// Coroutine để chớp chớp màu giữa originalColor và movingColor
    /// </summary>
    private IEnumerator HintBlinkRoutine()
    {
        float duration = 5f; // Tổng thời gian chớp chớp: 5 giây
        float blinkInterval = 0.3f; // Thời gian mỗi lần chớp (có thể điều chỉnh)
        float elapsedTime = 0f;
        bool isMovingColor = false; // Flag để track màu hiện tại

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            // Đổi màu giữa originalColor và movingColor
            if (isMovingColor)
            {
                // Áp dụng movingColor
                ApplyColorToSprites(movingColor);
                if (lineRenderer != null)
                {
                    lineRenderer.startColor = movingColor;
                    lineRenderer.endColor = movingColor;
                }
            }
            else
            {
                // Áp dụng originalColor
                ApplyColorToSprites(originalColor);
                if (lineRenderer != null)
                {
                    lineRenderer.startColor = originalLineStartColor;
                    lineRenderer.endColor = originalLineEndColor;
                }
            }

            // Đợi blinkInterval trước khi đổi màu tiếp
            yield return new WaitForSeconds(blinkInterval);

            // Đổi flag để chớp sang màu khác
            isMovingColor = !isMovingColor;
        }

        // Đảm bảo trả về màu gốc sau khi kết thúc
        ResetToOriginalVisualColor();

        hintCoroutine = null;
    }

    /// <summary>
    /// Find obstacles (other arrows) in front of head using raycast
    /// Returns the number of unique arrows detected
    /// </summary>
    public int FindObstacle()
    {
        if (head == null || boardManager == null)
        {
            obstacleCount = 0;
            return 0;
        }

        // Get grid size from BoardManager
        LevelData levelData = boardManager.GetLevelData();
        if (levelData == null || levelData.size == null)
        {
            obstacleCount = 0;
            return 0;
        }

        // Calculate raycast distance: max(gridWidth, gridHeight) * nodeSpacing
        float nodeSpacing = boardManager.GetNodeSpacing();
        int gridWidth = levelData.size.x;
        int gridHeight = levelData.size.y;
        float raycastDistance = Mathf.Max(gridWidth, gridHeight) * nodeSpacing;

        // Get head position and direction
        Vector3 headPosition = head.position;
        // Use headDirection directly (already normalized)
        Vector3 rayDirection = headDirection;

        // Calculate raycast end position for visualization
        raycastEndPosition = headPosition + rayDirection * raycastDistance;

        // Perform raycast
        RaycastHit2D[] hits = Physics2D.RaycastAll(headPosition, rayDirection, raycastDistance);

        // Count unique arrows hit (excluding this arrow)
        HashSet<ArrowComponent> uniqueArrows = new HashSet<ArrowComponent>();
        // Count walls and wayblocks
        int wallCount = 0;
        int wayBlockCount = 0;
        HashSet<GameObject> uniqueWalls = new HashSet<GameObject>(); // Track unique walls
        HashSet<GameObject> uniqueWayBlocks = new HashSet<GameObject>(); // Track unique wayblocks

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null) continue;

            // Check if hit object is a Wall (tag = "Wall")
            if (hit.collider.CompareTag("Wall"))
            {
                // Count unique walls (by GameObject)
                if (!uniqueWalls.Contains(hit.collider.gameObject))
                {
                    uniqueWalls.Add(hit.collider.gameObject);
                    wallCount++;
                }
                continue; // Wall is an obstacle, skip arrow checking
            }

            // Check if hit object has WayBlock component
            WayBlock wayBlock = hit.collider.GetComponent<WayBlock>();
            if (wayBlock == null)
            {
                // Try to find WayBlock in parent
                wayBlock = hit.collider.GetComponentInParent<WayBlock>();
            }

            if (wayBlock != null)
            {
                // Count unique wayblocks (by GameObject)
                if (!uniqueWayBlocks.Contains(wayBlock.gameObject))
                {
                    uniqueWayBlocks.Add(wayBlock.gameObject);
                    wayBlockCount++;
                }
                continue; // WayBlock is an obstacle, skip arrow checking
            }

            // Check if hit object is an arrow component
            ArrowComponent hitArrow = null;
            hitArrow = hit.collider.GetComponent<ArrowComponent>();
            
            // Nếu không phải ArrowComponent, kiểm tra xem có phải ArrrowHead không
            if (hitArrow == null)
            {
                ArrrowHead arrowHead = hit.collider.GetComponent<ArrrowHead>();
                if (arrowHead != null && arrowHead.arrow != null)
                {
                    // Hit vào ArrrowHead, lấy ArrowComponent từ arrowHead.arrow
                    hitArrow = arrowHead.arrow;
                }
            }

            // Nếu vẫn chưa tìm thấy, có thể là EdgeCollider2D của arrow khác
            if (hitArrow == null)
            {
                // Tìm ArrowComponent trong parent của collider
                hitArrow = hit.collider.GetComponentInParent<ArrowComponent>();
            }

            if (hitArrow == null || hitArrow == this) continue; // Skip if it's this arrow or no arrow component

            // Add to unique arrows set
            uniqueArrows.Add(hitArrow);
        }

        // Total obstacle count = unique arrows + walls + wayblocks
        obstacleCount = uniqueArrows.Count + wallCount + wayBlockCount;

        return obstacleCount;
    }

    /// <summary>
    /// Get the current obstacle count (call FindObstacle() first to update)
    /// </summary>
    public int GetObstacleCount()
    {
        return obstacleCount;
    }

    // Draw movePath and moveOutPosition in Scene view for debugging
    /*
    private void OnDrawGizmos()
    {
        // Draw movePath (chỉ khi drawMovePath = true)
        if (drawMovePath && movePath != null && movePath.Count >= 2)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < movePath.Count - 1; i++)
            {
                Gizmos.DrawLine(movePath[i], movePath[i + 1]);
            }

            // Draw small spheres at each waypoint
            Gizmos.color = Color.red;
            for (int i = 0; i < movePath.Count; i++)
            {
                Gizmos.DrawWireSphere(movePath[i], 0.1f);
            }
        }

        // Draw moveOutPosition if head exists
        if (head != null && moveOutPosition != Vector3.zero)
        {
            // Draw sphere at moveOutPosition
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(moveOutPosition, 0.2f);

            // Draw solid sphere for better visibility
            Gizmos.color = new Color(0, 1, 1, 0.3f); // Semi-transparent cyan
            Gizmos.DrawSphere(moveOutPosition, 0.15f);
        }

        // Draw current position markers
        if (head != null)
        {
            // Draw head position
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(head.position, 0.15f);
        }

        // Draw body node positions
        if (bodyNodeList != null && bodyNodeList.Count > 0)
        {
            Gizmos.color = Color.blue;
            foreach (Transform bodyNode in bodyNodeList)
            {
                if (bodyNode != null)
                {
                    Gizmos.DrawWireSphere(bodyNode.position, 0.1f);
                }
            }
        }

#if UNITY_EDITOR
        // Draw labels for debugging
        if (head != null && movePath != null && movePath.Count > 0)
        {
            // Label at head
            UnityEditor.Handles.Label(head.position + Vector3.up * 0.3f, 
                $"Head\nDistance: {currentDistance:F2}\nMoving: {isMoving}",
                new GUIStyle()
                {
                    normal = new GUIStyleState() { textColor = Color.white },
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                });

            // Label at moveOutPosition
            if (moveOutPosition != Vector3.zero)
            {
                UnityEditor.Handles.Label(moveOutPosition + Vector3.up * 0.3f, 
                    "MoveOut",
                    new GUIStyle()
                    {
                        normal = new GUIStyleState() { textColor = Color.cyan },
                        fontSize = 12,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter
                    });
            }
        }
#endif

        // Draw obstacle detection raycast
        if (showObstacleRaycast && head != null)
        {
            Vector3 headPosition = head.position;

            // Draw raycast line
            Gizmos.color = raycastColor;
            Gizmos.DrawLine(headPosition, raycastEndPosition);

            // Draw arrow at the end
            Vector3 direction = (raycastEndPosition - headPosition).normalized;
            Vector3 arrowSize = direction * 0.3f;
            Vector3 perpendicular = new Vector3(-direction.y, direction.x, 0) * 0.15f;
            // Gizmos.DrawLine(raycastEndPosition, raycastEndPosition - arrowSize + perpendicular);
            // Gizmos.DrawLine(raycastEndPosition, raycastEndPosition - arrowSize - perpendicular);

            // Draw obstacle count text in Scene view (chỉ khi drawObstacleCount = true)
            if (drawObstacleCount)
            {
                Vector3 textPosition = headPosition + direction * 0.5f + new Vector3(0, 0.3f, 0);

#if UNITY_EDITOR
                // Choose color based on obstacle count
                Color textColor = obstacleCount == 0 ? Color.green :
                                 obstacleCount <= 2 ? new Color(1f, 0.6f, 0f) : Color.red;

                UnityEditor.Handles.Label(textPosition, $"Obstacles: {obstacleCount}",
                    new GUIStyle()
                    {
                        normal = new GUIStyleState() { textColor = textColor },
                        fontSize = 16,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter
                    });
#endif
            }
        }
    }
    */
}

