#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace AsSiyadah.EditorTools
{
    /// <summary>
    /// Mengimpor PNG di <c>Assets/UI/Futuristik/**/Ikon</c> sebagai Sprite (tanpa menyentuh ProjectSettings): satu sprite, mipmap hidup supaya
    /// ikon 128 px tetap halus saat diperkecil jadi 24-48 satuan, tanpa kompresi (tepi tajam).
    /// </summary>
    public sealed class PengaturIkonFuturistik : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string jalur = assetPath.Replace('\\', '/');
            if (!jalur.StartsWith("Assets/UI/Futuristik/") || !jalur.Contains("/Ikon/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.filterMode = FilterMode.Trilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.spritePixelsPerUnit = 100f;
            imp.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
#endif
