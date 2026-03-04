using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public enum ViewMode
{
    Grid,
    Tree
}

public enum EditorMode
{
    View,
    Edit
}

public enum PaintTool
{
    Arrow,
    WayBlocker,
    BlackHole,
    Portal,
    Eraser
}

public class LevelEditorWindow : EditorWindow
{
    private List<string> levelFiles = new List<string>();
    private int selectedLevelIndex = 0;
    private LevelData currentLevel;
    private string currentLevelFileName = "";
    private string rawJsonText = "";
    private JObject jsonObject;
    private Vector2 scrollPosition;
    private Vector2 treeScrollPosition;
    private Vector2 gridScrollPosition;
    private float cellSize = 40f;
    private float minCellSize = 10f;
    private float maxCellSize = 60f;
    private float zoomLevel = 1f;
    private float gridOffsetX = 20f;
    private float gridOffsetY = 180f;
    private ViewMode currentViewMode = ViewMode.Grid;
    private EditorMode currentEditorMode = EditorMode.View;
    
    // Store grid info for mouse event handling
    private Rect lastScrollViewRect;
    private Rect lastGridRect;
    private bool gridInfoValid = false;
    
    // Edit mode variables
    private bool isCreatingNew = false;
    private string newLevelName = "";
    private PaintTool selectedTool = PaintTool.Arrow;
    private bool isPainting = false;
    private int currentPaintingArrowIndex = -1;
    private GridPosition portalEntrance = null;
    
    // Grid cell data for visualization
    private Dictionary<string, CellData> gridCells = new Dictionary<string, CellData>();
    
    // Foldout states
    private Dictionary<string, bool> foldoutStates = new Dictionary<string, bool>();
    
    // Arrow Color Config
    private ArrowColorConfig arrowColorConfig;
    
    // Icon textures
    private Texture2D wayBlockerIcon;
    private Texture2D blackHoleIcon;
    private Texture2D portalIcon;
    
    [MenuItem("Tools/Level Editor")]
    public static void ShowWindow()
    {
        GetWindow<LevelEditorWindow>("Level Editor");
    }
    
    private void OnEnable()
    {
        LoadArrowColorConfig();
        LoadIcons();
        LoadLevelList();
        if (levelFiles.Count > 0)
        {
            LoadLevel(0);
        }
    }
    
    private void LoadIcons()
    {
        wayBlockerIcon = Resources.Load<Texture2D>("Icons/obj_wall");
        blackHoleIcon = Resources.Load<Texture2D>("Icons/obj_blackhole");
        portalIcon = Resources.Load<Texture2D>("Icons/obj_teleport_color1");
        
        if (wayBlockerIcon == null)
            Debug.LogWarning("Way blocker icon not found at Resources/Icons/obj_wall");
        if (blackHoleIcon == null)
            Debug.LogWarning("Black hole icon not found at Resources/Icons/obj_blackhole");
        if (portalIcon == null)
            Debug.LogWarning("Portal icon not found at Resources/Icons/obj_teleport_color1");
    }
    
    private void LoadArrowColorConfig()
    {
        // Load ArrowColorConfig from Resources
        arrowColorConfig = Resources.Load<ArrowColorConfig>("ArrowConfigs/ArrowColorConfig");
        
        if (arrowColorConfig == null)
        {
            Debug.LogError("ArrowColorConfig not found at Resources/ArrowConfigs/ArrowColorConfig!");
            return;
        }
        
        Debug.Log($"Loaded ArrowColorConfig with {arrowColorConfig.colors.Length} colors");
    }
    
    private void LoadLevelList()
    {
        levelFiles.Clear();
        string levelPath = Path.Combine(Application.dataPath, "Resources/JsonLevels");
        
        if (Directory.Exists(levelPath))
        {
            string[] files = Directory.GetFiles(levelPath, "*.json");
            foreach (string file in files)
            {
                string fileName = Path.GetFileNameWithoutExtension(file);
                levelFiles.Add(fileName);
            }
            
            // Sort levels numerically
            levelFiles.Sort((a, b) =>
            {
                string numA = a.Replace("lv", "");
                string numB = b.Replace("lv", "");
                if (int.TryParse(numA, out int intA) && int.TryParse(numB, out int intB))
                {
                    return intA.CompareTo(intB);
                }
                return a.CompareTo(b);
            });
        }
    }
    
    private void LoadLevel(int index)
    {
        if (index < 0 || index >= levelFiles.Count) return;
        
        selectedLevelIndex = index;
        currentLevelFileName = levelFiles[index];
        TextAsset jsonFile = Resources.Load<TextAsset>($"JsonLevels/{currentLevelFileName}");
        
        if (jsonFile != null)
        {
            rawJsonText = jsonFile.text;
            try
            {
                currentLevel = JsonConvert.DeserializeObject<LevelData>(rawJsonText);
                jsonObject = JObject.Parse(rawJsonText);
                currentEditorMode = EditorMode.View;
                isCreatingNew = false;
                RebuildGridCells();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to parse level {currentLevelFileName}: {e.Message}");
                currentLevel = null;
                jsonObject = null;
            }
        }
    }
    
    private void OnGUI()
    {
        EditorGUILayout.BeginVertical();
        
        // Top toolbar
        DrawTopToolbar();
        
        EditorGUILayout.Space(5);
        
        if (currentEditorMode == EditorMode.Edit)
        {
            // Edit mode
            DrawEditMode();
        }
        else
        {
            // View mode
            DrawViewMode();
        }
        
        // Handle mouse events at window level (after all GUI is drawn)
        if (currentEditorMode == EditorMode.Edit && gridInfoValid)
        {
            HandleEditModeMouseEvents();
        }
        
        EditorGUILayout.EndVertical();
    }
    
    private void HandleEditModeMouseEvents()
    {
        if (currentLevel == null || !gridInfoValid) return;
        
        Event e = Event.current;
        int controlID = GUIUtility.GetControlID(FocusType.Passive);
        
        // Always handle mouse up to stop painting
        if (e.type == EventType.MouseUp && e.button == 0)
        {
            if (isPainting)
            {
                GUIUtility.hotControl = 0;
                isPainting = false;
                currentPaintingArrowIndex = -1;
                portalEntrance = null;
                Repaint();
            }
            return;
        }
        
        // Check if mouse is within scroll view
        if (!lastScrollViewRect.Contains(e.mousePosition))
            return;
        
        // Convert mouse position to scroll view content coordinates
        Vector2 mouseInScrollView = e.mousePosition;
        mouseInScrollView.x -= lastScrollViewRect.x;
        mouseInScrollView.y -= lastScrollViewRect.y;
        
        // Add scroll offset
        Vector2 mouseInContent = mouseInScrollView + gridScrollPosition;
        
        // Check if within grid
        if (!lastGridRect.Contains(mouseInContent))
            return;
        
        // Set cursor to indicate paintable area
        EditorGUIUtility.AddCursorRect(lastScrollViewRect, MouseCursor.Link);
        
        // Handle events
        switch (e.type)
        {
            case EventType.MouseDown:
                if (e.button == 0)
                {
                    GUIUtility.hotControl = controlID;
                    isPainting = true;
                    PaintCell(mouseInContent);
                    e.Use();
                    Repaint();
                }
                break;
                
            case EventType.MouseDrag:
                if (e.button == 0 && isPainting && GUIUtility.hotControl == controlID)
                {
                    PaintCell(mouseInContent);
                    e.Use();
                    Repaint();
                }
                break;
                
            case EventType.ScrollWheel:
                zoomLevel += e.delta.y * 0.05f;
                zoomLevel = Mathf.Clamp(zoomLevel, 0.3f, 2f);
                e.Use();
                Repaint();
                break;
        }
    }
    
    private void DrawTopToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        
        if (currentEditorMode == EditorMode.View)
        {
            // Level selection dropdown
            EditorGUILayout.LabelField("Level:", GUILayout.Width(45));
            
            if (levelFiles.Count > 0)
            {
                int newIndex = EditorGUILayout.Popup(selectedLevelIndex, levelFiles.ToArray(), GUILayout.Width(100));
                if (newIndex != selectedLevelIndex)
                {
                    LoadLevel(newIndex);
                }
                
                // Navigation buttons
                if (GUILayout.Button("◄", EditorStyles.toolbarButton, GUILayout.Width(30)))
                {
                    if (selectedLevelIndex > 0)
                    {
                        LoadLevel(selectedLevelIndex - 1);
                    }
                }
                
                if (GUILayout.Button("►", EditorStyles.toolbarButton, GUILayout.Width(30)))
                {
                    if (selectedLevelIndex < levelFiles.Count - 1)
                    {
                        LoadLevel(selectedLevelIndex + 1);
                    }
                }
            }
            
            GUILayout.FlexibleSpace();
            
            // Create New button
            if (GUILayout.Button("Create New Level", EditorStyles.toolbarButton, GUILayout.Width(120)))
            {
                CreateNewLevel();
            }
            
            // Edit button
            if (currentLevel != null && GUILayout.Button("Edit Level", EditorStyles.toolbarButton, GUILayout.Width(80)))
            {
                currentEditorMode = EditorMode.Edit;
                isCreatingNew = false;
                RebuildGridCells();
            }
        }
        else
        {
            // Edit mode toolbar
            EditorGUILayout.LabelField($"Editing: {(isCreatingNew ? "New Level" : currentLevelFileName)}", EditorStyles.boldLabel);
            
            GUILayout.FlexibleSpace();
            
            // Save button
            if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(60)))
            {
                SaveLevel();
            }
            
            // Cancel button
            if (GUILayout.Button("Cancel", EditorStyles.toolbarButton, GUILayout.Width(60)))
            {
                if (EditorUtility.DisplayDialog("Cancel Edit", "Are you sure you want to cancel? All unsaved changes will be lost.", "Yes", "No"))
                {
                    if (isCreatingNew)
                    {
                        if (levelFiles.Count > 0)
                        {
                            LoadLevel(0);
                        }
                        else
                        {
                            currentLevel = null;
                            currentEditorMode = EditorMode.View;
                        }
                    }
                    else
                    {
                        LoadLevel(selectedLevelIndex);
                    }
                }
            }
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawViewMode()
    {
        // View mode selection
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("View Mode:", GUILayout.Width(100));
        
        bool gridMode = currentViewMode == ViewMode.Grid;
        bool treeMode = currentViewMode == ViewMode.Tree;
        
        bool newGridMode = GUILayout.Toggle(gridMode, "Grid View", "Button", GUILayout.Width(120));
        bool newTreeMode = GUILayout.Toggle(treeMode, "Tree View", "Button", GUILayout.Width(120));
        
        if (newGridMode && !gridMode)
        {
            currentViewMode = ViewMode.Grid;
        }
        else if (newTreeMode && !treeMode)
        {
            currentViewMode = ViewMode.Tree;
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        // Level info
        if (currentLevel != null)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Grid Size: {currentLevel.size.x} x {currentLevel.size.y}", GUILayout.Width(150));
            EditorGUILayout.LabelField($"Time Limit: {currentLevel.timeLimit}s", GUILayout.Width(150));
            EditorGUILayout.LabelField($"Arrows: {currentLevel.arrows.Count}", GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Way Blockers: {currentLevel.wayBlockers.Count}", GUILayout.Width(150));
            EditorGUILayout.LabelField($"Black Holes: {currentLevel.blackHoles.Count}", GUILayout.Width(150));
            EditorGUILayout.LabelField($"Portals: {currentLevel.portals.Count}", GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.Space(5);
            
            // Cell size slider (only show in Grid mode)
            if (currentViewMode == ViewMode.Grid)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Cell Size:", GUILayout.Width(70));
                cellSize = EditorGUILayout.Slider(cellSize, 15f, 60f);
                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.Space(10);
            }
            
            // Tree view controls (only show in Tree mode)
            if (currentViewMode == ViewMode.Tree)
            {
                EditorGUILayout.BeginHorizontal();
                
                if (GUILayout.Button("Expand All", GUILayout.Width(100)))
                {
                    SetAllFoldoutStates(true);
                }
                
                if (GUILayout.Button("Collapse All", GUILayout.Width(100)))
                {
                    SetAllFoldoutStates(false);
                }
                
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space(5);
            }
        }
        
        // Draw content based on view mode
        if (currentLevel != null)
        {
            if (currentViewMode == ViewMode.Grid)
            {
                DrawGridView();
            }
            else
            {
                DrawTreeView();
            }
        }
        else
        {
            EditorGUILayout.HelpBox("No level loaded or failed to parse level data.", MessageType.Warning);
        }
    }
    
    private void DrawEditMode()
    {
        if (currentLevel == null) return;
        
        // Left panel - Settings
        EditorGUILayout.BeginHorizontal();
        
        // Left sidebar
        EditorGUILayout.BeginVertical(GUILayout.Width(250));
        DrawEditSettings();
        EditorGUILayout.EndVertical();
        
        // Right panel - Grid board
        EditorGUILayout.BeginVertical();
        DrawEditGrid();
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawEditSettings()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        
        EditorGUILayout.BeginVertical("box");
        
        // Basic settings
        EditorGUILayout.LabelField("Basic Settings", EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        
        if (isCreatingNew)
        {
            newLevelName = EditorGUILayout.TextField("File Name", newLevelName);
        }
        
        currentLevel.name = EditorGUILayout.TextField("Level Name", currentLevel.name);
        currentLevel.timeLimit = EditorGUILayout.IntField("Time Limit (s)", currentLevel.timeLimit);
        
        EditorGUILayout.Space(5);
        
        int oldX = currentLevel.size.x;
        int oldY = currentLevel.size.y;
        
        // Use IntField instead of IntSlider to support larger sizes
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Width:", GUILayout.Width(60));
        int newWidth = EditorGUILayout.IntField(currentLevel.size.x, GUILayout.Width(80));
        if (newWidth < 3) newWidth = 3;
        if (newWidth > 100) newWidth = 100;
        currentLevel.size.x = newWidth;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Height:", GUILayout.Width(60));
        int newHeight = EditorGUILayout.IntField(currentLevel.size.y, GUILayout.Width(80));
        if (newHeight < 3) newHeight = 3;
        if (newHeight > 100) newHeight = 100;
        currentLevel.size.y = newHeight;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.HelpBox($"Grid Size: {currentLevel.size.x} x {currentLevel.size.y} (Max: 100x100)", MessageType.Info);
        
        if (oldX != currentLevel.size.x || oldY != currentLevel.size.y)
        {
            RebuildGridCells();
            // Auto-fit when grid size changes
            CalculateAutoFitCellSize();
        }
        
        EditorGUI.indentLevel--;
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.Space(10);
        
        // Paint tools
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("Paint Tools", EditorStyles.boldLabel);
        
        // Tool selection
        selectedTool = (PaintTool)GUILayout.SelectionGrid((int)selectedTool, new string[] { "Arrow", "Blocker", "Hole", "Portal", "Eraser" }, 2);
        
        EditorGUILayout.Space(5);
        
        // Show arrow color info (read-only, from ArrowColorConfig)
        if (selectedTool == PaintTool.Arrow)
        {
            EditorGUILayout.LabelField("Arrow Color Configuration:", EditorStyles.boldLabel);
            if (arrowColorConfig != null && arrowColorConfig.colors != null)
            {
                EditorGUILayout.LabelField($"Total colors available: {arrowColorConfig.colors.Length}", EditorStyles.helpBox);
            }
            else
            {
                EditorGUILayout.HelpBox("ArrowColorConfig not loaded! Colors will default to predefined palette.", MessageType.Warning);
            }
        }
        
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.Space(10);
        
        // Quick actions
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Clear All Arrows"))
        {
            if (EditorUtility.DisplayDialog("Clear All", "Remove all arrows?", "Yes", "No"))
            {
                currentLevel.arrows.Clear();
                RebuildGridCells();
            }
        }
        
        if (GUILayout.Button("Clear All Blockers"))
        {
            if (EditorUtility.DisplayDialog("Clear All", "Remove all way blockers?", "Yes", "No"))
            {
                currentLevel.wayBlockers.Clear();
                RebuildGridCells();
            }
        }
        
        if (GUILayout.Button("Clear All Holes"))
        {
            if (EditorUtility.DisplayDialog("Clear All", "Remove all black holes?", "Yes", "No"))
            {
                currentLevel.blackHoles.Clear();
                RebuildGridCells();
            }
        }
        
        if (GUILayout.Button("Clear All Portals"))
        {
            if (EditorUtility.DisplayDialog("Clear All", "Remove all portals?", "Yes", "No"))
            {
                currentLevel.portals.Clear();
                RebuildGridCells();
            }
        }
        
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.EndScrollView();
    }
    
    
    private void DrawEditGrid()
    {
        if (currentLevel == null) return;
        
        // Zoom controls
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Zoom:", GUILayout.Width(50));
        zoomLevel = EditorGUILayout.Slider(zoomLevel, 0.3f, 2f, GUILayout.Width(150));
        
        if (GUILayout.Button("Fit", GUILayout.Width(50)))
        {
            CalculateAutoFitCellSize();
        }
        
        if (GUILayout.Button("Reset", GUILayout.Width(50)))
        {
            zoomLevel = 1f;
            CalculateAutoFitCellSize();
        }
        
        EditorGUILayout.LabelField($"Cell Size: {cellSize:F1}px", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Paint on Grid (Click to paint, Drag to draw arrow)", EditorStyles.helpBox);
        EditorGUILayout.Space(5);
        
        // Calculate available space for grid
        Rect windowRect = position;
        float availableWidth = windowRect.width - 280f - 20f; // Left panel + margins
        float availableHeight = windowRect.height - 250f; // Top controls + margins
        
        // Calculate cell size with zoom
        float baseCellSize = Mathf.Min(availableWidth / currentLevel.size.x, availableHeight / currentLevel.size.y);
        baseCellSize = Mathf.Clamp(baseCellSize, minCellSize, maxCellSize);
        cellSize = baseCellSize * zoomLevel;
        cellSize = Mathf.Clamp(cellSize, minCellSize, maxCellSize);
        
        // Calculate grid dimensions
        float gridWidth = currentLevel.size.x * cellSize;
        float gridHeight = currentLevel.size.y * cellSize;
        
        // Scroll view for grid
        Rect scrollViewRect = GUILayoutUtility.GetRect(availableWidth, availableHeight);
        
        // Store rects for mouse event handling
        lastScrollViewRect = scrollViewRect;
        gridOffsetX = 10f;
        gridOffsetY = 10f;
        lastGridRect = new Rect(gridOffsetX, gridOffsetY, gridWidth, gridHeight);
        gridInfoValid = true;
        
        gridScrollPosition = GUI.BeginScrollView(scrollViewRect, gridScrollPosition, new Rect(0, 0, gridWidth + 20, gridHeight + 20));
        
        // Draw background for grid
        EditorGUI.DrawRect(lastGridRect, new Color(0.15f, 0.15f, 0.15f));
        
        // Draw grid
        Handles.BeginGUI();
        
        // Draw cells
        for (int y = 0; y < currentLevel.size.y; y++)
        {
            for (int x = 0; x < currentLevel.size.x; x++)
            {
                string key = $"{x},{y}";
                if (gridCells.ContainsKey(key))
                {
                    CellData cell = gridCells[key];
                    DrawGridCell(x, y, cell);
                }
                else
                {
                    // Draw empty cell
                    DrawEmptyGridCell(x, y);
                }
            }
        }
        
        // Draw grid lines
        Handles.color = new Color(0.5f, 0.5f, 0.5f);
        
        // Vertical lines
        for (int x = 0; x <= currentLevel.size.x; x++)
        {
            float xPos = gridOffsetX + x * cellSize;
            Handles.DrawLine(
                new Vector3(xPos, gridOffsetY),
                new Vector3(xPos, gridOffsetY + gridHeight)
            );
        }
        
        // Horizontal lines (inverted Y to match cell coordinates)
        for (int y = 0; y <= currentLevel.size.y; y++)
        {
            float yPos = gridOffsetY + (currentLevel.size.y - y) * cellSize;
            Handles.DrawLine(
                new Vector3(gridOffsetX, yPos),
                new Vector3(gridOffsetX + gridWidth, yPos)
            );
        }
        
        // Draw arrow connections
        foreach (var arrow in currentLevel.arrows)
        {
            if (arrow.nodes.Count > 1)
            {
                Handles.color = GetArrowColor(arrow.color);
                for (int i = 0; i < arrow.nodes.Count - 1; i++)
                {
                    Vector3 start = GetGridCellCenter(arrow.nodes[i].x, arrow.nodes[i].y);
                    Vector3 end = GetGridCellCenter(arrow.nodes[i + 1].x, arrow.nodes[i + 1].y);
                    Handles.DrawBezier(start, end, start, end, GetArrowColor(arrow.color), null, 3f);
                }
            }
        }
        
        Handles.EndGUI();
        
        GUI.EndScrollView();
    }
    
    private void CalculateAutoFitCellSize()
    {
        if (currentLevel == null) return;
        
        Rect windowRect = position;
        float availableWidth = windowRect.width - 280f - 20f;
        float availableHeight = windowRect.height - 250f;
        
        float fitWidth = availableWidth / currentLevel.size.x;
        float fitHeight = availableHeight / currentLevel.size.y;
        
        float fitSize = Mathf.Min(fitWidth, fitHeight);
        fitSize = Mathf.Clamp(fitSize, minCellSize, maxCellSize);
        
        // Calculate zoom level to achieve this cell size
        float baseCellSize = Mathf.Min(availableWidth / currentLevel.size.x, availableHeight / currentLevel.size.y);
        baseCellSize = Mathf.Clamp(baseCellSize, minCellSize, maxCellSize);
        
        if (baseCellSize > 0)
        {
            zoomLevel = fitSize / baseCellSize;
            zoomLevel = Mathf.Clamp(zoomLevel, 0.3f, 2f);
        }
    }
    
    
    private void PaintCell(Vector2 mousePosInScrollView)
    {
        // Convert mouse position to grid coordinates
        int gridX = Mathf.FloorToInt((mousePosInScrollView.x - gridOffsetX) / cellSize);
        int gridY = currentLevel.size.y - 1 - Mathf.FloorToInt((mousePosInScrollView.y - gridOffsetY) / cellSize);
        
        if (gridX < 0 || gridX >= currentLevel.size.x || gridY < 0 || gridY >= currentLevel.size.y)
            return;
        
        switch (selectedTool)
        {
            case PaintTool.Arrow:
                PaintArrow(gridX, gridY);
                break;
            case PaintTool.WayBlocker:
                PaintWayBlocker(gridX, gridY);
                break;
            case PaintTool.BlackHole:
                PaintBlackHole(gridX, gridY);
                break;
            case PaintTool.Portal:
                PaintPortal(gridX, gridY);
                break;
            case PaintTool.Eraser:
                EraseCell(gridX, gridY);
                break;
        }
        
        RebuildGridCells();
    }
    
    private void PaintArrow(int x, int y)
    {
        GridPosition newPos = new GridPosition(x, y);
        
        if (currentPaintingArrowIndex == -1)
        {
            // Start new arrow
            Arrow newArrow = new Arrow();
            newArrow.color = 0; // Default color (all arrows use same color from ArrowColorConfig)
            newArrow.nodes.Add(newPos);
            currentLevel.arrows.Add(newArrow);
            currentPaintingArrowIndex = currentLevel.arrows.Count - 1;
        }
        else
        {
            // Continue current arrow
            Arrow arrow = currentLevel.arrows[currentPaintingArrowIndex];
            
            // Check if not already in nodes
            bool exists = arrow.nodes.Any(n => n.x == x && n.y == y);
            if (!exists)
            {
                // Check if adjacent to last node
                var lastNode = arrow.nodes[arrow.nodes.Count - 1];
                int dx = Mathf.Abs(lastNode.x - x);
                int dy = Mathf.Abs(lastNode.y - y);
                
                // Only add if adjacent (horizontal or vertical)
                if ((dx == 1 && dy == 0) || (dx == 0 && dy == 1))
                {
                    arrow.nodes.Add(newPos);
                }
            }
        }
    }
    
    private void PaintWayBlocker(int x, int y)
    {
        bool exists = currentLevel.wayBlockers.Any(b => b.position.x == x && b.position.y == y);
        if (!exists)
        {
            WayBlockerData wayBlockerData = new WayBlockerData();
            wayBlockerData.position = new GridPosition { x = x, y = y };
            wayBlockerData.lockTime = 3; // Default lockTime = 3
            currentLevel.wayBlockers.Add(wayBlockerData);
        }
    }
    
    private void PaintBlackHole(int x, int y)
    {
        bool exists = currentLevel.blackHoles.Any(h => h.x == x && h.y == y);
        if (!exists)
        {
            currentLevel.blackHoles.Add(new GridPosition(x, y));
        }
    }
    
    private void PaintPortal(int x, int y)
    {
        if (portalEntrance == null)
        {
            portalEntrance = new GridPosition(x, y);
        }
        else
        {
            Portal portal = new Portal();
            portal.entrance = portalEntrance;
            portal.exit = new GridPosition(x, y);
            currentLevel.portals.Add(portal);
            portalEntrance = null;
        }
    }
    
    private void EraseCell(int x, int y)
    {
        // Remove from arrows
        for (int i = currentLevel.arrows.Count - 1; i >= 0; i--)
        {
            var arrow = currentLevel.arrows[i];
            arrow.nodes.RemoveAll(n => n.x == x && n.y == y);
            if (arrow.nodes.Count == 0)
            {
                currentLevel.arrows.RemoveAt(i);
            }
        }
        
        // Remove from way blockers
        currentLevel.wayBlockers.RemoveAll(b => b.position.x == x && b.position.y == y);
        
        // Remove from black holes
        currentLevel.blackHoles.RemoveAll(h => h.x == x && h.y == y);
        
        // Remove from portals
        currentLevel.portals.RemoveAll(p => 
            (p.entrance.x == x && p.entrance.y == y) || 
            (p.exit.x == x && p.exit.y == y));
    }
    
    private void RebuildGridCells()
    {
        gridCells.Clear();
        
        if (currentLevel == null) return;
        
        // Add arrows
        for (int i = 0; i < currentLevel.arrows.Count; i++)
        {
            var arrow = currentLevel.arrows[i];
            foreach (var node in arrow.nodes)
            {
                string key = $"{node.x},{node.y}";
                gridCells[key] = new CellData
                {
                    type = CellType.Arrow,
                    colorId = arrow.color,
                    arrowIndex = i,
                    isHead = node == arrow.nodes[arrow.nodes.Count - 1],
                    isTail = node == arrow.nodes[0]
                };
            }
        }
        
        // Add way blockers (read from JSON as objects with position field)
        if (jsonObject != null && jsonObject["wayBlockers"] != null)
        {
            var wayBlockersArray = jsonObject["wayBlockers"] as JArray;
            if (wayBlockersArray != null)
            {
                foreach (var blockerObj in wayBlockersArray)
                {
                    var position = blockerObj["position"];
                    if (position != null)
                    {
                        int x = position["x"]?.Value<int>() ?? 0;
                        int y = position["y"]?.Value<int>() ?? 0;
                        string key = $"{x},{y}";
                        gridCells[key] = new CellData { type = CellType.WayBlocker };
                    }
                }
            }
        }
        else
        {
            // Fallback to currentLevel if jsonObject is not available
        foreach (var blocker in currentLevel.wayBlockers)
        {
                string key = $"{blocker.position.x},{blocker.position.y}";
            gridCells[key] = new CellData { type = CellType.WayBlocker };
        }
        }
        
        // Add black holes (read from JSON as objects with position field)
        if (jsonObject != null && jsonObject["blackHoles"] != null)
        {
            var blackHolesArray = jsonObject["blackHoles"] as JArray;
            if (blackHolesArray != null)
            {
                foreach (var holeObj in blackHolesArray)
                {
                    var position = holeObj["position"];
                    if (position != null)
                    {
                        int x = position["x"]?.Value<int>() ?? 0;
                        int y = position["y"]?.Value<int>() ?? 0;
                        string key = $"{x},{y}";
                        gridCells[key] = new CellData { type = CellType.BlackHole };
                    }
                }
            }
        }
        else
        {
            // Fallback to currentLevel if jsonObject is not available
        foreach (var hole in currentLevel.blackHoles)
        {
            string key = $"{hole.x},{hole.y}";
            gridCells[key] = new CellData { type = CellType.BlackHole };
            }
        }
        
        // Add portals
        for (int i = 0; i < currentLevel.portals.Count; i++)
        {
            var portal = currentLevel.portals[i];
            string key1 = $"{portal.entrance.x},{portal.entrance.y}";
            string key2 = $"{portal.exit.x},{portal.exit.y}";
            
            gridCells[key1] = new CellData { type = CellType.Portal, portalIndex = i };
            gridCells[key2] = new CellData { type = CellType.Portal, portalIndex = i };
        }
    }
    
    private void DrawGridCell(int x, int y, CellData cell)
    {
        float xPos = gridOffsetX + x * cellSize;
        float yPos = gridOffsetY + (currentLevel.size.y - 1 - y) * cellSize;
        
        Rect cellRect = new Rect(xPos + 2, yPos + 2, cellSize - 4, cellSize - 4);
        
        Color color = Color.white;
        string label = "";
        Texture2D icon = null;
        
        switch (cell.type)
        {
            case CellType.Arrow:
                color = GetArrowColor(cell.colorId);
                if (cell.isHead) label = "H";
                else if (cell.isTail) label = "T";
                break;
            case CellType.WayBlocker:
                color = Color.black;
                icon = wayBlockerIcon;
                break;
            case CellType.BlackHole:
                color = new Color(0.1f, 0.1f, 0.1f);
                icon = blackHoleIcon;
                break;
            case CellType.Portal:
                color = new Color(0.5f, 0f, 1f);
                icon = portalIcon;
                break;
        }
        
        EditorGUI.DrawRect(cellRect, color);
        
        // Draw icon if available
        if (icon != null)
        {
            GUI.DrawTexture(cellRect, icon, ScaleMode.ScaleToFit);
        }
        
        // Draw label for arrow cells
        if (!string.IsNullOrEmpty(label))
        {
            GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.normal.textColor = Color.white;
            labelStyle.fontSize = Mathf.Max(10, (int)(cellSize / 3));
            
            GUI.Label(cellRect, label, labelStyle);
        }
    }
    
    private void DrawEmptyGridCell(int x, int y)
    {
        float xPos = gridOffsetX + x * cellSize;
        float yPos = gridOffsetY + (currentLevel.size.y - 1 - y) * cellSize;
        
        Rect cellRect = new Rect(xPos + 2, yPos + 2, cellSize - 4, cellSize - 4);
        EditorGUI.DrawRect(cellRect, new Color(0.2f, 0.2f, 0.2f));
    }
    
    private Vector3 GetGridCellCenter(int gridX, int gridY)
    {
        float xPos = gridOffsetX + gridX * cellSize + cellSize / 2f;
        float yPos = gridOffsetY + (currentLevel.size.y - 1 - gridY) * cellSize + cellSize / 2f;
        return new Vector3(xPos, yPos, 0);
    }
    
    private void CreateNewLevel()
    {
        currentLevel = new LevelData();
        currentEditorMode = EditorMode.Edit;
        isCreatingNew = true;
        
        // Find next available level number
        int nextNum = 1;
        while (levelFiles.Contains($"lv{nextNum}"))
        {
            nextNum++;
        }
        newLevelName = $"lv{nextNum}";
        
        RebuildGridCells();
    }
    
    private void SaveLevel()
    {
        // Validation
        if (isCreatingNew)
        {
            if (string.IsNullOrEmpty(newLevelName))
            {
                EditorUtility.DisplayDialog("Error", "Please enter a file name!", "OK");
                return;
            }
            
            if (levelFiles.Contains(newLevelName))
            {
                if (!EditorUtility.DisplayDialog("Overwrite?", $"Level {newLevelName} already exists. Overwrite?", "Yes", "No"))
                {
                    return;
                }
            }
            
            currentLevelFileName = newLevelName;
        }
        
        // Create JObject from currentLevel and fix structure for wayBlockers and blackHoles
        JObject levelJson = JObject.FromObject(currentLevel);
        
        // Convert wayBlockers to objects with position and lockTime fields
        if (currentLevel.wayBlockers != null && currentLevel.wayBlockers.Count > 0)
        {
            JArray wayBlockersArray = new JArray();
            foreach (var blocker in currentLevel.wayBlockers)
            {
                JObject blockerObj = new JObject();
                JObject positionObj = new JObject();
                positionObj["x"] = blocker.position.x;
                positionObj["y"] = blocker.position.y;
                blockerObj["position"] = positionObj;
                blockerObj["lockTime"] = blocker.lockTime;
                wayBlockersArray.Add(blockerObj);
            }
            levelJson["wayBlockers"] = wayBlockersArray;
        }
        
        // Convert blackHoles to objects with position field
        if (currentLevel.blackHoles != null && currentLevel.blackHoles.Count > 0)
        {
            JArray blackHolesArray = new JArray();
            foreach (var hole in currentLevel.blackHoles)
            {
                JObject holeObj = new JObject();
                JObject positionObj = new JObject();
                positionObj["x"] = hole.x;
                positionObj["y"] = hole.y;
                holeObj["position"] = positionObj;
                blackHolesArray.Add(holeObj);
            }
            levelJson["blackHoles"] = blackHolesArray;
        }
        
        // Serialize to JSON
        string json = levelJson.ToString(Formatting.None);
        
        // Save to file
        string filePath = Path.Combine(Application.dataPath, "Resources/JsonLevels", $"{currentLevelFileName}.json");
        
        try
        {
            File.WriteAllText(filePath, json);
            AssetDatabase.Refresh();
            
            EditorUtility.DisplayDialog("Success", $"Level saved successfully to {currentLevelFileName}.json", "OK");
            
            // Reload level list and switch to view mode
            LoadLevelList();
            int index = levelFiles.IndexOf(currentLevelFileName);
            if (index >= 0)
            {
                LoadLevel(index);
            }
            
            currentEditorMode = EditorMode.View;
            isCreatingNew = false;
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog("Error", $"Failed to save level: {e.Message}", "OK");
        }
    }
    
    private void DrawGridView()
    {
        Rect windowRect = position;
        
        // Calculate grid dimensions
        float gridWidth = currentLevel.size.x * cellSize;
        float gridHeight = currentLevel.size.y * cellSize;
        
        // Center the grid
        gridOffsetX = (windowRect.width - gridWidth) / 2f;
        gridOffsetY = 200f;
        
        // Draw background for grid
        Rect gridRect = new Rect(gridOffsetX, gridOffsetY, gridWidth, gridHeight);
        EditorGUI.DrawRect(gridRect, new Color(0.15f, 0.15f, 0.15f));
        
        // Draw grid lines
        Handles.BeginGUI();
        Handles.color = new Color(0.3f, 0.3f, 0.3f);
        
        // Vertical lines
        for (int x = 0; x <= currentLevel.size.x; x++)
        {
            float xPos = gridOffsetX + x * cellSize;
            Handles.DrawLine(
                new Vector3(xPos, gridOffsetY),
                new Vector3(xPos, gridOffsetY + gridHeight)
            );
        }
        
        // Horizontal lines (inverted Y to match cell coordinates)
        for (int y = 0; y <= currentLevel.size.y; y++)
        {
            float yPos = gridOffsetY + (currentLevel.size.y - y) * cellSize;
            Handles.DrawLine(
                new Vector3(gridOffsetX, yPos),
                new Vector3(gridOffsetX + gridWidth, yPos)
            );
        }
        Handles.EndGUI();
        
        // Draw way blockers (read from JSON as objects with position field)
        if (jsonObject != null && jsonObject["wayBlockers"] != null)
        {
            var wayBlockersArray = jsonObject["wayBlockers"] as JArray;
            if (wayBlockersArray != null)
            {
                foreach (var blockerObj in wayBlockersArray)
                {
                    var position = blockerObj["position"];
                    if (position != null)
                    {
                        int x = position["x"]?.Value<int>() ?? 0;
                        int y = position["y"]?.Value<int>() ?? 0;
                        DrawViewCell(x, y, Color.black, null, wayBlockerIcon);
                    }
                }
            }
        }
        else
        {
            // Fallback to currentLevel if jsonObject is not available
        foreach (var blocker in currentLevel.wayBlockers)
        {
                DrawViewCell(blocker.position.x, blocker.position.y, Color.black, null, wayBlockerIcon);
            }
        }
        
        // Draw black holes (read from JSON as objects with position field)
        if (jsonObject != null && jsonObject["blackHoles"] != null)
        {
            var blackHolesArray = jsonObject["blackHoles"] as JArray;
            if (blackHolesArray != null)
            {
                foreach (var holeObj in blackHolesArray)
                {
                    var position = holeObj["position"];
                    if (position != null)
                    {
                        int x = position["x"]?.Value<int>() ?? 0;
                        int y = position["y"]?.Value<int>() ?? 0;
                        DrawViewCell(x, y, new Color(0.1f, 0.1f, 0.1f), null, blackHoleIcon);
                    }
                }
            }
        }
        else
        {
            // Fallback to currentLevel if jsonObject is not available
        foreach (var hole in currentLevel.blackHoles)
        {
                DrawViewCell(hole.x, hole.y, new Color(0.1f, 0.1f, 0.1f), null, blackHoleIcon);
            }
        }
        
        // Draw portals
        for (int i = 0; i < currentLevel.portals.Count; i++)
        {
            var portal = currentLevel.portals[i];
            Color portalColor = new Color(0.5f, 0f, 1f);
            DrawViewCell(portal.entrance.x, portal.entrance.y, portalColor, "P" + (i + 1), portalIcon);
            DrawViewCell(portal.exit.x, portal.exit.y, portalColor, "P" + (i + 1), portalIcon);
        }
        
        // Draw arrows - first draw nodes, then draw connections
        for (int i = 0; i < currentLevel.arrows.Count; i++)
        {
            var arrow = currentLevel.arrows[i];
            Color arrowColor = GetArrowColor(arrow.color);
            
            // Draw nodes first
            foreach (var node in arrow.nodes)
            {
                bool isHead = node == arrow.nodes[arrow.nodes.Count - 1];
                bool isTail = node == arrow.nodes[0];
                
                string label = "";
                if (isHead) label = "H";
                else if (isTail) label = "T";
                
                DrawViewCell(node.x, node.y, arrowColor, label);
            }
        }
        
        // Draw arrow connections after nodes (so lines appear on top)
        // Use Handles to draw lines that will appear above cells
        Handles.BeginGUI();
        for (int i = 0; i < currentLevel.arrows.Count; i++)
        {
            var arrow = currentLevel.arrows[i];
            Color arrowColor = GetArrowColor(arrow.color);
            
            // Draw arrow path
            if (arrow.nodes.Count > 1)
            {
                Handles.color = arrowColor;
                for (int j = 0; j < arrow.nodes.Count - 1; j++)
                {
                    Vector3 start = GetViewCellCenter(arrow.nodes[j].x, arrow.nodes[j].y);
                    Vector3 end = GetViewCellCenter(arrow.nodes[j + 1].x, arrow.nodes[j + 1].y);
                    
                    // Draw thick line using DrawBezier
                    Handles.DrawBezier(start, end, start, end, arrowColor, null, 4f);
                }
            }
        }
        Handles.EndGUI();
        
        // Repaint to ensure lines are visible
        Repaint();
    }
    
    private void DrawViewCell(int gridX, int gridY, Color color, string label = "", Texture2D icon = null)
    {
        // Convert grid coordinates to screen coordinates
        float xPos = gridOffsetX + gridX * cellSize;
        float yPos = gridOffsetY + (currentLevel.size.y - 1 - gridY) * cellSize;
        
        Rect cellRect = new Rect(xPos + 2, yPos + 2, cellSize - 4, cellSize - 4);
        EditorGUI.DrawRect(cellRect, color);
        
        // Draw icon if available
        if (icon != null)
        {
            GUI.DrawTexture(cellRect, icon, ScaleMode.ScaleToFit);
        }
        
        // Draw label if provided
        if (!string.IsNullOrEmpty(label))
        {
            GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.normal.textColor = Color.white;
            labelStyle.fontSize = Mathf.Max(10, (int)(cellSize / 3));
            
            GUI.Label(cellRect, label, labelStyle);
        }
    }
    
    private Vector3 GetViewCellCenter(int gridX, int gridY)
    {
        float xPos = gridOffsetX + gridX * cellSize + cellSize / 2f;
        float yPos = gridOffsetY + (currentLevel.size.y - 1 - gridY) * cellSize + cellSize / 2f;
        return new Vector3(xPos, yPos, 0);
    }
    
    private Color GetArrowColor(int colorId)
    {
        // Get color from ArrowColorConfig using the colorId index
        if (arrowColorConfig != null && arrowColorConfig.colors != null)
        {
            if (colorId >= 0 && colorId < arrowColorConfig.colors.Length)
            {
                return arrowColorConfig.colors[colorId];
            }
            else
            {
                Debug.LogWarning($"Color index {colorId} out of range! Available colors: {arrowColorConfig.colors.Length}");
                return Color.white;
            }
        }
        
        // Fallback color if ArrowColorConfig not loaded
        Debug.LogWarning("ArrowColorConfig not loaded! Using default white color.");
        return Color.white;
    }
    
    private void DrawTreeView()
    {
        if (jsonObject == null)
        {
            EditorGUILayout.HelpBox("No JSON data available.", MessageType.Warning);
            return;
        }
        
        treeScrollPosition = EditorGUILayout.BeginScrollView(treeScrollPosition);
        
        EditorGUILayout.BeginVertical();
        
        // Draw formatted JSON tree
        DrawJsonNode(jsonObject, "", 0, "root");
        
        EditorGUILayout.EndVertical();
        EditorGUILayout.EndScrollView();
    }
    
    private void SetAllFoldoutStates(bool state)
    {
        List<string> keys = new List<string>(foldoutStates.Keys);
        foreach (string key in keys)
        {
            foldoutStates[key] = state;
        }
        Repaint();
    }
    
    private void DrawJsonNode(JToken token, string key, int depth, string path)
    {
        string displayKey = string.IsNullOrEmpty(key) ? "root" : key;
        
        GUIStyle keyStyle = new GUIStyle(EditorStyles.label);
        keyStyle.normal.textColor = new Color(0.8f, 0.4f, 0.4f);
        keyStyle.fontStyle = FontStyle.Bold;
        
        GUIStyle valueStyle = new GUIStyle(EditorStyles.label);
        valueStyle.normal.textColor = new Color(0.4f, 0.8f, 0.4f);
        
        GUIStyle stringStyle = new GUIStyle(EditorStyles.label);
        stringStyle.normal.textColor = new Color(0.6f, 0.8f, 1f);
        
        GUIStyle numberStyle = new GUIStyle(EditorStyles.label);
        numberStyle.normal.textColor = new Color(1f, 0.8f, 0.4f);
        
        switch (token.Type)
        {
            case JTokenType.Object:
                var jObject = (JObject)token;
                int objPropertyCount = jObject.Properties().Count();
                
                if (!foldoutStates.ContainsKey(path))
                {
                    foldoutStates[path] = depth < 2;
                }
                
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(depth * 15);
                
                string foldoutLabel = string.IsNullOrEmpty(key) 
                    ? $"{{ }} ({objPropertyCount} properties)" 
                    : $"{displayKey} {{ }} ({objPropertyCount} properties)";
                
                foldoutStates[path] = EditorGUILayout.Foldout(foldoutStates[path], foldoutLabel, true);
                EditorGUILayout.EndHorizontal();
                
                if (foldoutStates[path])
                {
                    foreach (var prop in jObject.Properties())
                    {
                        DrawJsonNode(prop.Value, prop.Name, depth + 1, $"{path}.{prop.Name}");
                    }
                }
                break;
                
            case JTokenType.Array:
                var jArray = (JArray)token;
                int arrayCount = jArray.Count;
                
                if (!foldoutStates.ContainsKey(path))
                {
                    foldoutStates[path] = depth < 2;
                }
                
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(depth * 15);
                
                string arrayLabel = string.IsNullOrEmpty(key) 
                    ? $"[ ] ({arrayCount} items)" 
                    : $"{displayKey} [ ] ({arrayCount} items)";
                
                foldoutStates[path] = EditorGUILayout.Foldout(foldoutStates[path], arrayLabel, true);
                EditorGUILayout.EndHorizontal();
                
                if (foldoutStates[path])
                {
                    for (int i = 0; i < arrayCount; i++)
                    {
                        DrawJsonNode(jArray[i], $"[{i}]", depth + 1, $"{path}[{i}]");
                    }
                }
                break;
                
            case JTokenType.String:
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(depth * 15);
                EditorGUILayout.LabelField($"{displayKey}:", keyStyle, GUILayout.Width(150));
                EditorGUILayout.LabelField($"\"{token.ToString()}\"", stringStyle);
                EditorGUILayout.EndHorizontal();
                break;
                
            case JTokenType.Integer:
            case JTokenType.Float:
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(depth * 15);
                EditorGUILayout.LabelField($"{displayKey}:", keyStyle, GUILayout.Width(150));
                EditorGUILayout.LabelField(token.ToString(), numberStyle);
                EditorGUILayout.EndHorizontal();
                break;
                
            case JTokenType.Boolean:
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(depth * 15);
                EditorGUILayout.LabelField($"{displayKey}:", keyStyle, GUILayout.Width(150));
                EditorGUILayout.LabelField(token.ToString().ToLower(), valueStyle);
                EditorGUILayout.EndHorizontal();
                break;
                
            case JTokenType.Null:
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(depth * 15);
                EditorGUILayout.LabelField($"{displayKey}:", keyStyle, GUILayout.Width(150));
                EditorGUILayout.LabelField("null", valueStyle);
                EditorGUILayout.EndHorizontal();
                break;
                
            default:
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(depth * 15);
                EditorGUILayout.LabelField($"{displayKey}:", keyStyle, GUILayout.Width(150));
                EditorGUILayout.LabelField(token.ToString(), valueStyle);
                EditorGUILayout.EndHorizontal();
                break;
        }
    }
}

// Helper classes
public enum CellType
{
    Empty,
    Arrow,
    WayBlocker,
    BlackHole,
    Portal
}

public class CellData
{
    public CellType type;
    public int colorId;
    public int arrowIndex;
    public bool isHead;
    public bool isTail;
    public int portalIndex;
}
