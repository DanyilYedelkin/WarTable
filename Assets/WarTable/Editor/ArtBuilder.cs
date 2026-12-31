using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D;
using UnityEditor.U2D;
using WarTable.Core;

namespace WarTable.EditorTools
{
    internal sealed class ArtBuilder
    {
        private const int IconSize = 128;

        private readonly string _folder;

        public ArtBuilder(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(SpriteFolder);
            AssetDatabase.Refresh();
        }

        private string SpriteFolder => _folder + "/Sprites";

        public Sprite Icon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");

        public void BuildSprites()
        {
            // otherwise the atlas is repacked after every sprite; BuildAtlas enables it again
            EditorSettings.spritePackerMode = SpritePackerMode.Disabled;
            foreach (var name in IconPainter.Names) WriteSprite(name, IconSize, IconPainter.Draw(name, IconSize), 0, 100);
            WriteSprite("panel", 128, IconPainter.DrawPanel(128, 36, 0), 44, 200);
            WriteSprite("panelline", 128, IconPainter.DrawPanel(128, 36, 4), 44, 200);
            WriteSprite("bar", 32, IconPainter.DrawPanel(32, 10, 0), 12, 200);
            BuildAtlas();
        }

        public Texture2D BuildTerrain()
        {
            const int size = 2048;
            var path = _folder + "/Terrain.png";
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
            texture.LoadRawTextureData(TerrainPainter.Paint(size, WorldGenerator.DefaultSize, WorldGenerator.DefaultSeed));
            Save(texture, path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public Texture2D BuildGrid()
        {
            const int size = 128;
            var path = _folder + "/Grid.png";
            var pixels = new Color32[size * size];
            for (var i = 0; i < pixels.Length; i++)
            {
                var onLine = i % size == 0 || i / size == 0;
                pixels[i] = new Color32(0x1B, 0x25, 0x33, (byte)(onLine ? 90 : 0));
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            Save(texture, path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private void WriteSprite(string name, int size, float[] coverage, int border, int pixelsPerUnit)
        {
            var path = $"{SpriteFolder}/{name}.png";
            var pixels = new Color32[coverage.Length];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, (byte)(coverage[i] * 255));
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            Save(texture, path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = pixelsPerUnit;
            settings.spriteBorder = Vector4.one * border;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.npotScale = TextureImporterNPOTScale.None; // the default is not allowed for sprites
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed; // compressed in the atlas
            importer.SaveAndReimport();
        }

        private void BuildAtlas()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            var path = _folder + "/Ui.spriteatlasv2";
            var atlas = new SpriteAtlasAsset();
            atlas.Add(new Object[] { AssetDatabase.LoadAssetAtPath<DefaultAsset>(SpriteFolder) });
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path);

            if (AssetImporter.GetAtPath(path) is SpriteAtlasImporter importer)
            {
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    enableRotation = false,
                    enableTightPacking = false,
                    padding = 4
                };
                importer.SaveAndReimport();
            }
        }

        private static void Save(Texture2D texture, string path)
        {
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
    }
}
