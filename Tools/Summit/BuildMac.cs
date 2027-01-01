using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

var root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
if(Path.GetFileName(root)!="Mountain_B_MapPrototype")return "Different project";
if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||BuildPipeline.isBuildingPlayer)return "Editor busy";
if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneOSX||!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneOSX))return "Current target is not installed macOS";
for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)return "Unsaved scene";
var files=new[]{SummitGuide.Court,SummitGuide.Village};
foreach(string file in files)if(!File.Exists(file))return "Missing "+file;
var output="Builds/Summit-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
if(Directory.Exists(output)||File.Exists(output))return "Occupied output";
Directory.CreateDirectory(output);
var path=output+"/Mountain Summit.app";
var report=output+"/Build.log";
File.WriteAllText(report,"Scoped scene selection\n"+string.Join("\n",files)+"\nOutput "+path+"\n");
EditorApplication.delayCall+=()=>{
    try{
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||BuildPipeline.isBuildingPlayer)throw new Exception("Busy");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Dirty");
        var settings=new BuildPlayerOptions {scenes=files,locationPathName=path,target=BuildTarget.StandaloneOSX,options=BuildOptions.None};
        var result=BuildPipeline.BuildPlayer(settings);
        foreach(var s in result.steps)foreach(var msg in s.messages)if(msg.type==LogType.Error||msg.type==LogType.Warning||msg.type==LogType.Exception)
            File.AppendAllText(report,msg.type+" "+msg.content+"\n");
        var sum=result.summary;
        File.AppendAllText(report,"Result "+sum.result+" errors "+sum.totalErrors+" warnings "+sum.totalWarnings+" bytes "+sum.totalSize+" duration "+sum.totalTime.TotalSeconds+"\n");
    }catch(Exception e){File.AppendAllText(report,"Exception "+e+"\n");}
};
return output;

