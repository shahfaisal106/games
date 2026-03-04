using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;
using System;

public class ArrowBoardTest : MonoBehaviour
{
    [Header("Level Settings")]
    [SerializeField] private int testLevelNumber = 1; // Level number to test

    [Header("Prefabs")]
    [SerializeField] private GameObject nodePrefab; // Prefab của node (hình tròn)
    [SerializeField] private GameObject arrowPrefab; // Prefab của Arrow (có ArrowComponent, Renderer LineRenderer, và Head GameObject)

    [Header("Grid Settings")]
    [SerializeField] private float nodeSpacing = 1.0f; // Khoảng cách giữa các node
    [SerializeField] private Vector3 gridOffset = Vector3.zero; // Offset để căn chỉnh grid

    private LevelData levelData;
    private GameObject[,] nodeGrid; // Lưu trữ các node đã spawn
    private Transform nodeContainer; // Container riêng cho các node
    private List<ArrowComponent> arrows = new List<ArrowComponent>(); // Danh sách các arrow đã spawn
    private Transform arrowContainer; // Container để chứa các arrow

    public void Start()
    {
        Init();
    }

    public void Update()
    {
        // Handle tap/click input to activate arrow
        HandleTapInput();
    }

    // Initialize the test board
    public void Init()
    {
        // Clear existing board first
        ClearBoard();

        // Create container for nodes
        nodeContainer = new GameObject("NodeContainer").transform;
        nodeContainer.SetParent(transform);
        nodeContainer.localPosition = Vector3.zero;

        // Parse JSON data
        LoadLevelData();

        // Spawn nodes based on grid size
        SpawnNodes();

        // Spawn arrows based on level data
        SpawnArrows();
    }

    // Load and parse level data from JSON
    private void LoadLevelData()
    {
        // Load level file from Resources
        string levelFileName = $"lv{testLevelNumber}";
        TextAsset levelFile = Resources.Load<TextAsset>($"JsonLevels/{levelFileName}");

        if (levelFile == null)
        {
            Debug.LogError($"Level file not found: JsonLevels/{levelFileName}.json");
            return;
        }

        try
        {
            levelData = JsonConvert.DeserializeObject<LevelData>(levelFile.text);
            Debug.Log($"Loaded level {testLevelNumber}: {levelData.name}, Grid size: {levelData.size.x}x{levelData.size.y}");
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
            }
        }

        Debug.Log($"Spawned {gridWidth * gridHeight} nodes");
    }

    // Spawn all arrows based on arrow data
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

        // Initialize arrow with data
        arrow.Init(arrowData, levelData.size, nodeSpacing, gridOffset);

        arrows.Add(arrow);
    }

    // Get node at specific grid position
    public GameObject GetNodeAt(int x, int y)
    {
        if (nodeGrid == null || levelData == null || levelData.size == null)
        {
            return null;
        }

        if (x < 0 || y < 0 || x >= levelData.size.x || y >= levelData.size.y)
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

    // Get all spawned arrows
    public List<ArrowComponent> GetArrows()
    {
        return arrows;
    }

    // Clear all nodes and arrows (useful for reloading level)
    public void ClearBoard()
    {
        // Clear arrows
        foreach (ArrowComponent arrow in arrows)
        {
            if (arrow != null)
            {
                Destroy(arrow.gameObject);
            }
        }
        arrows.Clear();

        // Clear arrow container
        if (arrowContainer != null)
        {
            Destroy(arrowContainer.gameObject);
            arrowContainer = null;
        }

        // Clear node container
        if (nodeContainer != null)
        {
            Destroy(nodeContainer.gameObject);
            nodeContainer = null;
        }

        nodeGrid = null;
        levelData = null;
    }

    // Reload level with new level number
    public void ReloadLevel(int newLevelNumber)
    {
        testLevelNumber = newLevelNumber;
        ClearBoard();
        Init();
    }

    // Handle tap input to activate arrow
    private void HandleTapInput()
    {
        // Only handle tap on mouse button UP (when user releases)
        if (Input.GetMouseButtonUp(0))
        {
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
                if (hitCollider.CompareTag("Arrow"))
                {
                    // Check if hit object has ArrowComponent (clicked on arrow's edge collider)
                    ArrowComponent arrow = hitCollider.GetComponent<ArrowComponent>();

                    if (arrow != null)
                    {
                        // Handle arrow click
                        OnArrowClicked(arrow);
                    }
                }
                else if (hitCollider.CompareTag("Head"))
                {
                    // Check if hit object has ArrowHead component
                    ArrrowHead arrowHead = hitCollider.GetComponent<ArrrowHead>();
                    if (arrowHead != null)
                    {
                        // Handle arrow head click
                        OnArrowClicked(arrowHead.arrow);
                    }
                }
            }
        }
    }
    // Handle arrow click event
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

        // Activate arrow run
        Debug.Log($"Arrow {arrow.gameObject.name} clicked! Starting movement...");
        arrow.Run();
    }
}

