using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NullSector.Editor
{
    public static class GolemAssetImporter
    {
        private const string Root = "Assets/Mecha-stone Golem 0.1";
        private const string CharacterPath = Root + "/PNG sheet/Character_sheet.png";
        private const string LaserPath = Root + "/weapon PNG/Laser_sheet.png";
        private const string ProjectilePath = Root + "/weapon PNG/arm_projectile.png";
        private const string GlowPath = Root + "/weapon PNG/arm_projectile_glowing.png";

        private const int CellSize = 100;
        private const float PixelsPerUnit = 100f;

        private struct SpriteSlice
        {
            public string Name;
            public Rect Rect;
        }

        [MenuItem("Tools/Null Sector/Import Mecha-Stone Golem")]
        public static void Import()
        {
            Apply(CharacterPath);
            Apply(LaserPath);
            Apply(ProjectilePath);
            Apply(GlowPath);

            Debug.Log("Character=67, Laser=14, Projectile=1, Glow=6");
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Null Sector/Validate Mecha-Stone Golem Import")]
        public static void Validate()
        {
            ValidateFile(CharacterPath, "Character");
            ValidateFile(LaserPath, "Laser");
            ValidateFile(ProjectilePath, "Projectile");
            ValidateFile(GlowPath, "Glow");
        }

        private static SpriteSlice[] GetExpectedSlices(string path)
        {
            if (path == CharacterPath)
            {
                return BuildCharacterSlices();
            }

            if (path == LaserPath)
            {
                return BuildLaserSlices();
            }

            if (path == GlowPath)
            {
                return BuildGlowSlices();
            }

            return new SpriteSlice[0];
        }

        private static SpriteImportMode GetMode(SpriteSlice[] expected)
        {
            return expected != null && expected.Length > 0 ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        }

        private static bool EnsureFullRectMesh(TextureImporter importer)
        {
            if (importer == null)
            {
                return false;
            }

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType == SpriteMeshType.FullRect)
            {
                return false;
            }

            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            return true;
        }

        private static void Apply(string path)
        {
            SpriteSlice[] expected = GetExpectedSlices(path);
            SpriteImportMode mode = GetMode(expected);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("GolemAssetImporter: TextureImporter not found at " + path);
                return;
            }

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != mode)
            {
                importer.spriteImportMode = mode;
                changed = true;
            }

            if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
            {
                importer.spritePixelsPerUnit = PixelsPerUnit;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.alphaSource != TextureImporterAlphaSource.FromInput)
            {
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                changed = true;
            }

            if (!importer.sRGBTexture)
            {
                importer.sRGBTexture = true;
                changed = true;
            }

            if (importer.maxTextureSize != 2048)
            {
                importer.maxTextureSize = 2048;
                changed = true;
            }

            if (importer.textureShape != TextureImporterShape.Texture2D)
            {
                importer.textureShape = TextureImporterShape.Texture2D;
                changed = true;
            }

            if (EnsureFullRectMesh(importer))
            {
                changed = true;
            }

            // API obsoleta aún válida en 6000.5; migrar a ISpriteEditorDataProvider queda fuera de este fix.
#pragma warning disable 0618
            if (mode == SpriteImportMode.Multiple)
            {
                SpriteMetaData[] target = ToMetaData(expected);
                if (!SameMetaData(importer.spritesheet, target))
                {
                    importer.spritesheet = target;
                    changed = true;
                }
            }
            else if (importer.spritesheet != null && importer.spritesheet.Length > 1)
            {
                importer.spritesheet = new SpriteMetaData[0];
                changed = true;
            }
#pragma warning restore 0618

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static void ValidateFile(string path, string label)
        {
            SpriteSlice[] expected = GetExpectedSlices(path);
            SpriteImportMode mode = GetMode(expected);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                LogResult(label, false, "TextureImporter not found at " + path);
                return;
            }

            List<string> errors = new List<string>();

            if (importer.textureType != TextureImporterType.Sprite)
            {
                errors.Add("type != Sprite");
            }

            if (importer.spriteImportMode != mode)
            {
                errors.Add("mode != " + mode);
            }

            if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
            {
                errors.Add("PPU != 100");
            }

            if (importer.filterMode != FilterMode.Point)
            {
                errors.Add("filter != Point");
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                errors.Add("compression != Uncompressed");
            }

            if (importer.mipmapEnabled)
            {
                errors.Add("mipmaps enabled");
            }

            if (!importer.alphaIsTransparency)
            {
                errors.Add("alphaIsTransparency off");
            }

            if (importer.alphaSource != TextureImporterAlphaSource.FromInput)
            {
                errors.Add("alphaSource != FromInput");
            }

            if (!importer.sRGBTexture)
            {
                errors.Add("sRGBTexture off");
            }

            if (importer.maxTextureSize != 2048)
            {
                errors.Add("maxTextureSize != 2048");
            }

            if (importer.textureShape != TextureImporterShape.Texture2D)
            {
                errors.Add("textureShape != Texture2D");
            }

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                errors.Add("spriteMeshType != FullRect");
            }

            // API obsoleta aún válida en 6000.5; migrar a ISpriteEditorDataProvider queda fuera de este fix.
#pragma warning disable 0618
            SpriteMetaData[] actual = importer.spritesheet;
#pragma warning restore 0618
            if (mode == SpriteImportMode.Multiple)
            {
                if (actual == null)
                {
                    errors.Add("spritesheet null");
                }
                else
                {
                    SpriteMetaData[] target = ToMetaData(expected);
                    if (actual.Length != target.Length)
                    {
                        errors.Add("slices=" + actual.Length + " expected=" + target.Length);
                    }
                    else
                    {
                        for (int i = 0; i < target.Length; i++)
                        {
                            if (!SameSpriteMeta(actual[i], target[i]))
                            {
                                errors.Add("slice[" + i + "] mismatch");
                            }
                        }
                    }
                }
            }
            else
            {
                if (actual != null && actual.Length > 1)
                {
                    errors.Add("slices=" + actual.Length + " expected 0 or 1");
                }

                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                {
                    errors.Add("no Sprite asset");
                }
            }

            string summary = mode == SpriteImportMode.Single ? "1 sprite (Single)" : expected.Length + " sprite(s)";
            LogResult(label, errors.Count == 0, errors.Count == 0 ? summary : string.Join(", ", errors));
        }

        private static void LogResult(string label, bool pass, string detail)
        {
            if (pass)
            {
                Debug.Log("PASS " + label + ": " + detail);
            }
            else
            {
                Debug.LogError("FAIL " + label + ": " + detail);
            }
        }

        private static SpriteMetaData[] ToMetaData(SpriteSlice[] slices)
        {
            if (slices == null)
            {
                return new SpriteMetaData[0];
            }

            SpriteMetaData[] metadata = new SpriteMetaData[slices.Length];
            for (int i = 0; i < slices.Length; i++)
            {
                metadata[i] = new SpriteMetaData
                {
                    name = slices[i].Name,
                    rect = slices[i].Rect,
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                };
            }

            return metadata;
        }

        private static bool SameMetaData(SpriteMetaData[] current, SpriteMetaData[] target)
        {
            if (current == null || current.Length != target.Length)
            {
                return false;
            }

            for (int i = 0; i < target.Length; i++)
            {
                if (!SameSpriteMeta(current[i], target[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool SameSpriteMeta(in SpriteMetaData a, in SpriteMetaData b)
        {
            return string.Equals(a.name, b.name, StringComparison.Ordinal) &&
                   a.rect == b.rect &&
                   a.alignment == b.alignment &&
                   a.pivot == b.pivot &&
                   a.border == b.border;
        }

        private static SpriteSlice[] BuildCharacterSlices()
        {
            List<SpriteSlice> slices = new List<SpriteSlice>(67);
            const int sheetRows = 10;

            AddFrames(slices, "idle_", 0, 0, 0, 4, sheetRows);
            AddFrames(slices, "glow_", 0, 1, 0, 8, sheetRows);
            AddFrames(slices, "shoot_", 0, 2, 0, 9, sheetRows);
            AddFrames(slices, "immune_", 0, 3, 0, 8, sheetRows);
            AddFrames(slices, "melee_", 0, 4, 0, 7, sheetRows);
            AddFrames(slices, "laser_cast_", 0, 5, 0, 7, sheetRows);
            AddFrames(slices, "shield_cast_", 0, 6, 0, 10, sheetRows);
            AddFrames(slices, "death_", 0, 7, 0, 10, sheetRows);
            AddFrames(slices, "death_", 10, 8, 0, 4, sheetRows);

            return slices.ToArray();
        }

        private static SpriteSlice[] BuildLaserSlices()
        {
            List<SpriteSlice> slices = new List<SpriteSlice>(14);
            for (int f = 0; f < 14; f++)
            {
                slices.Add(new SpriteSlice
                {
                    Name = "laser_beam_" + f.ToString("00"),
                    Rect = new Rect(0f, (13 - f) * CellSize, CellSize * 3, CellSize)
                });
            }

            return slices.ToArray();
        }

        private static SpriteSlice[] BuildGlowSlices()
        {
            List<SpriteSlice> slices = new List<SpriteSlice>(6);
            AddFrames(slices, "arm_glow_", 0, 0, 0, 3, 3);
            AddFrames(slices, "arm_glow_", 3, 1, 0, 3, 3);
            return slices.ToArray();
        }

        private static void AddFrames(List<SpriteSlice> slices, string prefix, int firstIndex, int row,
            int firstColumn, int count, int sheetRows)
        {
            AddFrames(slices, prefix, firstIndex, row, firstColumn, count, sheetRows, CellSize, CellSize);
        }

        private static void AddFrames(List<SpriteSlice> slices, string prefix, int firstIndex, int row,
            int firstColumn, int count, int sheetRows, int cellWidth, int cellHeight)
        {
            for (int i = 0; i < count; i++)
            {
                int index = firstIndex + i;
                int column = firstColumn + i;
                Rect rect = new Rect(column * cellWidth, (sheetRows - 1 - row) * cellHeight, cellWidth, cellHeight);
                slices.Add(new SpriteSlice
                {
                    Name = prefix + index.ToString("00"),
                    Rect = rect
                });
            }
        }
    }
}
