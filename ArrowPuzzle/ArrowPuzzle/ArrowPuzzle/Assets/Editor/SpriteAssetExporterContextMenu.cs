using UnityEngine;
using UnityEditor;
using System.IO;

public class SpriteAssetExporterContextMenu
{
    [MenuItem("Assets/Create/Export Sprites as PNG", true)]
    public static bool ValidateExportSprites()
    {
        // Kiểm tra xem tất cả object đã chọn có phải Sprite không
        foreach (var obj in Selection.objects)
        {
            if (!(obj is Sprite))
            {
                return false;
            }
        }
        return Selection.objects.Length > 0;
    }

    [MenuItem("Assets/Create/Export Sprites as PNG")]
    public static void ExportSpritesAsPng()
    {
        string path = EditorUtility.SaveFolderPanel("Chọn thư mục lưu PNG", "Assets", "");
        if (string.IsNullOrEmpty(path))
        {
            Debug.Log("Huỷ xuất PNG.");
            return;
        }

        int exportedCount = 0;

        foreach (Object obj in Selection.objects)
        {
            if (obj is Sprite sprite)
            {
                ExportSprite(sprite, path);
                exportedCount++;
            }
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Hoàn thành", $"Đã xuất {exportedCount} Sprite(s) thành PNG vào thư mục:\n{path}", "OK");
    }

    private static void ExportSprite(Sprite sprite, string folderPath)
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
        string filePath = Path.Combine(folderPath, $"{sprite.name}.png");

        File.WriteAllBytes(filePath, pngData);
    }
}