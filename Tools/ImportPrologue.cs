using UnityEditor;
using UnityEngine;
AssetDatabase.Refresh();
foreach(var id in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Prologue"})){
    var i=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(id));
    i.textureType=TextureImporterType.Default;
    i.spriteImportMode=SpriteImportMode.None;
    i.npotScale=TextureImporterNPOTScale.None;
    i.isReadable=false;
    i.textureCompression=TextureImporterCompression.Uncompressed;
    i.mipmapEnabled=false;
    i.filterMode=FilterMode.Bilinear;
    i.wrapMode=TextureWrapMode.Clamp;
    i.alphaIsTransparency=i.DoesSourceTextureHaveAlpha();
    i.SaveAndReimport();
}
var audio=AssetImporter.GetAtPath("Assets/Resources/Prologue/WetStone.wav") as AudioImporter;
if(audio!=null && audio.forceToMono){
    audio.forceToMono=false;
    audio.SaveAndReimport();
}
