using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.XR.OpenXR;
// XRBuildHelper preloads OpenXR settings even without a desktop loader. Those settings contain Android-only
// feature types. The Linux keyboard preview must not load them; the Android build keeps its XR configuration.
public sealed class DesktopBuildCleanup : IPreprocessBuildWithReport {
 public int callbackOrder=>10000;
 public void OnPreprocessBuild(BuildReport report){if(report.summary.platform==BuildTarget.StandaloneLinux64)PlayerSettings.SetPreloadedAssets(PlayerSettings.GetPreloadedAssets().Where(a=>!(a is OpenXRSettings)).ToArray());}
}
