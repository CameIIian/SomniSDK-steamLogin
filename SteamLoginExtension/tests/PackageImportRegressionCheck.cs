using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Install only into a verification project. Exercise Unity's real package reader
// and the same tree constructor used by its interactive import dialog.
public static class PackageImportRegressionCheck
{
    private static readonly BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static string packagePath;
    private static double started;
    private static double installStarted;
    private const string PendingInstall = "SomniumSteamLogin.ImportRegression.Pending";

    [InitializeOnLoadMethod]
    private static void AfterDomainReload()
    {
        if (SessionState.GetBool(PendingInstall, false))
        {
            installStarted = EditorApplication.timeSinceStartup;
            EditorApplication.update += CheckInstallation;
        }
    }

    public static void Run()
    {
        try
        {
            packagePath = Environment.GetEnvironmentVariable("SOMNIUM_PACKAGE_CHECK_PATH");
            if (string.IsNullOrEmpty(packagePath)) throw new Exception("SOMNIUM_PACKAGE_CHECK_PATH is required");
            var reference = Environment.GetEnvironmentVariable("SOMNIUM_PACKAGE_REFERENCE_PATH");
            if (!string.IsNullOrEmpty(reference))
            {
                AssetDatabase.ExportPackage("Assets/SomniumSteamLogin", reference, ExportPackageOptions.Recurse);
                Debug.Log("PACKAGE_CHECK: Unity reference export created");
            }
            started = EditorApplication.timeSinceStartup;
            EditorApplication.update += CheckDialog;
            AssetDatabase.ImportPackage(packagePath, true);
        }
        catch (Exception error) { Finish(error); }
    }

    private static void CheckDialog()
    {
        try
        {
            var editor = typeof(EditorWindow).Assembly;
            var windowType = editor.GetType("UnityEditor.PackageImport", true);
            var windows = Resources.FindObjectsOfTypeAll(windowType)
                .Where(window => (string)windowType.GetField("m_PackageName", Members).GetValue(window) == Path.GetFileNameWithoutExtension(packagePath)).ToArray();
            if (windows.Length == 0)
            {
                if (EditorApplication.timeSinceStartup - started > 30) throw new Exception("Native package reader did not create an import dialog");
                return;
            }
            EditorApplication.update -= CheckDialog;
            var window = windows[0];
            var items = (Array)windowType.GetProperty("packageItems", Members).GetValue(window);
            Debug.Log("PACKAGE_CHECK: Native import item count = " + items.Length);
            foreach (var item in items)
            {
                var type = item.GetType();
                Debug.Log("PACKAGE_CHECK: " + type.GetField("destinationAssetPath", Members).GetValue(item) +
                    " folder=" + type.GetField("isFolder", Members).GetValue(item));
            }
            var treeType = editor.GetType("UnityEditor.PackageImportTreeView", true);
            var constructor = treeType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Single(candidate => candidate.GetParameters().Length == 3);
            var treeState = Activator.CreateInstance(constructor.GetParameters()[1].ParameterType);
            var tree = constructor.Invoke(new object[] { window, treeState, new Rect(0, 0, 600, 400) });
            if (items.Length == 0) throw new Exception("Package has no importable assets");
            // Exercise the All / None operations that recompute folder state as well.
            var stateType = treeType.GetNestedType("EnabledState", Members);
            foreach (var state in new[] { "None", "All" })
                treeType.GetMethod("SetAllEnabled", Members).Invoke(tree, new[] { Enum.Parse(stateType, state) });
            Debug.Log("PACKAGE_CHECK: Interactive import tree and selection state PASS");
            ((EditorWindow)window).Close();
            if (Environment.GetEnvironmentVariable("SOMNIUM_PACKAGE_CHECK_INSTALL") == "1")
            {
                Debug.Log("PACKAGE_CHECK: Installing package into SDK copy");
                SessionState.SetBool(PendingInstall, true);
                installStarted = EditorApplication.timeSinceStartup;
                EditorApplication.update += CheckInstallation;
                AssetDatabase.ImportPackage(packagePath, false);
            }
            else EditorApplication.Exit(0);
        }
        catch (Exception error) { Finish(error); }
    }

    private static void Finish(Exception error)
    {
        EditorApplication.update -= CheckDialog;
        EditorApplication.update -= CheckInstallation;
        SessionState.SetBool(PendingInstall, false);
        while (error is TargetInvocationException && error.InnerException != null) error = error.InnerException;
        Debug.LogError("PACKAGE_CHECK: FAIL " + error.GetType().Name + " " + error.Message + "\n" + error.StackTrace);
        EditorApplication.Exit(1);
    }

    private static void CheckInstallation()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (EditorApplication.timeSinceStartup - installStarted < 3) return;
        try
        {
            var extension = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == "SomniumSteamLogin.Editor");
            if (extension == null)
            {
                if (EditorApplication.timeSinceStartup - installStarted > 90) throw new Exception("Imported editor assembly was not compiled and loaded");
                return;
            }
            foreach (var path in new[] {
                "Editor/BridgeProtocol.cs", "Editor/WindowsPipeSecurity.cs", "Editor/SomniumSteamLoginWindow.cs",
                "Editor/SomniumSteamLogin.Editor.asmdef", "Editor/Payload/SomniumSteamLogin.Helper.exe.bytes",
                "Editor/Payload/Microsoft.Web.WebView2.Core.dll.bytes", "Editor/Payload/Microsoft.Web.WebView2.WinForms.dll.bytes",
                "Editor/Payload/WebView2Loader.dll.bytes", "LICENSE.txt", "WebView2-LICENSE.txt", "THIRD_PARTY_NOTICES.txt",
                "PUBLICATION_REVIEW.ja.txt", "README.ja.txt" })
                if (!File.Exists("Assets/SomniumSteamLogin/" + path)) throw new Exception("Import omitted " + path);
            var window = extension.GetType("SomniumSteamLogin.SomniumSteamLoginWindow", true);
            var menu = window.GetMethod("Open", Members).GetCustomAttributes(typeof(MenuItem), false).Cast<MenuItem>();
            if (!menu.Any(item => item.menuItem == "Somnium SDK/Steam Login")) throw new Exception("Steam Login menu registration is missing");
            Debug.Log("PACKAGE_CHECK: Actual import, all 13 assets, compiled assembly and Steam Login menu PASS");
            EditorApplication.update -= CheckInstallation;
            SessionState.SetBool(PendingInstall, false);
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Finish(error); }
    }
}
