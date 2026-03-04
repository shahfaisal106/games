using UnityEditor;
using UnityEngine;

public class AutoSpriteSlicer : MonoBehaviour
{
    [MenuItem("Tools/Slice Selected Sprite (85x85)")]
    public static void SliceSprite()
    {
        Object selected = Selection.activeObject;
        if (selected == null) return;

        string path = AssetDatabase.GetAssetPath(selected);
        TextureImporter textureImporter = AssetImporter.GetAtPath(path) as TextureImporter;
        if (textureImporter == null || textureImporter.spriteImportMode != SpriteImportMode.Multiple)
        {
            Debug.LogError("Selected texture is not set to Multiple mode!");
            return;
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
                meta.name = selected.name + "_" + index;
                meta.pivot = new Vector2(0.5f, 0.5f);
                metas[index] = meta;
                index++;
            }
        }

        textureImporter.spritesheet = metas;
        EditorUtility.SetDirty(textureImporter);
        textureImporter.SaveAndReimport();

        Debug.Log($"✅ Sliced {total} sprites from {selected.name}");
    }
}