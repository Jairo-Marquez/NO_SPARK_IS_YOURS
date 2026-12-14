using System;
using UnityEditor;
using UnityEngine;

namespace NoSpark.Renacimiento.Editor
{
    sealed class RepertoryImporter : AssetPostprocessor
    {
        const string Folder = "Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/RenacerR17/";
        const string DockFolder = "Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/RenacerR18/";
        const string ViveroFolder = "Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/RenacerR19/";
        bool LargeAsset => assetPath.StartsWith(DockFolder,StringComparison.Ordinal) ||
            assetPath.StartsWith(ViveroFolder,StringComparison.Ordinal);

        void OnPreprocessTexture()
        {
            if (!LargeAsset && !assetPath.StartsWith(Folder,StringComparison.Ordinal)) return;
            var importer=(TextureImporter)assetImporter;
            importer.textureType=TextureImporterType.Default;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.mipmapEnabled=false;
            importer.alphaIsTransparency=true;
            importer.filterMode=FilterMode.Point;
            importer.wrapMode=TextureWrapMode.Clamp;
            if (LargeAsset) importer.maxTextureSize=4096;
        }

        void OnPreprocessAudio()
        {
            if (!LargeAsset && !assetPath.StartsWith(Folder,StringComparison.Ordinal)) return;
            var importer=(AudioImporter)assetImporter;
            var settings=importer.defaultSampleSettings;
            settings.compressionFormat=AudioCompressionFormat.PCM;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings=settings;
        }
    }
}
