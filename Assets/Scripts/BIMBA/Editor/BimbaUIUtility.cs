using System.IO;
using UnityEditor;
using UnityEngine;

namespace BIMBA.Editor
{
    /// <summary>
    /// Generates helper UI assets for the BIMBA_AR project.
    /// Runs automatically on editor load / recompile.
    /// </summary>
    [InitializeOnLoad]
    public static class BimbaUIUtility
    {
        private const string RoundedPanelPath = "Assets/Textures/BIMBA/RoundedPanel.png";

        // Texture is 128×128; corner radius 28px gives a visible but not excessive curve
        private const int TexSize    = 128;
        private const int CornerRadius = 28;

        static BimbaUIUtility()
        {
            GenerateRoundedPanelSprite();
        }

        /// <summary>Generates a white rounded-rectangle 9-slice sprite used by the login card.</summary>
        [MenuItem("BIMBA/Generate Rounded Panel Sprite")]
        public static void GenerateRoundedPanelSprite()
        {
            string fullPath = Path.Combine(Application.dataPath,
                RoundedPanelPath.Substring("Assets/".Length));

            if (File.Exists(fullPath))
            {
                // Ensure import settings are correct even if file already exists
                EnsureImportSettings();
                return;
            }

            // ── Build texture ──────────────────────────────────────────────────
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            var pixels = new Color[TexSize * TexSize];

            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    pixels[y * TexSize + x] = IsInsideRoundedRect(x, y) ? Color.white : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            // ── Save PNG ───────────────────────────────────────────────────────
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.Refresh();
            EnsureImportSettings();

            Debug.Log("[BIMBA] Rounded panel sprite created at " + RoundedPanelPath);
        }

        private static void EnsureImportSettings()
        {
            var importer = AssetImporter.GetAtPath(RoundedPanelPath) as TextureImporter;
            if (importer == null) return;

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            { importer.textureType = TextureImporterType.Sprite; changed = true; }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }

            // Borders define the 9-slice region — match the corner radius
            var border = new Vector4(CornerRadius, CornerRadius, CornerRadius, CornerRadius);
            if (importer.spriteBorder != border)
            { importer.spriteBorder = border; changed = true; }

            if (importer.filterMode != FilterMode.Bilinear)
            { importer.filterMode = FilterMode.Bilinear; changed = true; }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }

            if (changed) importer.SaveAndReimport();
        }

        private static bool IsInsideRoundedRect(int x, int y)
        {
            int r = CornerRadius;
            int w = TexSize, h = TexSize;

            // Four corner quadrants
            if (x < r && y < r)
            {
                int dx = x - r, dy = y - r;
                return dx * dx + dy * dy <= r * r;
            }
            if (x >= w - r && y < r)
            {
                int dx = x - (w - r), dy = y - r;
                return dx * dx + dy * dy <= r * r;
            }
            if (x < r && y >= h - r)
            {
                int dx = x - r, dy = y - (h - r);
                return dx * dx + dy * dy <= r * r;
            }
            if (x >= w - r && y >= h - r)
            {
                int dx = x - (w - r), dy = y - (h - r);
                return dx * dx + dy * dy <= r * r;
            }

            return true;
        }
    }
}
