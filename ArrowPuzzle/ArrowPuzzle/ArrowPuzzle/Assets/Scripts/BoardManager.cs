using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Lofelt.NiceVibrations;

public class BoardManager : MonoBehaviour
{
    [Header("Level Settings")]
    [SerializeField] private TextAsset currentLevel; // File JSON của level (deprecated - now loaded from GameManager)

    [Header("Prefabs")]
    [SerializeField] private GameObject nodePrefab; // Prefab của node (hình tròn)
    [SerializeField] private GameObject arrowPrefab; // Prefab của Arrow (chứa ArrowComponent, LineRenderer, Head)
    [SerializeField] private GameObject blackHolePrefab; // Prefab của BlackHole
    [SerializeField] private GameObject wayBlockerPrefab; // Prefab của WayBlocker
    [SerializeField] private GameObject portalPrefab; // Prefab của Portal
    [SerializeField] private ArrowColorConfig arrowColorConfig; // Arrow color config (duy nhất cho tất cả arrows)

    [Header("Grid Settings")]
    [SerializeField] private float nodeSpacing = 1.0f; // Khoảng cách giữa các node
    [SerializeField] private Vector3 gridOffset = Vector3.zero; // Offset để căn chỉnh grid

    [Header("Grid Area Settings")]
    [SerializeField] private bool showGridArea = true; // Show grid area border
    [SerializeField] private Color gridAreaColor = new Color(0.5f, 0.5f, 0.5f, 0.3f); // Grid area background color
    [SerializeField] private Color gridBorderColor = Color.white; // Grid border color
    [SerializeField] private float borderWidth = 0.1f; // Border line width

    [Header("Camera")]
    [SerializeField] private CameraController cameraController; // Camera controller reference

    private LevelData levelData;
    private GameObject[,] nodeGrid; // Lưu trữ các node đã spawn
    private Transform boardContainer; // Container để chứa các node
    private Transform nodeContainer; // Container riêng cho các node
    private Transform arrowContainer; // Container riêng cho các arrow
    private Transform blackHoleContainer; // Container riêng cho các black holes
    private Transform wayBlockerContainer; // Container riêng cho các way blockers
    private Transform portalContainer; // Container riêng cho các portals
    private List<ArrowComponent> arrows = new List<ArrowComponent>(); // Danh sách các arrow đã spawn
    private List<GameObject> blackHoles = new List<GameObject>(); // Danh sách các black holes đã spawn
    private List<GameObject> wayBlockers = new List<GameObject>(); // Danh sách các way blockers đã spawn
    private List<GameObject> portals = new List<GameObject>(); // Danh sách các portals đã spawn
    private GameObject gridAreaObject; // Grid area visualization
    private ArrowComponent currentHintArrow = null; // Arrow currently showing hint
    private List<ArrowComponent> hintedArrows = new List<ArrowComponent>(); // Arrows đã từng show hint (bị loại bỏ khỏi tìm kiếm)

    [Header("Level Progress")]
    private int totalArrowCount = 0; // Total number of arrows in the level
    private int escapedArrowCount = 0; // Number of arrows that have escaped

    public void Start()
    {

    }

    public void Update()
    {
        // Check if game is in Play state
        if (!GameManager.Instance.IsState(GameState.Play))
        {
            return;
        }

        // Check if user is interacting with UI (mouse or touch)
        if (IsPointerOverUI())
        {
            return; // User is interacting with UI, don't process game input
        }

        // Handle tap/click input
        HandleTapInput();

        // Handle hint key (H)
        if (Input.GetKeyDown(KeyCode.H))
        {
            SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
            ShowHint();
        }
    }

    // Cache raycast results list to avoid allocations
    private List<RaycastResult> raycastResultsCache = new List<RaycastResult>();

    /// <summary>
    /// Check if pointer (mouse/touch converted to mouse by Input Manager) is over UI element
    /// Uses EventSystem.RaycastAll - works reliably after fixing Input Handling settings
    /// Compatible with Input Manager (old input system)
    /// </summary>
    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        // Create PointerEventData with mouse position
        PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
        pointerEventData.position = Input.mousePosition;

        // Clear and reuse cached list
        raycastResultsCache.Clear();

        // Raycast against UI elements
        EventSystem.current.RaycastAll(pointerEventData, raycastResultsCache);

        // Check if any UI element was hit
        foreach (RaycastResult result in raycastResultsCache)
        {
            if (result.gameObject != null && result.gameObject.GetComponent<Graphic>() != null)
            {
                return true;
            }
        }

        return false;
    }

    // Initialize the board
    public void Init()
    {
        // Create container for board elements
        boardContainer = new GameObject("BoardContainer").transform;
        boardContainer.SetParent(transform);
        boardContainer.localPosition = Vector3.zero;

        // Create container for nodes
        nodeContainer = new GameObject("Node").transform;
        nodeContainer.SetParent(transform);
        nodeContainer.localPosition = Vector3.zero;

        // Parse JSON data
        LoadLevelData();

        // Spawn nodes based on grid size
        SpawnNodes();

        // Draw grid area
        if (showGridArea)
        {
            DrawGridArea();
        }

        // Spawn arrows based on level data
        SpawnArrows();

        // Spawn black holes, way blockers, and portals
        SpawnBlackHoles();
        SpawnWayBlockers();
        SpawnPortals();

        // Initialize camera to fit the grid
        InitializeCamera();
        if (GameManager.Instance.GetCurrentLevel() == 1)
            GameManager.Instance.GetUIManager().TutorialPanel.Show();
    }

    // Load and parse level data from JSON
    private void LoadLevelData()
    {
        // Get current level from GameManager
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManager.Instance is null! Cannot load level data.");
            return;
        }

        int levelNumber = GameManager.Instance.GetCurrentLevel();

        // Load level file from Resources
        string levelFileName = $"lv{levelNumber}";
        TextAsset levelFile = Resources.Load<TextAsset>($"JsonLevels/{levelFileName}");

        if (levelFile == null)
        {
            Debug.LogError($"Level file not found: JsonLevels/{levelFileName}.json");
            return;
        }

        try
        {
            levelData = JsonConvert.DeserializeObject<LevelData>(levelFile.text);
            
            // Parse blackHoles and wayBlockers manually because JSON structure is {"position": {"x": 8, "y": 9}}
            // but LevelData expects List<GridPosition> directly
            JObject jsonObject = JObject.Parse(levelFile.text);
            
            // Parse blackHoles
            if (jsonObject["blackHoles"] != null)
            {
                JArray blackHolesArray = jsonObject["blackHoles"] as JArray;
                if (blackHolesArray != null)
                {
                    levelData.blackHoles = new List<GridPosition>();
                    foreach (var holeObj in blackHolesArray)
                    {
                        var position = holeObj["position"];
                        if (position != null)
                        {
                            int x = position["x"]?.Value<int>() ?? 0;
                            int y = position["y"]?.Value<int>() ?? 0;
                            GridPosition gridPos = new GridPosition();
                            gridPos.x = x;
                            gridPos.y = y;
                            levelData.blackHoles.Add(gridPos);
                        }
                    }
                }
            }
            
            // Parse wayBlockers
            if (jsonObject["wayBlockers"] != null)
            {
                JArray wayBlockersArray = jsonObject["wayBlockers"] as JArray;
                if (wayBlockersArray != null)
                {
                    levelData.wayBlockers = new List<WayBlockerData>();
                    foreach (var blockerObj in wayBlockersArray)
                    {
                        var position = blockerObj["position"];
                        int lockTime = blockerObj["lockTime"]?.Value<int>() ?? 3; // Default lockTime = 3 if not specified
                        
                        if (position != null)
                        {
                            int x = position["x"]?.Value<int>() ?? 0;
                            int y = position["y"]?.Value<int>() ?? 0;
                            
                            GridPosition gridPos = new GridPosition();
                            gridPos.x = x;
                            gridPos.y = y;
                            
                            WayBlockerData wayBlockerData = new WayBlockerData();
                            wayBlockerData.position = gridPos;
                            wayBlockerData.lockTime = lockTime;
                            
                            levelData.wayBlockers.Add(wayBlockerData);
                        }
                    }
                }
            }
            
            Debug.Log($"Loaded level {levelNumber}: {levelData.name}, Grid size: {levelData.size.x}x{levelData.size.y}");
            Debug.Log($"BlackHoles: {levelData.blackHoles?.Count ?? 0}, WayBlockers: {levelData.wayBlockers?.Count ?? 0}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to parse level data: {e.Message}");
        }
    }

    // Spawn all nodes based on grid size
    private void SpawnNodes()
    {
        if (levelData == null || levelData.size == null)
        {
            Debug.LogError("Level data is invalid!");
            return;
        }

        if (nodePrefab == null)
        {
            Debug.LogError("Node prefab is not assigned!");
            return;
        }

        int gridWidth = levelData.size.x;
        int gridHeight = levelData.size.y;

        // Initialize node grid array
        nodeGrid = new GameObject[gridWidth, gridHeight];

        // Calculate center offset to center the grid
        Vector3 centerOffset = new Vector3(
            -(gridWidth - 1) * nodeSpacing / 2f,
            -(gridHeight - 1) * nodeSpacing / 2f,
            0
        );

        // Spawn nodes for each position in the grid
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                Vector3 nodePosition = new Vector3(
                    x * nodeSpacing,
                    y * nodeSpacing,
                    0
                ) + centerOffset + gridOffset;

                GameObject node = Instantiate(nodePrefab, nodePosition, Quaternion.identity, nodeContainer);
                node.name = $"Node_{x}_{y}";

                // Store reference to the node
                nodeGrid[x, y] = node;

                // You can add a Node component to store grid position
                // Node nodeComponent = node.GetComponent<Node>();
                // if (nodeComponent != null)
                // {
                //     nodeComponent.SetGridPosition(x, y);
                // }
            }
        }

        Debug.Log($"Spawned {gridWidth * gridHeight} nodes");
    }

    // ---------------- ARROW SPAWN LOGIC (ArrowComponent) ----------------

    // Spawn all arrows based on arrow data (dùng ArrowComponent thay cho SnakeManager)
    private void SpawnArrows()
    {
        if (levelData == null || levelData.arrows == null || levelData.arrows.Count == 0)
        {
            Debug.LogWarning("No arrows found in level data!");
            return;
        }

        if (arrowPrefab == null)
        {
            Debug.LogError("Arrow prefab is not assigned!");
            return;
        }

        // Create container for arrows if not exists
        if (arrowContainer == null)
        {
            arrowContainer = new GameObject("ArrowContainer").transform;
            arrowContainer.SetParent(transform);
            arrowContainer.localPosition = Vector3.zero;
        }

        // Clear old arrows list if any
        arrows.Clear();

        // Spawn each arrow from arrow data
        for (int i = 0; i < levelData.arrows.Count; i++)
        {
            Arrow arrowData = levelData.arrows[i];

            if (arrowData.nodes == null || arrowData.nodes.Count < 2)
            {
                Debug.LogWarning($"Arrow {i} has insufficient nodes (need at least 2)!");
                continue;
            }

            SpawnArrow(arrowData, i);
        }

        // Cập nhật totalArrowCount (tổng số arrow)
        totalArrowCount = arrows.Count;
        escapedArrowCount = 0;

        Debug.Log($"Spawned {arrows.Count} arrows");
    }

    // Spawn a single arrow based on arrow data
    private void SpawnArrow(Arrow arrowData, int arrowIndex)
    {
        // Create arrow instance
        GameObject arrowObj = Instantiate(arrowPrefab, Vector3.zero, Quaternion.identity, arrowContainer);
        arrowObj.name = $"Arrow_{arrowIndex}";

        ArrowComponent arrow = arrowObj.GetComponent<ArrowComponent>();
        if (arrow == null)
        {
            Debug.LogError("Arrow prefab doesn't have ArrowComponent!");
            Destroy(arrowObj);
            return;
        }

        // Initialize arrow with data (dùng lại logic từ ArrowBoardTest)
        arrow.Init(arrowData, levelData.size, nodeSpacing, gridOffset);

        // Apply color to arrow based on arrowColorConfig
        ApplyArrowColor(arrow, arrowData);

        // Set BoardManager reference để ArrowComponent có thể check grid bounds
        arrow.SetBoardManager(this);

        arrows.Add(arrow);
    }

    // ---------------- BLACK HOLES, WAY BLOCKERS, PORTALS SPAWN LOGIC ----------------

    // Spawn all black holes based on level data
    private void SpawnBlackHoles()
    {
        if (levelData == null || levelData.blackHoles == null || levelData.blackHoles.Count == 0)
        {
            return; // No black holes to spawn
        }

        if (blackHolePrefab == null)
        {
            Debug.LogWarning("BlackHole prefab is not assigned! Cannot spawn black holes.");
            return;
        }

        // Create container for black holes if not exists
        if (blackHoleContainer == null)
        {
            blackHoleContainer = new GameObject("BlackHoleContainer").transform;
            blackHoleContainer.SetParent(transform);
            blackHoleContainer.localPosition = Vector3.zero;
        }

        // Clear old black holes list
        blackHoles.Clear();

        // Spawn each black hole
        for (int i = 0; i < levelData.blackHoles.Count; i++)
        {
            GridPosition gridPos = levelData.blackHoles[i];
            Vector3 worldPos = GridPositionToWorldPosition(gridPos);
            Debug.Log($"Spawning black hole at {gridPos.x}, {gridPos.y}");
            GameObject blackHoleObj = Instantiate(blackHolePrefab, worldPos, Quaternion.identity, blackHoleContainer);
            blackHoleObj.name = $"BlackHole_{i}";

            blackHoles.Add(blackHoleObj);
        }

        Debug.Log($"Spawned {blackHoles.Count} black holes");
    }

    // Spawn all way blockers based on level data
    private void SpawnWayBlockers()
    {
        if (levelData == null || levelData.wayBlockers == null || levelData.wayBlockers.Count == 0)
        {
            return; // No way blockers to spawn
        }

        if (wayBlockerPrefab == null)
        {
            Debug.LogWarning("WayBlocker prefab is not assigned! Cannot spawn way blockers.");
            return;
        }

        // Create container for way blockers if not exists
        if (wayBlockerContainer == null)
        {
            wayBlockerContainer = new GameObject("WayBlockerContainer").transform;
            wayBlockerContainer.SetParent(transform);
            wayBlockerContainer.localPosition = Vector3.zero;
        }

        // Clear old way blockers list
        wayBlockers.Clear();

        // Spawn each way blocker
        for (int i = 0; i < levelData.wayBlockers.Count; i++)
        {
            WayBlockerData wayBlockerData = levelData.wayBlockers[i];
            Vector3 worldPos = GridPositionToWorldPosition(wayBlockerData.position);

            GameObject wayBlockerObj = Instantiate(wayBlockerPrefab, worldPos, Quaternion.identity, wayBlockerContainer);
            wayBlockerObj.name = $"WayBlocker_{i}";

            // Get WayBlock component and set lockTime from JSON
            WayBlock wayBlock = wayBlockerObj.GetComponent<WayBlock>();
            if (wayBlock != null)
            {
                // Set life = lockTime từ JSON
                wayBlock.SetLife(wayBlockerData.lockTime);
            }

            wayBlockers.Add(wayBlockerObj);
        }

        Debug.Log($"Spawned {wayBlockers.Count} way blockers");
    }

    // Spawn all portals based on level data
    private void SpawnPortals()
    {
        if (levelData == null || levelData.portals == null || levelData.portals.Count == 0)
        {
            return; // No portals to spawn
        }

        if (portalPrefab == null)
        {
            Debug.LogWarning("Portal prefab is not assigned! Cannot spawn portals.");
            return;
        }

        // Create container for portals if not exists
        if (portalContainer == null)
        {
            portalContainer = new GameObject("PortalContainer").transform;
            portalContainer.SetParent(transform);
            portalContainer.localPosition = Vector3.zero;
        }

        // Clear old portals list
        portals.Clear();

        // Spawn each portal (both entrance and exit)
        for (int i = 0; i < levelData.portals.Count; i++)
        {
            Portal portalData = levelData.portals[i];

            if (portalData.entrance == null || portalData.exit == null)
            {
                Debug.LogWarning($"Portal {i} has invalid entrance or exit position!");
                continue;
            }

            // Spawn entrance
            Vector3 entrancePos = GridPositionToWorldPosition(portalData.entrance);
            GameObject entranceObj = Instantiate(portalPrefab, entrancePos, Quaternion.identity, portalContainer);
            entranceObj.name = $"Portal_{i}_Entrance";

            // Spawn exit
            Vector3 exitPos = GridPositionToWorldPosition(portalData.exit);
            GameObject exitObj = Instantiate(portalPrefab, exitPos, Quaternion.identity, portalContainer);
            exitObj.name = $"Portal_{i}_Exit";

            // Store both entrance and exit in the list
            portals.Add(entranceObj);
            portals.Add(exitObj);
        }

        Debug.Log($"Spawned {portals.Count} portal objects ({levelData.portals.Count} portals)");
    }

    // Helper function to convert GridPosition to world position
    // Note: Treat levelData coordinates as bottom-left origin (Y=0 at bottom, Y increases upward)
    // Unity world also uses bottom-left origin, so no Y inversion needed
    // When JSON stores Y=0 at top, we treat it as if it's already bottom-left origin
    private Vector3 GridPositionToWorldPosition(GridPosition gridPos)
    {
        if (levelData == null || levelData.size == null)
        {
            Debug.LogError("Level data is invalid! Cannot convert grid position.");
            return Vector3.zero;
        }

        int gridWidth = levelData.size.x;
        int gridHeight = levelData.size.y;

        Vector3 centerOffset = new Vector3(
            -(gridWidth - 1) * nodeSpacing / 2f,
            -(gridHeight - 1) * nodeSpacing / 2f,
            0
        );

        // Use gridPos.y directly as bottom-left origin (no Y inversion)
        // levelData Y=0 -> Unity Y = 0 (both at bottom)
        // levelData Y=gridHeight-1 -> Unity Y = (gridHeight - 1) * nodeSpacing (both at top)
        Vector3 worldPos = new Vector3(
            gridPos.x * nodeSpacing,
            gridPos.y * nodeSpacing,
            0
        ) + centerOffset + gridOffset;
        return worldPos;
    }

    /// <summary>
    /// Apply color to arrow (head and all body nodes) based on arrowData.color index
    /// </summary>
    private void ApplyArrowColor(ArrowComponent arrow, Arrow arrowData)
    {
        if (arrowColorConfig == null)
        {
            Debug.LogWarning("ArrowColorConfig is not assigned! Cannot apply color to arrow.");
            return;
        }

        // Get color index from arrow data
        int colorIndex = arrowData.color;

        // Validate index and apply color
        if (colorIndex >= 0 && colorIndex < arrowColorConfig.colors.Length)
        {
            arrow.SetArrowColor(arrowColorConfig.colors[colorIndex]);
        }
        else
        {
            Debug.LogWarning($"Arrow color index {colorIndex} is out of range! Available colors: {arrowColorConfig.colors.Length}. Using default white.");
            arrow.SetArrowColor(Color.white);
        }
    }

    // Draw grid area (background and border)
    private void DrawGridArea()
    {
        if (levelData == null || levelData.size == null)
        {
            Debug.LogError("Level data is invalid! Cannot draw grid area.");
            return;
        }

        int gridWidth = levelData.size.x;
        int gridHeight = levelData.size.y;

        // Create grid area container
        gridAreaObject = new GameObject("GridArea");
        gridAreaObject.transform.SetParent(transform);
        gridAreaObject.transform.localPosition = Vector3.zero;

        // Calculate grid bounds
        float worldWidth = (gridWidth - 1) * nodeSpacing;
        float worldHeight = (gridHeight - 1) * nodeSpacing;

        // Create background quad
        CreateGridBackground(worldWidth, worldHeight);

        // Create border lines
        CreateGridBorder(worldWidth, worldHeight);

        Debug.Log($"Grid area drawn: {gridWidth}x{gridHeight}");
    }

    // Create background quad for grid area
    private void CreateGridBackground(float worldWidth, float worldHeight)
    {
        GameObject background = new GameObject("Background");
        background.transform.SetParent(gridAreaObject.transform);
        background.transform.localPosition = gridOffset;

        // Add sprite renderer
        SpriteRenderer sr = background.AddComponent<SpriteRenderer>();

        // Create a white sprite (will be tinted with color)
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        sr.sprite = sprite;
        sr.color = gridAreaColor;

        // Scale to match grid size
        background.transform.localScale = new Vector3(worldWidth + nodeSpacing, worldHeight + nodeSpacing, 1);

        // Set sorting order behind everything
        sr.sortingOrder = -1000;
    }

    // Create border lines for grid area
    private void CreateGridBorder(float worldWidth, float worldHeight)
    {
        GameObject border = new GameObject("Border");
        border.transform.SetParent(gridAreaObject.transform);
        border.transform.localPosition = gridOffset;

        LineRenderer lineRenderer = border.AddComponent<LineRenderer>();

        // Configure line renderer
        lineRenderer.startWidth = borderWidth;
        lineRenderer.endWidth = borderWidth;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = gridBorderColor;
        lineRenderer.endColor = gridBorderColor;
        lineRenderer.sortingOrder = -999; // Above background but below nodes
        lineRenderer.useWorldSpace = false;

        // Calculate corner positions (with half node spacing padding)
        float halfWidth = (worldWidth + nodeSpacing) / 2f;
        float halfHeight = (worldHeight + nodeSpacing) / 2f;

        // Set border positions (closed rectangle)
        lineRenderer.positionCount = 5;
        lineRenderer.SetPosition(0, new Vector3(-halfWidth, -halfHeight, 0)); // Bottom-left
        lineRenderer.SetPosition(1, new Vector3(halfWidth, -halfHeight, 0));  // Bottom-right
        lineRenderer.SetPosition(2, new Vector3(halfWidth, halfHeight, 0));   // Top-right
        lineRenderer.SetPosition(3, new Vector3(-halfWidth, halfHeight, 0));  // Top-left
        lineRenderer.SetPosition(4, new Vector3(-halfWidth, -halfHeight, 0)); // Back to bottom-left (close)
    }

    // Get node at specific grid position
    public GameObject GetNodeAt(int x, int y)
    {
        if (nodeGrid == null || x < 0 || y < 0 || x >= levelData.size.x || y >= levelData.size.y)
        {
            return null;
        }

        return nodeGrid[x, y];
    }

    // Get current level data
    public LevelData GetLevelData()
    {
        return levelData;
    }

    // Get node spacing
    public float GetNodeSpacing()
    {
        return nodeSpacing;
    }

    // Get grid bounds (area where nodes are spawned)
    public Bounds GetGridBounds()
    {
        if (levelData == null || levelData.size == null)
        {
            Debug.LogWarning("Level data is not loaded, returning empty bounds!");
            return new Bounds(Vector3.zero, Vector3.zero);
        }

        int gridWidth = levelData.size.x;
        int gridHeight = levelData.size.y;

        // Calculate center offset (same as in SpawnNodes)
        Vector3 centerOffset = new Vector3(
            -(gridWidth - 1) * nodeSpacing / 2f,
            -(gridHeight - 1) * nodeSpacing / 2f,
            0
        );

        // Calculate bounds center
        Vector3 boundsCenter = new Vector3(
            (gridWidth - 1) * nodeSpacing / 2f,
            (gridHeight - 1) * nodeSpacing / 2f,
            0
        ) + centerOffset + gridOffset;

        // Calculate bounds size
        Vector3 boundsSize = new Vector3(
            (gridWidth - 1) * nodeSpacing,
            (gridHeight - 1) * nodeSpacing,
            0
        );

        return new Bounds(boundsCenter, boundsSize);
    }

    /// <summary>
    /// Called by ArrowComponent when an arrow has escaped
    /// </summary>
    public void OnArrowEscaped(ArrowComponent arrow)
    {
        if (arrow == null) return;

        // Increment escaped count
        escapedArrowCount++;

        // Remove from arrows list
        arrows.Remove(arrow);

        // Remove from hinted arrows list if exists
        if (hintedArrows.Contains(arrow))
        {
            hintedArrows.Remove(arrow);
        }

        // Clear current hint if this was the hint arrow
        if (currentHintArrow == arrow)
        {
            currentHintArrow = null;
        }

        // Giảm life cho tất cả WayBlocks
        DecreaseWayBlockLives();

        // Update GameUI move count text
        if (GameManager.Instance != null)
        {
            UIManager uiManager = GameManager.Instance.GetUIManager();
            if (uiManager != null && uiManager.GameUI != null)
            {
                uiManager.GameUI.UpdateMoveCountText();
            }
        }

        // Check if level is cleared
        CheckLevelClear();
    }

    /// <summary>
    /// Giảm life cho tất cả WayBlocks khi arrow escape
    /// </summary>
    private void DecreaseWayBlockLives()
    {
        // Lặp ngược để tránh lỗi khi remove item trong list
        for (int i = wayBlockers.Count - 1; i >= 0; i--)
        {
            if (wayBlockers[i] == null)
            {
                wayBlockers.RemoveAt(i);
                continue;
            }

            WayBlock wayBlock = wayBlockers[i].GetComponent<WayBlock>();
            if (wayBlock != null)
            {
                wayBlock.DecreaseLife();
                
                // Nếu WayBlock bị destroy (life = 0), nó sẽ tự destroy
                // Nhưng cần remove khỏi list nếu đã bị destroy
                if (wayBlockers[i] == null)
                {
                    wayBlockers.RemoveAt(i);
                }
            }
        }
    }

    /// <summary>
    /// Check if all arrows have escaped to clear the level
    /// </summary>
    private void CheckLevelClear()
    {
        if (escapedArrowCount >= totalArrowCount && totalArrowCount > 0)
        {
            Debug.Log($"<color=green>LEVEL CLEAR!</color> All {totalArrowCount} arrows have escaped!");
            OnLevelClear();
        }
    }

    /// <summary>
    /// Called when level is cleared
    /// Override or extend this method to add level clear logic (UI, next level, etc.)
    /// </summary>
    private void OnLevelClear()
    {
        Debug.Log("Level Clear! Ready for next level...");

        // Notify GameManager that level is cleared
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnLevelClear();
        }
    }

    /// <summary>
    /// Get total number of arrows in the level
    /// </summary>
    public int GetTotalArrowCount()
    {
        return totalArrowCount;
    }

    /// <summary>
    /// Get number of arrows that have escaped
    /// </summary>
    public int GetEscapedArrowCount()
    {
        return escapedArrowCount;
    }

    // Initialize camera to fit the grid
    private void InitializeCamera()
    {
        if (cameraController == null)
        {
            Debug.LogWarning("CameraController is not assigned! Camera will not be adjusted.");
            return;
        }

        if (levelData == null || levelData.size == null)
        {
            Debug.LogError("Level data is invalid! Cannot initialize camera.");
            return;
        }

        // Get grid dimensions
        int gridWidth = levelData.size.x;
        int gridHeight = levelData.size.y;

        // Call camera controller to adjust camera
        cameraController.InitCamera(gridWidth, gridHeight, nodeSpacing, gridOffset);

        Debug.Log($"Camera initialized for grid {gridWidth}x{gridHeight}");
    }

    // Public method to reinitialize camera (can be called from outside)
    public void ReinitializeCamera()
    {
        InitializeCamera();
    }

    // Set grid area visibility
    public void SetGridAreaVisible(bool visible)
    {
        showGridArea = visible;
        if (gridAreaObject != null)
        {
            gridAreaObject.SetActive(visible);
        }
    }

    // Show hint for an arrow with 0 obstacles
    public void ShowHint()
    {
        // Hide current hint if any
        if (currentHintArrow != null)
        {
            HideHint();
        }

        // Calculate obstacle count for all arrows (one-time calculation)
        CalculateObstacleCountsForAllArrows();

        // Find an arrow with 0 obstacles
        ArrowComponent hintArrow = FindArrowWithNoObstacles();

        if (hintArrow == null)
        {
            Debug.Log("No arrow with 0 obstacles found!");
            return;
        }

        // Show hint for this arrow (using ShowHint() method on ArrowComponent)
        currentHintArrow = hintArrow;

        // Add to hinted arrows list (won't be hinted again)
        if (!hintedArrows.Contains(hintArrow))
        {
            hintedArrows.Add(hintArrow);
        }

        // Call ShowHint() on ArrowComponent to start blinking effect
        hintArrow.ShowHint();

        Debug.Log($"Showing hint for {hintArrow.gameObject.name} (Total hinted: {hintedArrows.Count}/{arrows.Count})");
    }

    // Hide current hint
    private void HideHint()
    {
        if (currentHintArrow == null)
        {
            return;
        }

        // Note: ArrowComponent.ShowHint() runs for 5 seconds and automatically stops
        // We just need to clear the reference here
        // If needed, we can add a StopHint() method to ArrowComponent later

        Debug.Log($"Hiding hint for {currentHintArrow.gameObject.name}");
        currentHintArrow = null;
    }

    /// <summary>
    /// Calculate obstacle count for all arrows (one-time calculation when showing hint)
    /// </summary>
    private void CalculateObstacleCountsForAllArrows()
    {
        foreach (ArrowComponent arrow in arrows)
        {
            if (arrow != null)
            {
                arrow.FindObstacle();
            }
        }
    }

    // Find an arrow with 0 obstacles (excluding already hinted arrows)
    private ArrowComponent FindArrowWithNoObstacles()
    {
        foreach (ArrowComponent arrow in arrows)
        {
            if (arrow != null && arrow.GetObstacleCount() == 0)
            {
                // Skip if this arrow has already been hinted
                if (hintedArrows.Contains(arrow))
                {
                    continue;
                }

                return arrow;
            }
        }
        return null;
    }

    // Called when an arrow starts running - hide hint if it's the hint arrow
    public void OnArrowStartRunning(ArrowComponent arrow)
    {
        if (arrow == currentHintArrow)
        {
            HideHint();
        }
    }

    // Get number of arrows that have been hinted
    public int GetHintedArrowsCount()
    {
        return hintedArrows.Count;
    }

    // Reset hinted arrows list (useful for retry or debugging)
    public void ResetHintedArrows()
    {
        if (currentHintArrow != null)
        {
            HideHint();
        }
        hintedArrows.Clear();
        Debug.Log("Hinted arrows list cleared! Can hint again.");
    }

    /// <summary>
    /// Show tracer for all arrows that are not currently moving
    /// </summary>
    public void ShowTracer()
    {
        int tracerCount = 0;
        
        foreach (ArrowComponent arrow in arrows)
        {
            if (arrow != null && !arrow.IsMoving())
            {
                arrow.ShowTracer();
                tracerCount++;
            }
        }
        
        Debug.Log($"ShowTracer() called for {tracerCount} arrows (not moving)");
    }
    public void HideTracer()
    {
        foreach (ArrowComponent arrow in arrows)
        {
            if (arrow != null)
            {
                arrow.HideTracer();
            }
        }
    }

    // Handle tap input to activate arrow
    private void HandleTapInput()
    {
        // Only handle tap on mouse button UP (when user releases)
        if (Input.GetMouseButtonUp(0))
        {
            // Check if this was a quick tap (not a drag or long press)
            if (cameraController != null && !cameraController.IsQuickTap())
            {
                // Not a quick tap - either dragged or held too long
                return;
            }

            // Check if camera exists
            if (Camera.main == null)
            {
                Debug.LogError("Main camera not found!");
                return;
            }

            // Get mouse position in world space
            Vector3 mousePos3D = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Vector2 mousePosition = new Vector2(mousePos3D.x, mousePos3D.y);

            // Use OverlapPoint to detect collider at exact position
            Collider2D hitCollider = Physics2D.OverlapPoint(mousePosition);

            if (hitCollider != null)
            {
                // ---------------- ARROW CLICK (ArrowComponent) ----------------
                // Ưu tiên xử lý ArrowComponent / ArrrowHead nếu có
                if (hitCollider.CompareTag("Arrow"))
                {
                    ArrowComponent arrow = hitCollider.GetComponent<ArrowComponent>();
                    if (arrow != null)
                    {
                        OnArrowClicked(arrow);
                        return;
                    }
                }
                else if (hitCollider.CompareTag("Head"))
                {
                    ArrrowHead arrowHead = hitCollider.GetComponent<ArrrowHead>();
                    if (arrowHead != null && arrowHead.arrow != null)
                    {
                        OnArrowClicked(arrowHead.arrow);
                        return;
                    }
                }

            }
        }
    }

    // Handle arrow click event (ArrowComponent)
    private void OnArrowClicked(ArrowComponent arrow)
    {
        if (arrow == null)
            return;

        // Check if arrow is already moving
        if (arrow.IsMoving())
        {
            Debug.Log($"Arrow {arrow.gameObject.name} is already moving!");
            return;
        }

        // Hide hint if this is the hint arrow
        OnArrowStartRunning(arrow);

        // Activate arrow run
        SoundManager.Instance.PlaySFX(SoundManager.Instance.snakeMoveClip);
        arrow.Run();
        HapticPatterns.PlayPreset(HapticPatterns.PresetType.MediumImpact);
        Debug.Log($"Arrow {arrow.gameObject.name} clicked! Starting movement...");

        if (GameManager.Instance.GetCurrentLevel() == 1)
            GameManager.Instance.GetUIManager().TutorialPanel.Hide();
    }

    // Clear all nodes and arrows (useful for reloading level)
    public void ClearBoard()
    {
        // Clear hint
        currentHintArrow = null;
        hintedArrows.Clear();

        // Clear arrows
        foreach (ArrowComponent arrow in arrows)
        {
            if (arrow != null)
            {
                Destroy(arrow.gameObject);
            }
        }
        arrows.Clear();

        // Clear black holes
        foreach (GameObject blackHole in blackHoles)
        {
            if (blackHole != null)
            {
                Destroy(blackHole);
            }
        }
        blackHoles.Clear();

        // Clear way blockers
        foreach (GameObject wayBlocker in wayBlockers)
        {
            if (wayBlocker != null)
            {
                Destroy(wayBlocker);
            }
        }
        wayBlockers.Clear();

        // Clear portals
        foreach (GameObject portal in portals)
        {
            if (portal != null)
            {
                Destroy(portal);
            }
        }
        portals.Clear();

        // Clear board container
        if (boardContainer != null)
        {
            Destroy(boardContainer.gameObject);
            boardContainer = null;
        }

        // Clear node container
        if (nodeContainer != null)
        {
            Destroy(nodeContainer.gameObject);
            nodeContainer = null;
        }

        // Clear arrow container
        if (arrowContainer != null)
        {
            Destroy(arrowContainer.gameObject);
            arrowContainer = null;
        }

        // Clear black hole container
        if (blackHoleContainer != null)
        {
            Destroy(blackHoleContainer.gameObject);
            blackHoleContainer = null;
        }

        // Clear way blocker container
        if (wayBlockerContainer != null)
        {
            Destroy(wayBlockerContainer.gameObject);
            wayBlockerContainer = null;
        }

        // Clear portal container
        if (portalContainer != null)
        {
            Destroy(portalContainer.gameObject);
            portalContainer = null;
        }

        // Clear grid area
        if (gridAreaObject != null)
        {
            Destroy(gridAreaObject);
            gridAreaObject = null;
        }

        nodeGrid = null;
        levelData = null;
    }
}

