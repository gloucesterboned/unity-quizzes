using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Editor utility to quickly create a new singleton script derived from MonoBehaviourSingleton<T>.
/// Appears under: Assets → Create → C# Singleton Script.
/// </summary>
public static class SingletonScriptCreator
{
    private const string DefaultTemplate =
        "using UnityEngine;\n" +
        "\n" +
        "public class #SCRIPTNAME# : MonoBehaviourSingleton<#SCRIPTNAME#>\n" +
        "{\n" +
        "    protected override void Awake()\n" +
        "    {\n" +
        "        base.Awake();\n" +
        "        // Initialization code here\n" +
        "    }\n" +
        "}\n";

    [MenuItem("Assets/Create/C# Singleton Script", false, 50)]
    public static void CreateSingletonScript()
    {
        string path = GetSelectedPath();

        // Prompt user for script name
        string scriptPath = EditorUtility.SaveFilePanelInProject(
            "Create Singleton Script",
            "NewSingleton",
            "cs",
            "Enter a name for the new singleton script.",
            path);

        if (string.IsNullOrEmpty(scriptPath))
            return;

        string finalScriptName = Path.GetFileNameWithoutExtension(scriptPath);
        string scriptContent = DefaultTemplate.Replace("#SCRIPTNAME#", finalScriptName);

        File.WriteAllText(scriptPath, scriptContent);
        AssetDatabase.Refresh();

        // Focus and select the new asset
        Object createdAsset = AssetDatabase.LoadAssetAtPath<Object>(scriptPath);
        if (createdAsset != null)
        {
            Selection.activeObject = createdAsset;
            EditorGUIUtility.PingObject(createdAsset);
        }

        EditorUtility.DisplayDialog("Singleton Script Created", $"Created {finalScriptName}.cs", "OK");
    }

    private static string GetSelectedPath()
    {
        string path = "Assets";
        foreach (Object obj in Selection.GetFiltered(typeof(Object), SelectionMode.Assets))
        {
            path = AssetDatabase.GetAssetPath(obj);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                path = Path.GetDirectoryName(path);
                break;
            }
        }
        return path;
    }
}
