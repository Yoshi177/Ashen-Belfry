using UnityEditor;
using UnityEngine;
AssetDatabase.Refresh();
foreach(var n in new[]{"Blade","Motion"}){
    var i=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+n+".png");
    i.textureType=TextureImporterType.Default;i.npotScale=TextureImporterNPOTScale.None;
    i.isReadable=true;i.textureCompression=TextureImporterCompression.Uncompressed;
    i.mipmapEnabled=false;i.filterMode=FilterMode.Point;i.alphaIsTransparency=true;
    i.SaveAndReimport();
}
var sounds=AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Resources/Foley"});
AssetDatabase.StartAssetEditing();
try {
    foreach(var id in sounds){
        var a=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(id));
        var s=a.defaultSampleSettings;
        s.loadType=AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat=AudioCompressionFormat.PCM;
        a.defaultSampleSettings=s;
        a.SaveAndReimport();
    }
}finally{AssetDatabase.StopAssetEditing();}
return sounds.Length;
