using UnityEditor;
using UnityEngine;
AssetDatabase.Refresh();
foreach(var n in new[]{"Citizens","Gates","Districts","Steeples"}){
    var i=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+n+".png");
    i.textureType=TextureImporterType.Default;i.npotScale=TextureImporterNPOTScale.None;
    i.isReadable=true;i.textureCompression=TextureImporterCompression.Uncompressed;
    i.mipmapEnabled=false;i.filterMode=FilterMode.Point;i.alphaIsTransparency=true;
    i.SaveAndReimport();
}
