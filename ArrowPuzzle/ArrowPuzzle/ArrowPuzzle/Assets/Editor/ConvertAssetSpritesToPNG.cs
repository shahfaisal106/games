using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.IO;
using System;

public class ConvertAssetSpritesToPNG : EditorWindow
{
    private GameObject selectedObject;
    private string outputFolder = "Assets/UpdateImages";

    [MenuItem("Tools/Convert Asset Sprites to PNG")]
    public static void ShowWindow()
    {
        GetWindow<ConvertAssetSpritesToPNG>().RefreshSelection();
    }

    private void OnGUI()
    {
        GUILayout.Label("Convert Asset Sprites to PNG", EditorStyles.boldLabel);

        selectedObject = (GameObject)EditorGUILayout.ObjectField("Select Prefab/Object", selectedObject, typeof(GameObject), true);
        outputFolder = EditorGUILayout.TextField("Output Folder", outputFolder);

        if (GUILayout.Button("Run Conversion"))
        {
            if (selectedObject == null)
            {
                EditorUtility.DisplayDialog("Error", "Please select a GameObject or Prefab first!", "OK");
                return;
            }
            ConvertSprites(selectedObject);
        }
    }

    private void RefreshSelection()
    {
        if (Selection.activeGameObject != null)
        {
            selectedObject = Selection.activeGameObject;
        }
    }

    private void ConvertSprites(GameObject rootObject)
    {
        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
        }

        int convertedCount = 0;

        // Scan all children objects
        Image[] uiImages = rootObject.GetComponentsInChildren<Image>(true);
        SpriteRenderer[] spriteRenderers = rootObject.GetComponentsInChildren<SpriteRenderer>(true);

        foreach (Image img in uiImages)
        {
            if (img.sprite != null && AssetDatabase.Contains(img.sprite))
            {
                string newSpritePath = ExportSprite(img.sprite);
                if (!string.IsNullOrEmpty(newSpritePath))
                {
                    img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(newSpritePath);
                    convertedCount++;
                }
            }
        }

        foreach (SpriteRenderer sr in spriteRenderers)
        {
            if (sr.sprite != null && AssetDatabase.Contains(sr.sprite))
            {
                string newSpritePath = ExportSprite(sr.sprite);
                if (!string.IsNullOrEmpty(newSpritePath))
                {
                    sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(newSpritePath);
                    convertedCount++;
                }
            }
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Conversion Complete", $"Converted {convertedCount} sprites and saved in {outputFolder}", "OK");
    }

    private string ExportSprite(Sprite sprite)
    {
        if (!sprite.texture.isReadable)
        {
            UnityEngine.Debug.LogError($"Texture '{sprite.name}' is not readable. Please enable Read/Write in the import settings.");
            return string.Empty;
        }

        Texture2D texture = DuplicateTexture(sprite.texture);
        Rect rect = sprite.textureRect;

        int x = Mathf.RoundToInt(rect.x);
        int y = Mathf.RoundToInt(rect.y);
        int width = Mathf.RoundToInt(rect.width);
        int height = Mathf.RoundToInt(rect.height);

        Texture2D croppedTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        croppedTexture.SetPixels(texture.GetPixels(x, y, width, height));
        croppedTexture.Apply();

        string filePath = Path.Combine(outputFolder, $"{sprite.name}.png");
        File.WriteAllBytes(filePath, croppedTexture.EncodeToPNG());

        AssetDatabase.ImportAsset(filePath);
        TextureImporter importer = AssetImporter.GetAtPath(filePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePivot = new UnityEngine.Vector2(sprite.pivot.x / sprite.texture.width, sprite.pivot.y / sprite.texture.height);
            importer.spriteBorder = sprite.border;
            importer.SaveAndReimport();
        }

        return filePath;
    }

    private Texture2D DuplicateTexture(Texture2D source)
    {
        RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.sRGB);
        Graphics.Blit(source, rt);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D readableTexture = new Texture2D(source.width, source.height);
        readableTexture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        readableTexture.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);
        return readableTexture;
    }
}
