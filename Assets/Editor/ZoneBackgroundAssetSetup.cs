using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Prepara los sprites de fondo: importa 01.jpg y divide Back03.jfif en 3 franjas.
/// Menú: Tools > Polish Zones > Prepare Background Assets
/// </summary>
public static class ZoneBackgroundAssetSetup
{
    private const string Zone02Source = "Assets/Materials/01.jpg";
    private const string Zone03Source = "Assets/Back03.jfif";
    private const string Zone03SourceJpg = "Assets/Backgrounds/Zone03/Source03.jpg";
    private const string Zone03Folder = "Assets/Backgrounds/Zone03";

    private static readonly string[] Zone03Names =
    {
        "Zone03_Far.png",
        "Zone03_Mid.png",
        "Zone03_Near.png"
    };

    [MenuItem("Tools/Polish Zones/Prepare Background Assets")]
    public static void Prepare()
    {
        ConfigureSpriteImporter(Zone02Source);
        Debug.Log("[ZoneBackground] 01.jpg ready");

        EnsureFolder("Assets/Backgrounds");
        EnsureFolder(Zone03Folder);

        string effectiveSource = Zone03Source;
        if (!(AssetImporter.GetAtPath(Zone03Source) is TextureImporter))
        {
            try
            {
                File.Copy(ToFileSystemPath(Zone03Source), ToFileSystemPath(Zone03SourceJpg), true);
                AssetDatabase.ImportAsset(Zone03SourceJpg, ImportAssetOptions.ForceUpdate);
                effectiveSource = Zone03SourceJpg;
            }
            catch
            {
                Debug.LogError("[ZoneBackground] Could not prepare readable source for Back03.jfif");
                return;
            }
        }

        string[] generatedPaths =
        {
            Zone03Folder + "/" + Zone03Names[0],
            Zone03Folder + "/" + Zone03Names[1],
            Zone03Folder + "/" + Zone03Names[2]
        };

        bool stripsGenerated = false;
        TextureImporter importer = AssetImporter.GetAtPath(effectiveSource) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("[ZoneBackground] TextureImporter not found: " + effectiveSource);
        }
        else
        {
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool originalIsReadable = settings.readable;
            int originalMaxTextureSize = importer.maxTextureSize;

            try
            {
                settings.readable = true;
                importer.SetTextureSettings(settings);
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();

                Texture2D src = AssetDatabase.LoadAssetAtPath<Texture2D>(effectiveSource);
                if (src == null)
                {
                    Debug.LogError("[ZoneBackground] Could not load texture: " + effectiveSource);
                }
                else if (src.height % 3 != 0)
                {
                    Debug.LogError("[ZoneBackground] " + effectiveSource + " height " + src.height + " is not divisible by 3.");
                }
                else
                {
                    int width = src.width;
                    int stripHeight = src.height / 3;

                    int[] stripYs =
                    {
                        src.height - stripHeight,
                        src.height - 2 * stripHeight,
                        0
                    };
                    for (int i = 0; i < generatedPaths.Length; i++)
                    {
                        if (AssetDatabase.LoadMainAssetAtPath(generatedPaths[i]) != null)
                            AssetDatabase.DeleteAsset(generatedPaths[i]);

                        WriteStrip(src, stripYs[i], width, stripHeight, generatedPaths[i]);
                    }
                    stripsGenerated = true;
                }
            }
            finally
            {
                TextureImporterSettings restoreSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(restoreSettings);
                restoreSettings.readable = originalIsReadable;
                importer.SetTextureSettings(restoreSettings);
                importer.maxTextureSize = originalMaxTextureSize;
                importer.SaveAndReimport();
            }
        }

        if (stripsGenerated)
        {
            for (int i = 0; i < generatedPaths.Length; i++)
            {
                AssetDatabase.ImportAsset(generatedPaths[i], ImportAssetOptions.ForceUpdate);
                ConfigureSpriteImporter(generatedPaths[i], 100f, false);
                Debug.Log("[ZoneBackground] " + Zone03Names[i] + " ready");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ZoneBackground] Prepare complete.");
    }

    private static void ConfigureSpriteImporter(string path, float ppu = 100f, bool alphaIsTransparency = false)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("[ZoneBackground] TextureImporter not found: " + path);
            return;
        }

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spritePixelsPerUnit = ppu;
        settings.filterMode = FilterMode.Bilinear;
        settings.mipmapEnabled = false;
        settings.alphaIsTransparency = alphaIsTransparency;
        importer.SetTextureSettings(settings);
        importer.maxTextureSize = 4096;

        TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
        standalone.maxTextureSize = 4096;
        standalone.overridden = true;
        importer.SetPlatformTextureSettings(standalone);

        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }

    private static void WriteStrip(Texture2D src, int y, int width, int stripHeight, string assetPath)
    {
        Texture2D tmp = new Texture2D(width, stripHeight, TextureFormat.RGBA32, false, false);
        try
        {
            tmp.SetPixels(src.GetPixels(0, y, width, stripHeight));
            tmp.Apply();
            File.WriteAllBytes(ToFileSystemPath(assetPath), tmp.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tmp);
        }
    }

    private static string ToFileSystemPath(string assetPath)
    {
        string projectRoot = Path.GetDirectoryName(Application.dataPath);
        return Path.GetFullPath(Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar)));
    }

    private static void EnsureFolder(string assetFolder)
    {
        if (AssetDatabase.IsValidFolder(assetFolder)) return;

        string normalized = assetFolder.Replace('\\', '/');
        string parent = Path.GetDirectoryName(normalized).Replace('\\', '/');
        string name = Path.GetFileName(normalized);

        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);

        AssetDatabase.CreateFolder(parent, name);
    }
}
