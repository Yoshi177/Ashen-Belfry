using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new System.Exception("Scene has changes");
foreach(var n in new[]{"Knight","Bard","City","Foes","Street","Sewer"}){
var i=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/"+n+".png");
i.textureType=TextureImporterType.Default;i.npotScale=TextureImporterNPOTScale.None;i.isReadable=n=="Knight"||n=="Bard"||n=="Foes";i.textureCompression=TextureImporterCompression.Uncompressed;i.mipmapEnabled=false;i.filterMode=FilterMode.Point;i.alphaIsTransparency=true;i.SaveAndReimport();
}
var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
cam.tag="MainCamera";cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
new GameObject("Belfry",typeof(Belfry));
var dest="Assets/Scenes/Belfry.unity";
if(!EditorSceneManager.SaveScene(scene,dest))throw new System.Exception("Save failed");
var entries=EditorBuildSettings.scenes.Where(s=>s.path!=dest).ToList();
foreach(var s in entries)s.enabled=false;
entries.Insert(0,new EditorBuildSettingsScene(dest,true));
EditorBuildSettings.scenes=entries.ToArray();
AssetDatabase.SaveAssets();
return scene.path;
