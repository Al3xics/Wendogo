using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Wendogo.EditorTools
{
    /// <summary>
    /// Gives every fixed label of the build scenes and their prefabs a <see cref="LocalizedText"/> with the key of its
    /// French text (see <see cref="Keys"/>), and builds the language and subtitle rows of the settings panel.
    /// Labels that code rewrites (names, counters, timers) are left alone. Safe to run again.
    /// </summary>
    public static class LocalizationLabels
    {
        // French text as typed in the scene → key in the UI table. A key ending in '*' matches any text starting with it.
        private static readonly Dictionary<string, string> Keys = new()
        {
            ["CARTES WENDOGO"] = "cards.wendigo", ["Cartes Actions"] = "cards.actions",
            ["Cartes Passives"] = "cards.passives", ["Cartes Ressources"] = "cards.resources",
            ["Creer"] = "menu.create", ["Rejoindre"] = "menu.join", ["Cartes"] = "menu.cards",
            ["Cinematique"] = "menu.cinematic", ["Copy"] = "menu.copy", ["Ready"] = "menu.ready",
            ["Start Game"] = "menu.start_game", ["Coller"] = "menu.paste", ["Retour au Menu"] = "menu.back",
            ["Kick"] = "menu.kick", ["Entrer son nom*"] = "menu.enter_name",
            ["Nom de la Session .*"] = "menu.session_name_placeholder",
            ["RÉGLAGES AUDIO"] = "settings.title", ["RÉGLAGES"] = "settings.title", ["Général"] = "settings.master",
            ["Musique"] = "settings.music", ["Effets"] = "settings.sfx", ["Voix"] = "settings.voice",
            ["Langue"] = "settings.language", ["Sous-titres"] = "settings.subtitles",
            ["Jouer Carte"] = "ui.play_card", ["Corbeille"] = "ui.trash", ["Attaque"] = "ui.attack",
            ["Leurre"] = "ui.decoy", ["PA"] = "ui.ap", ["Piochez une carte:"] = "ui.draw_card",
            ["RESET"] = "ui.reset", ["VALIDATE"] = "ui.validate",
            ["Mission accomplie !"] = "end.panel_mission_done", ["Massacre reussi !"] = "end.panel_massacre",
            ["Echec complet..."] = "end.panel_total_failure",
            ["Vous avez echoue a chasser les survivants..."] = "end.panel_failed_hunt",
        };

        private static readonly string[] Prefabs =
        {
            "Assets/Prefabs/Menu UI.prefab", "Assets/Prefabs/Show Cards UI.prefab",
            "Assets/Prefabs/UI Prefab/AudioSettings.prefab", "Assets/Prefabs/UI Prefab/DecksCanva.prefab",
            "Assets/Prefabs/UI Prefab/SelectResourcesCanvas.prefab", "Assets/Prefabs/UI Prefab/Session Player List Item.prefab",
            "Assets/Prefabs/UI Prefab/Win - Lose Panel.prefab",
        };

        private static readonly string[] Scenes = { "Assets/Scenes/Menu_Refonte.unity", "Assets/Scenes/Game Martin UI.unity" };

        [MenuItem("Tools/Wendigo/Localize Labels")]
        private static void Menu() => Debug.Log(Apply());

        public static string Apply()
        {
            var report = new StringBuilder();
            BuildSettingsRows(report);

            foreach (var path in Prefabs)
            {
                string full = path;
                if (!System.IO.File.Exists(full))
                    full = AssetDatabase.FindAssets("t:Prefab " + System.IO.Path.GetFileNameWithoutExtension(path))
                        .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.EndsWith(System.IO.Path.GetFileName(path)));
                if (full == null) { report.AppendLine("prefab not found: " + path); continue; }
                var root = PrefabUtility.LoadPrefabContents(full);
                int n = Tag(root.transform, report, full) + AssignGalleryKinds(root, report);
                if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, full);
                PrefabUtility.UnloadPrefabContents(root);
                report.AppendLine($"{full}: {n} labels");
            }

            foreach (var path in Scenes)
            {
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = false;
                if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); opened = true; }
                int n = 0;
                foreach (var go in scene.GetRootGameObjects())
                    n += Tag(go.transform, report, path, sceneOnly: true);
                n += AddCutsceneView(scene, report);
                if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
                if (opened) EditorSceneManager.CloseScene(scene, true);
                report.AppendLine($"{path}: {n} labels");
            }
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static int Tag(Transform root, StringBuilder report, string where, bool sceneOnly = false)
        {
            int n = 0;
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic is not TMP_Text && graphic is not Text) continue;
                // In a scene, prefab labels already carry their key; what is left are texts typed over a prefab instance.
                if (sceneOnly && PrefabUtility.IsPartOfPrefabInstance(graphic) && graphic.GetComponent<LocalizedText>() != null) continue;
                string text = (graphic is TMP_Text t ? t.text : ((Text)graphic).text)?.Trim();
                string key = KeyFor(text);
                if (key == null) continue;
                if (!graphic.TryGetComponent(out LocalizedText label)) label = graphic.gameObject.AddComponent<LocalizedText>();
                if (label.Key == key) continue;
                var so = new SerializedObject(label);
                so.FindProperty("table").stringValue = Loc.UI;
                so.FindProperty("key").stringValue = key;
                so.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }
            return n;
        }

        private static string KeyFor(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (Keys.TryGetValue(text, out var key)) return key;
            foreach (var pair in Keys)
                if (pair.Key.EndsWith("*") && text.StartsWith(pair.Key.TrimEnd('*'))) return pair.Value;
            return null;
        }

        // Each card of the menu gallery learns its kind (matched by its rules picture) so it can show English rules.
        private static int AssignGalleryKinds(GameObject root, StringBuilder report)
        {
            var cards = AssetDatabase.FindAssets("t:CardDataSO").Select(g => AssetDatabase.LoadAssetAtPath<CardDataSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(c => c != null && c.EffectVisual != null).ToList();
            int n = 0;
            foreach (var entry in root.GetComponentsInChildren<OpenCardUI>(true))
            {
                var picture = entry.RulesPicture != null ? entry.RulesPicture.texture : null;
                var card = cards.FirstOrDefault(c => c.EffectVisual == picture);
                if (card == null) { report.AppendLine("gallery card without a matching CardDataSO: " + entry.name); continue; }
                if (entry.AssignKind(card.Kind)) { EditorUtility.SetDirty(entry); n++; }
            }
            return n;
        }

        // The cutscene canvas gets its subtitles and Skip button.
        private static int AddCutsceneView(Scene scene, StringBuilder report)
        {
            var cinematic = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<global::Menu.PlayCinematic>(true)).FirstOrDefault();
            if (cinematic == null) return 0;
            var canvas = new SerializedObject(cinematic).FindProperty("videoCanvas").objectReferenceValue as GameObject;
            if (canvas == null || canvas.GetComponent<global::Menu.CutsceneView>() != null) return 0;
            canvas.AddComponent<global::Menu.CutsceneView>();
            report.AppendLine("cutscene subtitles added to " + canvas.name);
            return 1;
        }

        // Settings panel: a "Langue" row (Français / English) and a "Sous-titres" row (on / off) under the sliders.
        private static void BuildSettingsRows(StringBuilder report)
        {
            const string path = "Assets/Prefabs/UI Prefab/AudioSettings.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var panel = root.transform.Find("Panel") as RectTransform;
            var panelScript = root.GetComponent<AudioSettingsPanel>();
            if (panel == null || panelScript == null || panel.Find("LanguageRow") != null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }

            var template = panel.Find("VoiceRow") as RectTransform;
            var templateLabel = template.Find("Label").GetComponent<TMP_Text>();
            var buttonSprite = template.Find("Slider/Background").GetComponent<Image>().sprite;

            panel.sizeDelta = new Vector2(panel.sizeDelta.x, 820);

            var language = Row(panel, template, "LanguageRow", -600, "Langue");
            var fr = RowButton(language, "FrenchButton", 0.32f, 0.64f, "Français", "settings.french", templateLabel, buttonSprite);
            var en = RowButton(language, "EnglishButton", 0.68f, 1f, "English", "settings.english", templateLabel, buttonSprite);

            var subtitles = Row(panel, template, "SubtitlesRow", -705, "Sous-titres");
            var sub = RowButton(subtitles, "SubtitlesButton", 0.32f, 0.64f, "Activés", null, templateLabel, buttonSprite);

            var so = new SerializedObject(panelScript);
            so.FindProperty("frenchButton").objectReferenceValue = fr;
            so.FindProperty("englishButton").objectReferenceValue = en;
            so.FindProperty("subtitlesButton").objectReferenceValue = sub;
            so.FindProperty("subtitlesValue").objectReferenceValue = sub.GetComponentInChildren<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var title = panel.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null) title.text = "RÉGLAGES";

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            report.AppendLine("settings: language and subtitle rows added");
        }

        private static RectTransform Row(RectTransform panel, RectTransform template, string name, float y, string label)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(panel, false);
            rt.anchorMin = template.anchorMin;
            rt.anchorMax = template.anchorMax;
            rt.pivot = template.pivot;
            rt.sizeDelta = template.sizeDelta;
            rt.anchoredPosition = new Vector2(template.anchoredPosition.x, y);
            var copy = Object.Instantiate(template.Find("Label").gameObject, rt, false);
            copy.name = "Label";
            copy.GetComponent<TMP_Text>().text = label;
            return rt;
        }

        private static Button RowButton(RectTransform row, string name, float from, float to, string text, string key,
            TMP_Text style, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(row, false);
            rt.anchorMin = new Vector2(from, 0.12f);
            rt.anchorMax = new Vector2(to, 0.88f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            var labelGo = new GameObject("Text", typeof(RectTransform));
            var lrt = (RectTransform)labelGo.transform;
            lrt.SetParent(rt, false);
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.font = style.font;
            tmp.fontSharedMaterial = style.fontSharedMaterial;
            tmp.text = text;
            tmp.fontSize = 34;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 20;
            tmp.fontSizeMax = 34;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            if (key != null)
            {
                var label = labelGo.AddComponent<LocalizedText>();
                var so = new SerializedObject(label);
                so.FindProperty("table").stringValue = Loc.UI;
                so.FindProperty("key").stringValue = key;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return button;
        }
    }
}
