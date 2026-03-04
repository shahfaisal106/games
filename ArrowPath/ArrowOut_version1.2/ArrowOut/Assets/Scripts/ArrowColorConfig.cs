using UnityEngine;

[CreateAssetMenu(fileName = "ArrowColorConfig", menuName = "ArrowEscape/Arrow Color Config", order = 1)]
public class ArrowColorConfig : ScriptableObject
{
    [Header("Arrow Color Configuration")]
    [Tooltip("Array of colors indexed by arrow color ID from JSON")]
    public Color[] colors = new Color[]
    {
        Color.white,    // 0
        Color.red,      // 1
        Color.green,    // 2
        Color.blue,     // 3
        Color.yellow,   // 4
        Color.cyan,     // 5
        Color.magenta,  // 6
        new Color(1f, 0.5f, 0f),  // 7 - Orange
        new Color(0.5f, 0.5f, 0.5f)  // 8 - Gray
    };
}

