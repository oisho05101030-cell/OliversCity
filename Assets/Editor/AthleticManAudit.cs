using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
public class AthleticManAudit
{
    [MenuItem("Tools/Audit Athletic Man")]
    public static void Run()
    {
        string path = "Assets/Characters/Athletic_man/Athletic_man.glb";
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var clips = assets.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
        string report = "===== UNITY GLB AUDIT =====\nGLB Found: " + (assets.Length > 0 ? "YES" : "NO") + "\nAnimation Clips: " + clips.Length + "\n" + string.Join("\n", clips.Select((c, i) => (i + 1) + ". " + c.name + " (" + c.length.ToString("F2") + "s)"));
        File.WriteAllText("AthleticManAudit.log", report);
        Debug.Log(report);
    }
}
