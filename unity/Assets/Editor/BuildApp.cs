using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectAwesome.Editor
{
    /// <summary>
    /// Makes the app that starts with a double-click. Everything in it is created from code, so the scene it needs is
    /// an empty one, made for the build and then removed.
    /// </summary>
    public static class BuildApp
    {
        private const string Scene = "Assets/EmptySceneForBuild.unity";

        [MenuItem("Project Awesome/Build the app")]
        public static void Build()
        {
            string[] args = Environment.GetCommandLineArgs();
            int given = Array.IndexOf(args, "-buildTo");
            string to = given >= 0 && given + 1 < args.Length ? args[given + 1] : Path.GetFullPath("Build/ProjectAwesome.exe");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool built = false;
            try
            {
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Scene);
                var report = BuildPipeline.BuildPlayer(new[] { Scene }, to, BuildTarget.StandaloneWindows64, BuildOptions.None);
                Debug.Log($"Build {report.summary.result}: {to}");
                built = report.summary.result == BuildResult.Succeeded;
            }
            finally { AssetDatabase.DeleteAsset(Scene); }
            // Last, because nothing after it is run.
            if (Application.isBatchMode) EditorApplication.Exit(built ? 0 : 1);
        }
    }
}
