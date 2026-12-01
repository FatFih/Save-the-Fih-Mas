using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

[InitializeOnLoad]
public static class GitAutoSync
{
    static GitAutoSync()
    {
        EditorApplication.quitting += () => Push("Auto-sync on close");
    }

    [MenuItem("Tools/Git/Pull (get latest)")]
    static void Pull()
    {
        Run("pull --rebase --autostash");
        AssetDatabase.Refresh();
    }

    [MenuItem("Tools/Git/Save and Push")]
    static void PushNow()
    {
        AssetDatabase.SaveAssets();
        Push("Manual sync");
    }

    static void Push(string reason)
    {
        // Save all assets before pushing
        string msg = $"{reason} {System.DateTime.Now:yyyy-MM-dd HH:mm}";
        Run("add -A");
        Run($"commit -m \"{msg}\"");
        Run("push");
    }

    static void Run(string args)
    {
        var psi = new ProcessStartInfo("git", args)
        {
            WorkingDirectory = Directory.GetParent(Application.dataPath).FullName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var p = Process.Start(psi);
        string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        Debug.Log($"git {args}\n{output}");
    }
}
