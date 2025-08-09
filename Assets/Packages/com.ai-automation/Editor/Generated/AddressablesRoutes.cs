#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Addressables
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine.AddressableAssets;

namespace AI.Automation.Routes
{
    public static class AddressablesRoutes
    {
        // Ensures Addressables settings asset exists.
        // POST /addr_ensure_settings {}
        [AiRoute("addr_ensure_settings")]
        public static object EnsureSettings(Dictionary<string, object> body)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
            {
                string root = "Assets/AddressableAssetsData";
                Directory.CreateDirectory(root);
                settings = AddressableAssetSettings.Create(root, "AddressableAssetSettings", true, true);
                AddressableAssetSettingsDefaultObject.Settings = settings;
                AssetDatabase.SaveAssets();
            }
            return new { created = true, settingsPath = AssetDatabase.GetAssetPath(AddressableAssetSettingsDefaultObject.Settings) };
        }

        // Creates (or returns) a group by name.
        // POST /addr_create_group {"groupName":"Characters"}
        [AiRoute("addr_create_group")]
        public static object CreateGroup(Dictionary<string, object> body)
        {
            string groupName = body.TryGetValue("groupName", out var g) ? (string)g : "Default Local Group";

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) EnsureSettings(null);

            settings = AddressableAssetSettingsDefaultObject.Settings;
            var group = settings.FindGroup(groupName);
            if (group == null)
            {
                group = settings.CreateGroup(groupName, false, false, true, null);
                EditorUtility.SetDirty(group);
            }
            AssetDatabase.SaveAssets();
            return new { group = groupName };
        }

        // Adds entries for the given asset paths into the target group (creates if missing).
        // POST /addr_add_entries {"groupName":"Characters","assetPaths":["Assets/_Game/Prefabs/Player.prefab"]}
        [AiRoute("addr_add_entries")]
        public static object AddEntries(Dictionary<string, object> body)
        {
            string groupName = body.TryGetValue("groupName", out var g) ? (string)g : "Default Local Group";
            var paths = body.TryGetValue("assetPaths", out var p) ? (p as IEnumerable<object>)?.Cast<string>().ToArray() : null;
            if (paths == null || paths.Length == 0)
                throw new System.Exception("addr_add_entries requires non-empty assetPaths[]");

            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) EnsureSettings(null);
            settings = AddressableAssetSettingsDefaultObject.Settings;

            var group = settings.FindGroup(groupName) ?? settings.CreateGroup(groupName, false, false, true, null);

            var added = new List<string>();
            foreach (var path in paths)
            {
                var guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid))
                {
                    Debug.LogWarning($"[addr_add_entries] No GUID for path: {path}");
                    continue;
                }
                var entry = settings.FindAssetEntry(guid);
                if (entry == null)
                {
                    entry = settings.CreateOrMoveEntry(guid, group, false, false);
                    entry.address = Path.GetFileNameWithoutExtension(path);
                }
                else if (entry.parentGroup != group)
                {
                    settings.MoveEntry(entry, group);
                }
                added.Add(path);
            }

            EditorUtility.SetDirty(group);
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, null, true);
            AssetDatabase.SaveAssets();

            return new { group = groupName, added = added };
        }

        // Builds Addressables content.
        // POST /addr_build_content {}
        [AiRoute("addr_build_content")]
        public static object BuildContent(Dictionary<string, object> body)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) EnsureSettings(null);

            // BuildPlayerContent is void, so just call it
            AddressableAssetSettings.BuildPlayerContent();

            AssetDatabase.SaveAssets();

            // Use settings.DataBuilder and settings.RemoteCatalogBuildPath for output info if needed
            string outputPath = settings?.RemoteCatalogBuildPath?.GetValue(settings);
            // PlayerBuildPath is not directly available; leave as null or provide alternative if needed
            string playerBuildPath = null;

            // No error info available from BuildPlayerContent (void), so always success
            return new
            {
                success = true,
                error = (string)null,
                outputPath = outputPath,
                playerBuildPath = playerBuildPath
            };
        }
    }
}
#endif
