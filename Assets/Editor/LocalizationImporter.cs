using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Localization;
using Unity.Localization.Editor;
using UnityEditor;
using UnityEngine;

namespace Wendogo.EditorTools
{
    /// <summary>
    /// Builds the game's string tables from the TSV files in <c>Assets/Localization/Source</c>
    /// (one file per table collection; columns: key, fr, en, comment). The TSV files are the source of truth:
    /// edit them, then run <b>Tools > Wendigo > Import Localization</b>. Keys missing from a file are removed
    /// from its collection.
    /// </summary>
    public static class LocalizationImporter
    {
        private const string Root = "Assets/Localization";
        private const string SourceFolder = Root + "/Source";
        private static readonly (string code, string name)[] Locales = { ("fr", "Français"), ("en", "English") };

        [MenuItem("Tools/Wendigo/Import Localization")]
        public static void ImportMenu() => Debug.Log(Import());

        /// <summary>Creates the settings if needed and imports every TSV. Returns a short report.</summary>
        public static string Import()
        {
            var settings = EnsureSettings();
            var report = new StringBuilder();
            foreach (var file in Directory.GetFiles(SourceFolder, "*.tsv").OrderBy(f => f))
                report.AppendLine(ImportFile(settings, file.Replace('\\', '/')));
            AssetDatabase.SaveAssets();
            return report.ToString().TrimEnd();
        }

        private static LocalizationSettings EnsureSettings()
        {
            var settings = LocalizationEditorSettings.ActiveSettings;
            if (settings == null)
            {
                string path = Root + "/LocalizationSettings.asset";
                settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(path);
                if (settings == null)
                {
                    Directory.CreateDirectory(Root);
                    settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                    AssetDatabase.CreateAsset(settings, path);
                }
                LocalizationEditorSettings.ActiveSettings = settings;
            }

            foreach (var (code, name) in Locales)
                if (settings.GetLocale(new LocaleIdentifier(code)) == null)
                    settings.AddLocale(new Locale(code, name));
            settings.ProjectLocale = settings.GetLocale(new LocaleIdentifier("fr"));

            // The player's choice (saved on every change) wins, then the device language, then French.
            if (!settings.StartupSelectors.OfType<PlayerPrefLocaleSelector>().Any())
                settings.StartupSelectors.Insert(0, new PlayerPrefLocaleSelector());
            if (!settings.StartupSelectors.OfType<SystemLocaleSelector>().Any())
                settings.StartupSelectors.Add(new SystemLocaleSelector());

            EditorUtility.SetDirty(settings);
            return settings;
        }

        private static string ImportFile(LocalizationSettings settings, string file)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            var rows = Parse(file);

            var collection = LocalizationEditorSettings.GetCollections().FirstOrDefault(c => c.TableCollectionName == name)
                ?? LocalizationEditorSettings.CreateCollection(Root, name);
            if (collection == null) return $"{name}: could not create the collection";

            var tables = new Dictionary<string, ResourceTable>();
            foreach (var (code, _) in Locales)
                tables[code] = collection.GetTable(new LocaleIdentifier(code))
                    ?? LocalizationEditorSettings.AddTable(collection, settings.GetLocale(new LocaleIdentifier(code)));

            var shared = collection.SharedData;
            int added = 0, updated = 0, removed = 0;
            var missing = rows.Where(r => r.Values.Any(v => v.Length == 0)).Select(r => r.Key).ToList();
            foreach (var row in rows)
            {
                if (shared.GetEntry(row.Key) == null) { LocalizationEditorSettings.CreateStringEntry(collection, row.Key); added++; }
                for (int i = 0; i < Locales.Length; i++)
                {
                    var table = tables[Locales[i].code];
                    string value = row.Values[i];
                    var entry = table.GetEntry<StringEntry>(row.Key);
                    if (entry == null) table.AddStringEntry(row.Key, value, false);
                    else if (entry.Value != value) { entry.Value = value; updated++; }
                }
            }

            var keep = new HashSet<string>(rows.Select(r => r.Key));
            foreach (var key in shared.Entries.Select(e => shared.GetKey(e.Id)).Where(k => !keep.Contains(k)).ToList())
            {
                long id = shared.GetId(key);
                foreach (var table in tables.Values) table.RemoveEntry(id);
                shared.RemoveKey(key);
                removed++;
            }

            EditorUtility.SetDirty(collection);
            EditorUtility.SetDirty(shared);
            foreach (var table in tables.Values) EditorUtility.SetDirty(table);
            return $"{name}: {rows.Count} keys ({added} added, {updated} values changed, {removed} removed)"
                + (missing.Count > 0 ? $" - MISSING A TRANSLATION: {string.Join(", ", missing)}" : "");
        }

        private readonly struct Row
        {
            public readonly string Key;
            public readonly string[] Values;
            public Row(string key, string[] values) { Key = key; Values = values; }
        }

        /// <summary>Reads key / fr / en columns. "\n" in a cell is a line break.</summary>
        private static List<Row> Parse(string file)
        {
            var rows = new List<Row>();
            var seen = new HashSet<string>();
            foreach (var raw in File.ReadAllLines(file, Encoding.UTF8).Skip(1))
            {
                if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#")) continue;
                var cells = raw.Split('\t');
                string key = cells[0].Trim();
                if (key.Length == 0) continue;
                if (!seen.Add(key)) throw new InvalidDataException($"{Path.GetFileName(file)}: duplicate key '{key}'");
                string fr = Cell(cells, 1), en = Cell(cells, 2);
                rows.Add(new Row(key, new[] { fr, en }));
            }
            return rows;
        }

        private static string Cell(string[] cells, int i) => i < cells.Length ? cells[i].Replace("\\n", "\n") : "";
    }
}
