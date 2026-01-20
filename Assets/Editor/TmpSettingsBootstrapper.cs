#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Editor
{
    [InitializeOnLoad]
    public static class TmpSettingsBootstrapper
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string SettingsAssetPath = "Assets/Resources/TMP Settings.asset";
        private const string FontAssetPath = "Assets/Resources/LegacyRuntime SDF.asset";
        private const string MissingShadersLogKey = "TmpSettingsBootstrapper.MissingShadersLogged";
        private const string MissingFontLogKey = "TmpSettingsBootstrapper.MissingFontLogged";
        private const string MissingEssentialsLogKey = "TmpSettingsBootstrapper.MissingEssentialsLogged";
        private const string ImportRequestedKey = "TmpSettingsBootstrapper.ImportRequested";

        static TmpSettingsBootstrapper()
        {
            EditorApplication.delayCall += EnsureTmpSettings;
        }

        private static void EnsureTmpSettings()
        {
            TMP_Settings settings = LoadSettingsInResources();

            if (TryImportTmpEssentialsIfNeeded(settings))
            {
                return;
            }

            if (settings == null)
            {
                settings = CreateSettingsAsset();
            }

            if (settings == null || HasDefaultFontAsset(settings))
            {
                return;
            }

            TMP_FontAsset fontAsset = LoadOrCreateFontAsset();
            if (fontAsset == null)
            {
                return;
            }

            SetDefaultFontAsset(settings, fontAsset);
        }

        private static TMP_Settings LoadSettingsInResources()
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_Settings");
            TMP_Settings fallback = null;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains("/Resources/") || Path.GetFileName(path) != "TMP Settings.asset")
                {
                    continue;
                }

                TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(path);
                if (settings == null)
                {
                    continue;
                }

                if (HasDefaultFontAsset(settings))
                {
                    return settings;
                }

                if (fallback == null)
                {
                    fallback = settings;
                }
            }

            return fallback;
        }

        private static TMP_Settings CreateSettingsAsset()
        {
            EnsureResourcesFolder();

            TMP_Settings settings = ScriptableObject.CreateInstance<TMP_Settings>();
            SerializedObject serialized = new SerializedObject(settings);
            serialized.FindProperty("assetVersion").stringValue = "2";
            serialized.FindProperty("m_defaultFontAssetPath").stringValue = "Resources";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(settings, SettingsAssetPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        private static void SetDefaultFontAsset(TMP_Settings settings, TMP_FontAsset fontAsset)
        {
            SerializedObject serialized = new SerializedObject(settings);
            serialized.FindProperty("m_defaultFontAsset").objectReferenceValue = fontAsset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        private static bool HasDefaultFontAsset(TMP_Settings settings)
        {
            SerializedObject serialized = new SerializedObject(settings);
            serialized.UpdateIfRequiredOrScript();
            SerializedProperty fontProperty = serialized.FindProperty("m_defaultFontAsset");
            return fontProperty != null && fontProperty.objectReferenceValue != null;
        }

        private static TMP_FontAsset LoadOrCreateFontAsset()
        {
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (fontAsset != null)
            {
                return fontAsset;
            }

            TMP_FontAsset existing = FindProjectFontAsset();
            if (existing != null)
            {
                return existing;
            }

            if (!HasRequiredTmpShaders())
            {
                LogOnce(MissingShadersLogKey, "TMP settings bootstrap skipped: TMP shaders are missing. Import TMP Essential Resources via Window > TextMeshPro > Import TMP Essential Resources.");
                return null;
            }

            string fontPath = FindOSFontPath();
            if (string.IsNullOrEmpty(fontPath))
            {
                LogOnce(MissingFontLogKey, "TMP settings bootstrap failed: no usable OS font was found to build a TMP font asset.");
                return null;
            }

            fontAsset = TMP_FontAsset.CreateFontAsset(fontPath, 0, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            if (fontAsset == null)
            {
                Debug.LogError($"TMP settings bootstrap failed: could not create TMP_FontAsset from {fontPath}.");
                return null;
            }

            EnsureResourcesFolder();
            fontAsset.name = Path.GetFileNameWithoutExtension(FontAssetPath);
            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        private static TMP_FontAsset FindProjectFontAsset()
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (fontAsset != null)
                {
                    return fontAsset;
                }
            }

            return null;
        }

        private static string FindOSFontPath()
        {
            string[] fontPaths = GetOSFontPaths();
            if (fontPaths == null || fontPaths.Length == 0)
            {
                return FindFallbackFontPath();
            }

            string preferred = FindPreferredFontPath(fontPaths);
            if (!string.IsNullOrEmpty(preferred))
            {
                return preferred;
            }

            for (int i = 0; i < fontPaths.Length; i++)
            {
                string path = fontPaths[i];
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                string extension = Path.GetExtension(path).ToLowerInvariant();
                if ((extension == ".ttf" || extension == ".otf") && File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        private static string[] GetOSFontPaths()
        {
            MethodInfo method = typeof(Font).GetMethod("GetPathsToOSFonts", BindingFlags.Public | BindingFlags.Static);
            if (method == null)
            {
                return null;
            }

            return method.Invoke(null, null) as string[];
        }

        private static string FindPreferredFontPath(string[] fontPaths)
        {
            string[] preferredNames =
            {
                "arial",
                "helvetica",
                "liberationsans",
                "dejavusans"
            };

            foreach (string path in fontPaths)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    continue;
                }

                string fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                for (int i = 0; i < preferredNames.Length; i++)
                {
                    if (fileName.Contains(preferredNames[i]))
                    {
                        return path;
                    }
                }
            }

            return null;
        }

        private static string FindFallbackFontPath()
        {
            string[] fallback =
            {
                "/System/Library/Fonts/Supplemental/Arial.ttf",
                "/System/Library/Fonts/Helvetica.ttc",
                "/Library/Fonts/Arial.ttf",
                "C:\\\\Windows\\\\Fonts\\\\arial.ttf",
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"
            };

            foreach (string path in fallback)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        private static bool TryImportTmpEssentialsIfNeeded(TMP_Settings settings)
        {
            if (HasRequiredTmpShaders() && settings != null && HasDefaultFontAsset(settings))
            {
                return false;
            }

            if (SessionState.GetBool(ImportRequestedKey, false))
            {
                return false;
            }

            string packagePath = FindTmpEssentialsPackagePath();
            if (string.IsNullOrEmpty(packagePath))
            {
                LogOnce(MissingEssentialsLogKey, "TMP essentials package not found in PackageCache. Import TMP Essential Resources manually via Window > TextMeshPro > Import TMP Essential Resources.");
                return false;
            }

            SessionState.SetBool(ImportRequestedKey, true);
            AssetDatabase.ImportPackage(packagePath, false);
            return true;
        }

        private static string FindTmpEssentialsPackagePath()
        {
            const string packageCacheRoot = "Library/PackageCache";
            if (!Directory.Exists(packageCacheRoot))
            {
                return null;
            }

            string[] uguiPackages = Directory.GetDirectories(packageCacheRoot, "com.unity.ugui@*");
            for (int i = 0; i < uguiPackages.Length; i++)
            {
                string candidate = Path.Combine(uguiPackages[i], "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static bool HasRequiredTmpShaders()
        {
            return Shader.Find("TextMeshPro/Mobile/Distance Field") != null;
        }

        private static void LogOnce(string key, string message)
        {
            if (SessionState.GetBool(key, false))
            {
                return;
            }

            SessionState.SetBool(key, true);
            Debug.LogWarning(message);
        }

        private static void EnsureResourcesFolder()
        {
            if (!AssetDatabase.IsValidFolder(ResourcesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
        }
    }
}
#endif
