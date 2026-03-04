using UnityEngine;
using UnityEditor;
using System.IO;

public class SpriteAssetExporter : EditorWindow
{
    [MenuItem("Tools/Sprite Asset Exporter")]
    public static void ShowWindow()
    {
        GetWindow<SpriteAssetExporter>("Sprite Asset Exporter");
    }

    private Object[] selectedSprites;
    private string outputFolder = "Assets/ExportedSprites";

    private void OnGUI()
    {
        GUILayout.Label("Sprite Asset Exporter", EditorStyles.boldLabel);

        GUILayout.Label("Chọn các Sprite Assets trong Project trước khi mở Tool này.", EditorStyles.wordWrappedLabel);

        outputFolder = EditorGUILayout.TextField("Output Folder", outputFolder);

        if (GUILayout.Button("Export Selected Sprites"))
        {
            ExportSelectedSprites();
        }
    }

    private void ExportSelectedSprites()
    {
        selectedSprites = Selection.objects;

        if (selectedSprites == null || selectedSprites.Length == 0)
        {
            EditorUtility.DisplayDialog("Lỗi", "Bạn chưa chọn Sprite nào!", "OK");
            return;
        }

        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
        }

        int exportedCount = 0;

        foreach (Object obj in selectedSprites)
        {
            if (obj is Sprite sprite)
            {
                ExportSprite(sprite);
                exportedCount++;
            }
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Hoàn thành", $"Đã xuất {exportedCount} Sprite(s) vào thư mục:\n{outputFolder}", "OK");
    }

    private void ExportSprite(Sprite sprite)
    {
        Texture2D texture = sprite.texture;
        Rect rect = sprite.textureRect;

        int x = Mathf.RoundToInt(rect.x);
        int y = Mathf.RoundToInt(rect.y);
        int width = Mathf.RoundToInt(rect.width);
        int height = Mathf.RoundToInt(rect.height);

        Texture2D croppedTexture = new Texture2D(width, height);
        croppedTexture.SetPixels(texture.GetPixels(x, y, width, height));
        croppedTexture.Apply();

        byte[] pngData = croppedTexture.EncodeToPNG();
        File.WriteAllBytes(Path.Combine(outputFolder, $"{sprite.name}.png"), pngData);
    }
}