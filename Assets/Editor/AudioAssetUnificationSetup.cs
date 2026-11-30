using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Valida los clips canónicos en Assets/Resources/Audio y elimina el duplicado
/// Assets/Audio solo cuando todos sus wavs coinciden byte a byte.
/// Menú: Tools/Polish Zones/Unify Audio Assets
/// </summary>
public static class AudioAssetUnificationSetup
{
    private const string CanonicalRoot = "Assets/Resources/Audio";
    private const string DuplicateRoot = "Assets/Audio";

    private static readonly string[] ExpectedClips =
    {
        "Music/menu_loop.wav",
        "Music/level_loop.wav",
        "Music/boss_loop.wav",
        "SFX/jump.wav",
        "SFX/shoot.wav",
        "SFX/hit.wav",
        "SFX/pickup.wav",
        "SFX/enemy_death.wav",
        "SFX/checkpoint.wav",
        "SFX/ui_click.wav",
        "SFX/player_hurt.wav",
        "SFX/game_over.wav",
        "SFX/victory.wav",
        "SFX/boss_roar.wav"
    };

    [MenuItem("Tools/Polish Zones/Unify Audio Assets")]
    public static void Unify()
    {
        bool duplicatesRemoved = false;
        var canonicalPaths = new List<string>(ExpectedClips.Length);
        bool canonicalOk = true;

        // No se borra nada si falta cualquier clip canónico.
        foreach (string relative in ExpectedClips)
        {
            string assetPath = CombineAssetPath(CanonicalRoot, relative);
            string fullPath = ToFullPath(assetPath);
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
            {
                Debug.LogError("[AudioUnify] Missing canonical clip: " + assetPath);
                canonicalOk = false;
                continue;
            }

            canonicalPaths.Add(assetPath);
        }

        if (canonicalOk)
        {
            duplicatesRemoved = TryRemoveDuplicates();
            ReimportCanonical(canonicalPaths);
        }

        Debug.Log("[AudioUnify] Canonical clips=14; duplicates removed=" + (duplicatesRemoved ? "yes" : "no"));
    }

    private static bool TryRemoveDuplicates()
    {
        string duplicateFullPath = ToFullPath(DuplicateRoot);
        if (string.IsNullOrEmpty(duplicateFullPath) || !Directory.Exists(duplicateFullPath))
        {
            Debug.Log("[AudioUnify] Assets/Audio already absent");
            return false;
        }

        string[] files;
        try
        {
            files = Directory.GetFiles(duplicateFullPath, "*.wav", SearchOption.AllDirectories);
        }
        catch (Exception e)
        {
            Debug.LogError("[AudioUnify] Cannot enumerate duplicate wavs: " + e.Message);
            return false;
        }

        if (files == null)
        {
            Debug.LogError("[AudioUnify] Cannot enumerate duplicate wavs: null result");
            return false;
        }

        foreach (string file in files)
        {
            if (string.IsNullOrEmpty(file) || !File.Exists(file))
            {
                Debug.LogError("[AudioUnify] Invalid duplicate file; aborting deletion");
                return false;
            }

            string relative = file.Substring(duplicateFullPath.Length)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Replace('\\', '/');
            string canonicalAssetPath = CombineAssetPath(CanonicalRoot, relative);
            string canonicalFullPath = ToFullPath(canonicalAssetPath);

            if (string.IsNullOrEmpty(canonicalFullPath) || !File.Exists(canonicalFullPath) || !BytesEqual(file, canonicalFullPath))
            {
                Debug.LogError("[AudioUnify] Duplicate mismatch: " + relative + " (missing canonical or bytes differ); aborting deletion");
                return false;
            }
        }

        if (!AssetDatabase.DeleteAsset(DuplicateRoot))
        {
            Debug.LogError("[AudioUnify] Failed to delete duplicate: " + DuplicateRoot);
            return false;
        }

        Debug.Log("[AudioUnify] Removed duplicate Assets/Audio");
        return true;
    }

    private static bool BytesEqual(string leftPath, string rightPath)
    {
        byte[] left;
        byte[] right;
        try
        {
            left = File.ReadAllBytes(leftPath);
            right = File.ReadAllBytes(rightPath);
        }
        catch (Exception e)
        {
            Debug.LogError("[AudioUnify] Cannot compare clip bytes: " + e.Message);
            return false;
        }

        if (left == null || right == null || left.Length != right.Length)
            return false;

        for (int i = 0; i < left.Length; i++)
        {
            if (left[i] != right[i])
                return false;
        }

        return true;
    }

    private static void ReimportCanonical(List<string> canonicalPaths)
    {
        if (canonicalPaths == null || canonicalPaths.Count == 0)
            return;

        AssetDatabase.ImportAsset(CanonicalRoot, ImportAssetOptions.ForceUpdate);
        foreach (string path in canonicalPaths)
        {
            if (string.IsNullOrEmpty(path))
                continue;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static string CombineAssetPath(string root, string relative)
    {
        if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(relative))
            return string.Empty;

        return root.TrimEnd('/', '\\') + "/" + relative.Replace('\\', '/').TrimStart('/');
    }

    private static string ToFullPath(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath) || string.IsNullOrEmpty(Application.dataPath))
            return string.Empty;

        string normalized = assetPath.Replace('\\', '/').TrimStart('/');
        const string assetsPrefix = "Assets/";
        if (normalized.StartsWith(assetsPrefix, StringComparison.OrdinalIgnoreCase))
            normalized = normalized.Substring(assetsPrefix.Length);
        if (normalized.Contains(".."))
            return string.Empty;

        return Path.GetFullPath(Path.Combine(Application.dataPath, normalized.Replace('/', Path.DirectorySeparatorChar)));
    }
}
