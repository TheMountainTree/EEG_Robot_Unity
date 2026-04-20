using System.IO;
using UnityEditor;
using UnityEngine;

public static class CreateWhiteSprite
{
    private const string FolderPath = "Assets/SSVEP";
    private const string TexturePath = FolderPath + "/White1x1.png";

    [MenuItem("Tools/SSVEP/Create 1x1 White Sprite")]
    public static void Create()
    {
        // 1. 创建目录
        if (!AssetDatabase.IsValidFolder(FolderPath))
        {
            AssetDatabase.CreateFolder("Assets", "SSVEP");
        }

        // 2. 创建 1x1 纯白纹理
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        // 3. 编码为 PNG 并写入磁盘
        byte[] pngData = tex.EncodeToPNG();
        File.WriteAllBytes(TexturePath, pngData);

        Object.DestroyImmediate(tex);

        // 4. 刷新资源数据库
        AssetDatabase.Refresh();

        // 5. 设置导入参数为 UI Sprite
        TextureImporter importer = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.sRGBTexture = true;

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        AssetDatabase.Refresh();

        Texture2D asset = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        if (asset != null)
        {
            EditorGUIUtility.PingObject(asset);
            Selection.activeObject = asset;
            Debug.Log("已创建纯白 1x1 Sprite: " + TexturePath);
        }
        else
        {
            Debug.LogWarning("White1x1.png 已写入，但未成功选中资源。");
        }
    }
}