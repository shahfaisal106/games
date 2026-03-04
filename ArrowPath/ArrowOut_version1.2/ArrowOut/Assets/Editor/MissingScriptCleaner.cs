using UnityEngine;
using UnityEditor;

public class MissingScriptCleaner : EditorWindow
{
    [MenuItem("Tools/Missing Script Cleaner")]
    public static void ShowWindow()
    {
        GetWindow(typeof(MissingScriptCleaner));
    }

    private void OnGUI()
    {
        GUILayout.Label("Missing Script Cleaner", EditorStyles.boldLabel);
        GUILayout.Label("Chọn Prefab hoặc GameObject trong Scene để xóa Missing Scripts", EditorStyles.wordWrappedLabel);

        if (GUILayout.Button("Xóa Missing Scripts"))
        {
            CleanMissingScriptsInSelection();
        }
    }

    private void CleanMissingScriptsInSelection()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("Thông báo", "Bạn chưa chọn bất kỳ Prefab hoặc GameObject nào!", "OK");
            return;
        }

        int totalRemoved = 0;

        foreach (GameObject obj in selectedObjects)
        {
            int removedFromObject = CleanMissingScripts(obj);
            totalRemoved += removedFromObject;
        }

        if (totalRemoved > 0)
        {
            EditorUtility.DisplayDialog("Hoàn thành", $"Đã xóa {totalRemoved} Missing Script(s) khỏi các đối tượng đã chọn.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Hoàn thành", "Không tìm thấy Missing Script nào để xóa.", "OK");
        }
    }

    private int CleanMissingScripts(GameObject obj)
    {
        int removedCount = 0;

        // Lấy toàn bộ các Component, kể cả từ đối tượng con
        Transform[] allTransforms = obj.GetComponentsInChildren<Transform>(true);

        foreach (Transform t in allTransforms)
        {
            int result = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (result > 0)
            {
                removedCount += result;
                EditorUtility.SetDirty(t.gameObject);
            }
        }

        return removedCount;
    }
}
