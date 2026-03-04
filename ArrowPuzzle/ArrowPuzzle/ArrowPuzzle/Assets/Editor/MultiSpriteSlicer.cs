using UnityEditor;
using UnityEngine;

public class MultiSpriteSlicer : MonoBehaviour
{
    [MenuItem("Tools/Slice All Selected Sprites (85x85)")]
    public static void SliceSelectedSprites()
    {
        Object[] selectedObjects = Selection.objects;
        if (selectedObjects.Length == 0)
        {
            Debug.LogWarning("⚠️ No texture selected!");
            return;
        }

        int totalTextures = 0;
        int totalSlices = 0;

        foreach (Object obj in selectedObjects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            TextureImporter textureImporter = AssetImporter.GetAtPath(path) as TextureImporter;

            if (textureImporter == null || textureImporter.spriteImportMode != SpriteImportMode.Multiple)
            {
                Debug.LogWarning($"❌ {obj.name} is not set to Multiple mode. Skipped.");
                continue;
            }

            textureImporter.isReadable = true;
            textureImporter.spriteImportMode = SpriteImportMode.Multiple;

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int width = texture.width;
            int height = texture.height;

            int cellSizeX = 85;
            int cellSizeY = 85;
            int columns = width / cellSizeX;
            int rows = height / cellSizeY;
            int total = columns * rows;

            SpriteMetaData[] metas = new SpriteMetaData[total];

            int index = 0;
            for (int y = rows - 1; y >= 0; y--)
            {
                for (int x = 0; x < columns; x++)
                {
                    SpriteMetaData meta = new SpriteMetaData();
                    meta.rect = new Rect(x * cellSizeX, y * cellSizeY, cellSizeX, cellSizeY);
                    meta.name = obj.name + "_" + index;
                    meta.pivot = new Vector2(0.5f, 0.5f);
                    metas[index] = meta;
                    index++;
                }
            }

            textureImporter.spritesheet = metas;
            EditorUtility.SetDirty(textureImporter);
            textureImporter.SaveAndReimport();

            Debug.Log($"✅ Sliced {total} sprites from {obj.name}");
            totalTextures++;
            totalSlices += total;
        }

        Debug.Log($"🎯 Completed slicing {totalSlices} sprites from {totalTextures} textures.");
    }
}