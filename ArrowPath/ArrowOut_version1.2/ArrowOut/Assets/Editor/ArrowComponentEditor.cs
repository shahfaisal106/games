using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(ArrowComponent))]
public class ArrowComponentEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // Draw default inspector
        DrawDefaultInspector();
        
        ArrowComponent arrowComponent = (ArrowComponent)target;
        
        // Repaint continuously in play mode for real-time updates
        if (Application.isPlaying)
        {
            Repaint();
        }
        
        // Add space
        EditorGUILayout.Space(10);
        
        // Draw movement controls section
        EditorGUILayout.LabelField("Movement Controls", EditorStyles.boldLabel);
        
        // Create horizontal layout for Run, Return, and ShowTracer buttons
        EditorGUILayout.BeginHorizontal();
        
        // Run button
        GUI.enabled = Application.isPlaying && !arrowComponent.IsMoving();
        if (GUILayout.Button("Run", GUILayout.Height(30)))
        {
            arrowComponent.Run();
        }
        
        // Return button
        if (GUILayout.Button("Return", GUILayout.Height(30)))
        {
            arrowComponent.Return();
        }
        
        // ShowTracer button
        GUI.enabled = Application.isPlaying;
        if (GUILayout.Button("ShowTracer", GUILayout.Height(30)))
        {
            arrowComponent.ShowTracer();
        }
        GUI.enabled = true;
        
        EditorGUILayout.EndHorizontal();
        
        // Stop button (full width)
        GUI.enabled = Application.isPlaying && arrowComponent.IsMoving();
        if (GUILayout.Button("Stop", GUILayout.Height(30)))
        {
            arrowComponent.Stop();
        }
        GUI.enabled = true;
        
        // Show movement status
        if (Application.isPlaying)
        {
            EditorGUILayout.Space(5);
            string status = "Stopped";
            if (arrowComponent.IsMoving())
            {
                string direction = arrowComponent.IsMovingForward() ? "Forward" : "Backward";
                status = $"Moving {direction}";
            }
            MessageType messageType = arrowComponent.IsMoving() ? MessageType.Info : MessageType.None;
            EditorGUILayout.HelpBox($"Status: {status}", messageType);
        }
        else
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox("Enter Play Mode to use movement controls", MessageType.Warning);
        }
    }
}

