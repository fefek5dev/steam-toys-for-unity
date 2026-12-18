using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace SteamToys.Editor.InventorySystem
{
    /// <summary>
    /// The settings of the inventory tools, edited in Project Settings > Steam Toys > Inventory. Kept in ProjectSettings,
    /// so the whole team shares them and they stay out of builds.
    /// </summary>
    [FilePath("ProjectSettings/SteamInventorySettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public class InventorySettings : ScriptableSingleton<InventorySettings>
    {
        public const string DEFAULT_ICONS_FOLDER = "Assets/Resources/Steam/Items/Icons";

        private const string SETTINGS_PATH = "Project/Steam Toys/Inventory";
        private const string ASSETS = "Assets";

        [SerializeField] private string _iconsFolder = DEFAULT_ICONS_FOLDER;

        /// <summary>The folder <see cref="ItemIconDownloader"/> keeps the icons in, e.g. <c>Assets/Sprites/Icons</c>.</summary>
        public static string IconsFolder => NormalizeFolder(instance._iconsFolder) ?? DEFAULT_ICONS_FOLDER;

        /// <summary>
        /// Sets <see cref="IconsFolder"/> and saves it, the default when <paramref name="folder"/> is empty. False, with
        /// nothing changed, when it is not a folder inside Assets.
        /// </summary>
        public static bool TrySetIconsFolder(string folder)
        {
            var normalized = string.IsNullOrWhiteSpace(folder) ? DEFAULT_ICONS_FOLDER : NormalizeFolder(folder);

            if (normalized == null)
                return false;

            // An existing folder in its own casing, since paths of icons are compared with it.
            if (AssetDatabase.IsValidFolder(normalized))
                normalized = AssetDatabase.GUIDToAssetPath(AssetDatabase.AssetPathToGUID(normalized));

            instance._iconsFolder = normalized;
            instance.Save(true);

            return true;
        }

        /// <summary>
        /// <paramref name="folder"/> with forward slashes and none at the end, or null when it is not inside Assets.
        /// Assets itself is not allowed: every new texture of the project would be imported as an icon.
        /// </summary>
        public static string NormalizeFolder(string folder)
        {
            var segments = (folder ?? string.Empty).Trim().Replace('\\', '/').TrimEnd('/').Split('/');
            var invalid = Path.GetInvalidFileNameChars();

            if (segments.Length < 2 || !segments[0].Equals(ASSETS, StringComparison.OrdinalIgnoreCase) ||
                segments.Any(segment => string.IsNullOrWhiteSpace(segment) || segment is "." or ".." ||
                                        segment.IndexOfAny(invalid) >= 0))
                return null;

            segments[0] = ASSETS;

            return string.Join("/", segments);
        }

        [SettingsProvider]
        private static SettingsProvider CreateSettingsProvider() =>
            new(SETTINGS_PATH, SettingsScope.Project, new[] { "steam", "inventory", "icon", "folder", "download" }) {
                activateHandler = (_, root) => {
                    var content = new VisualElement {
                        style = { paddingLeft = 10, paddingRight = 10, paddingTop = 2 }
                    };

                    content.Add(new Label("Inventory") {
                        style = { fontSize = 19, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 10 }
                    });

                    content.Add(new HelpBox(
                        "Download Icons keeps the icons in this folder, in folders following each URL. Use a folder of " +
                        "its own: new textures in it are imported as sprites. Outside Resources, builds include only " +
                        "the icons something references. Changing it does not move icons already downloaded.",
                        HelpBoxMessageType.Info) { style = { marginBottom = 6 } });

                    var field = new TextField("Icons Folder") {
                        value = IconsFolder,
                        isDelayed = true,
                        tooltip = $"A folder inside Assets. Empty for {DEFAULT_ICONS_FOLDER}."
                    };

                    var error = new HelpBox("The folder has to be inside Assets, e.g. Assets/Sprites/SteamItemIcons.",
                        HelpBoxMessageType.Error) { style = { display = DisplayStyle.None } };

                    field.AddToClassList(BaseField<string>.alignedFieldUssClassName);
                    field.RegisterValueChangedCallback(change => SetFolder(change.newValue));
                    field.Add(new Button(Browse) { text = "Browse..." });

                    content.Add(field);
                    content.Add(error);
                    root.Add(content);

                    void Browse()
                    {
                        var start = AssetDatabase.IsValidFolder(IconsFolder) ? IconsFolder : ASSETS;
                        var picked = EditorUtility.OpenFolderPanel("Icons Folder", start, string.Empty);

                        // A folder outside the project has no relative path, and is shown as an error.
                        if (!string.IsNullOrEmpty(picked))
                            SetFolder(FileUtil.GetProjectRelativePath(picked) is { Length: > 0 } path ? path : picked);
                    }

                    void SetFolder(string folder)
                    {
                        var valid = TrySetIconsFolder(folder);

                        field.SetValueWithoutNotify(valid ? IconsFolder : folder);
                        error.style.display = valid ? DisplayStyle.None : DisplayStyle.Flex;
                    }
                }
            };
    }
}
