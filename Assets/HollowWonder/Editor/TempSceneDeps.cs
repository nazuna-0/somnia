using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class TempSceneDeps
{
    public static void Run()
    {
        string scene = "Assets/Scenes/SCENE1.unity";
        string[] deps = AssetDatabase.GetDependencies(scene, true);
        Directory.CreateDirectory("_backup");
        File.WriteAllLines("_backup/scene1_deps.txt", deps.OrderBy(d => d));
        Debug.Log("SCENE1_DEPS " + deps.Length);
    }
}
