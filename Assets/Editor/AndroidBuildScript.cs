using UnityEditor;

public static class AndroidBuildScript
{
    [MenuItem("Build/Android APK (Legacy Entrypoint)")]
    public static void BuildAndroidAPK()
    {
        BuildScript.BuildAndroidAPK();
    }
}
