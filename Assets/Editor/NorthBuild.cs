using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

class NorthArt : AssetPostprocessor {
    public override uint GetVersion() => 4;
    void OnPreprocessModel() {
        if(assetPath.StartsWith("Assets/Resources/Solstice/")){
            var part=(ModelImporter)assetImporter;
            part.materialImportMode=ModelImporterMaterialImportMode.None;
            part.animationType=assetPath.EndsWith("/Hand.fbx")?ModelImporterAnimationType.Generic:ModelImporterAnimationType.None;
            part.importAnimation=false;
            part.optimizeGameObjects=false;
            part.importNormals=ModelImporterNormals.Import;
            part.importTangents=ModelImporterTangents.CalculateMikk;
            return;
        }
        if(assetPath.EndsWith("/PolarCub.fbx")||assetPath.EndsWith("/Emperor.fbx")){
            var creature=(ModelImporter)assetImporter;
            creature.animationType=ModelImporterAnimationType.Generic;
            creature.optimizeGameObjects=false;creature.importAnimation=false;
            creature.materialImportMode=ModelImporterMaterialImportMode.None;
            return;
        }
        if(assetPath.EndsWith("GiftBox.fbx")||assetPath.EndsWith("Reindeer.fbx")){
            var animal=(ModelImporter)assetImporter;animal.isReadable=true;animal.importAnimation=false;animal.materialImportMode=ModelImporterMaterialImportMode.None;return;
        }
        if (!assetPath.EndsWith("Nicholas.fbx")) return;
        var m=(ModelImporter)assetImporter;
        m.isReadable=true;
        m.animationType=ModelImporterAnimationType.Generic;
        m.importAnimation=false;
        m.importBlendShapes=true;
        m.materialImportMode=ModelImporterMaterialImportMode.None;
        m.optimizeGameObjects=false;
        m.importNormals=ModelImporterNormals.Calculate;
        m.normalSmoothingAngle=170f;
        m.importBlendShapeNormals=ModelImporterNormals.None;
        m.importTangents=ModelImporterTangents.CalculateMikk;
    }
    void OnPreprocessTexture() {
        if (!assetPath.StartsWith("Assets/Resources/")) return;
        var t=(TextureImporter)assetImporter;
        t.isReadable=assetPath.Contains("Faces");
        t.maxTextureSize=assetPath.Contains("Velvet")||assetPath.Contains("Headlines")?4096:2048;
        t.npotScale=TextureImporterNPOTScale.None;
        t.wrapMode=TextureWrapMode.Clamp;
        if(assetPath.EndsWith("/EarthAtlas.png"))t.wrapModeU=TextureWrapMode.Repeat;
        t.mipmapEnabled=!(assetPath.Contains("Faces")||assetPath.Contains("Village")||assetPath.Contains("Spells"));
        t.sRGBTexture=!assetPath.Contains("Weave");
        t.textureCompression=assetPath.Contains("Velvet")||assetPath.Contains("Weave")?TextureImporterCompression.CompressedHQ:TextureImporterCompression.Uncompressed;
        if(assetPath.StartsWith("Assets/Resources/Solstice/")){
            t.sRGBTexture=!assetPath.EndsWith("_surface.png");
            t.textureCompression=TextureImporterCompression.CompressedHQ;
            t.alphaIsTransparency=false;
            t.anisoLevel=4;
        }
    }
}

public static class NorthBuild {
    const string SceneName = "Assets/Solstice.unity";
    public static void Prepare() {
        var rig=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Nicholas.fbx");
        var sm=rig.GetComponentInChildren<SkinnedMeshRenderer>();
        Debug.Log($"NORTH rig {sm.sharedMesh.vertexCount} size {sm.bounds} shapes {sm.sharedMesh.blendShapeCount}");
        foreach(var tr in sm.bones) Debug.Log("NORTH "+tr.name+" "+tr.position);
        for(int i=0; i<sm.sharedMesh.blendShapeCount; i++) Debug.Log("NORTH "+sm.sharedMesh.GetBlendShapeName(i));
        if(sm.bones.Length!=50 || sm.sharedMesh.blendShapeCount!=41) throw new System.Exception("Rig import incomplete");
        PlayerSettings.companyName="NorthlightPlay";
        PlayerSettings.productName="圣诞老人手忙脚乱";
        PlayerSettings.bundleVersion="0.1.63";
        var art=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Emblem.png");
        if(art!=null)PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{art},IconKind.Application);
        PlayerSettings.defaultScreenWidth=900;
        PlayerSettings.defaultScreenHeight=1600;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultIsNativeResolution=false;
        PlayerSettings.runInBackground=true;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.macRetinaSupport=true;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"games.northlight.santascramble");
        PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone,1);
        PlayerSettings.SplashScreen.show=false;
        QualitySettings.vSyncCount=0;
        if(!File.Exists(SceneName)){
            var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("圣诞老人手忙脚乱").AddComponent<Northlight.Stage>();
            EditorSceneManager.SaveScene(s,SceneName);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(SceneName,true)};
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Northlight/Build Mac")]
    public static void Mac() {
        Prepare();
        string dest=System.Environment.GetEnvironmentVariable("NORTH_BUILD")??"Build/圣诞老人手忙脚乱.app";
        Directory.CreateDirectory(Path.GetDirectoryName(dest));
        BuildReport report=BuildPipeline.BuildPlayer(new[]{SceneName},dest,BuildTarget.StandaloneOSX,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception(report.summary.result.ToString());
        string plist=Path.Combine(dest,"Contents/Info.plist");
        string args="-replace NSCameraUsageDescription -string \"开启动捕后，仅在本机识别你的表情、手势和上身动作，不展示或保存真人视频。按 C 可关闭。\" \""+plist+"\"";
        MacTool("/usr/bin/plutil",args);
        MacTool("/usr/bin/codesign","--force --deep --sign - \""+dest+"\"");
    }
    static void MacTool(string path,string args){
        using(var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path,args){UseShellExecute=false})){
            process.WaitForExit();
            if(process.ExitCode!=0)throw new System.Exception(path+" failed");
        }
    }
}
