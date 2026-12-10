using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Wendogo.EditorTools
{
    /// <summary>
    /// Makes the shipped UI follow every portrait screen: Tools/Wendigo/Responsive UI.
    /// Safe to run again: each step skips what is already done.
    /// </summary>
    public static class ResponsiveUI
    {
        /// <summary>The screen every layout was drawn for. Phones are taller than this; tablets are wider.</summary>
        public static readonly Vector2 DesignScreen = new(1080, 1920);

        private static readonly string[] Scenes = { "Assets/Scenes/Menu_Refonte.unity", "Assets/Scenes/Game Martin UI.unity" };

        [MenuItem("Tools/Wendigo/Responsive UI")]
        public static void RunFromMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            var log = new StringBuilder();
            // Scenes first: a scene instance that overrides its prefab's scaler is converted from its own values.
            foreach (var path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CanvasScaler>(true)).Count(s => Expand(s, log, path));
                foreach (var root in scene.GetRootGameObjects()) n += Fill(root.transform, log, path) + FillMenu(root.transform, log, path) + Letterbox(root.transform, log, path)
                    + PhoneWidthForms(root.transform, log, path) + Gallery(root.transform, log, path);
                if (n > 0) EditorSceneManager.SaveScene(scene);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                int n = root.GetComponentsInChildren<CanvasScaler>(true).Count(s => Expand(s, log, path));
                n += Fill(root.transform, log, path) + FillMenu(root.transform, log, path)
                    + PhoneWidthForms(root.transform, log, path) + Gallery(root.transform, log, path);
                if (root.name == "AudioSettings") n += SafeFrame(root.transform, "GearButton", log, path);
                if (n > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            EditorSceneManager.OpenScene(Scenes[1], OpenSceneMode.Single);
            return log.Length == 0 ? "Responsive UI: nothing to change." : log.ToString();
        }

        /// <summary>
        /// Width/height matching makes a canvas too tall for a wide screen (a tablet cuts the board off).
        /// Expand keeps the whole designed area on screen and gives the extra space to the anchors.
        /// The reference becomes the canvas size this scaler had on the design screen, so 9:16 and taller
        /// phones look exactly as before.
        /// </summary>
        private static bool Expand(CanvasScaler scaler, StringBuilder log, string where)
        {
            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return false;
            if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand && scaler.referenceResolution.y >= scaler.referenceResolution.x) return false;
            var before = $"{scaler.referenceResolution} {scaler.screenMatchMode} {scaler.matchWidthOrHeight}";
            var size = CanvasSizeOnDesignScreen(scaler);
            scaler.referenceResolution = new Vector2(Mathf.Round(size.x), Mathf.Round(size.y));
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0;
            if (PrefabUtility.IsPartOfPrefabInstance(scaler)) PrefabUtility.RecordPrefabInstancePropertyModifications(scaler);
            EditorUtility.SetDirty(scaler);
            log.AppendLine($"{where}: {Path(scaler.transform)} scaler {before} -> {scaler.referenceResolution} Expand");
            return true;
        }

        /// <summary>
        /// Wider or taller boards fill their extra space with the same art instead of stretching it
        /// (the team's drawings must keep their proportions on every screen).
        /// </summary>
        private static int Fill(Transform root, StringBuilder log, string where)
        {
            int n = 0;
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true).Where(c => c.name == "MainCanvas Game"))
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                var t = canvas.transform;

                // Forest: shown once at the design width, mirrored copies at the sides of a wider screen.
                var snow = t.Find("Environment/Background_Snow");
                if (snow != null && snow.TryGetComponent(out RawImage raw) && !snow.TryGetComponent(out Wendogo.MirrorFill _))
                {
                    var fill = Undo.AddComponent<Wendogo.MirrorFill>(snow.gameObject);
                    fill.DesignWidth = DesignSize((RectTransform)snow, scaler).x;
                    MirrorWrap(raw.texture, log);
                    log.AppendLine($"{where}: {Path(snow)} mirror-fills beyond {fill.DesignWidth:0} units");
                    n++;
                }

                // Board edge strips: repeated along a taller board instead of stretched.
                foreach (var name in new[] { "Border 1", "Border 2" })
                {
                    var border = t.Find("Player Board/Cards Board/" + name) as RectTransform;
                    if (border == null || !border.TryGetComponent(out Image image) || image.type == Image.Type.Tiled || image.sprite == null) continue;
                    var design = DesignSize(border, scaler);
                    float shownWidth = design.x * border.localScale.x;
                    border.localScale = new Vector3(1, border.localScale.y, border.localScale.z);
                    border.sizeDelta = new Vector2(shownWidth, border.sizeDelta.y);
                    image.type = Image.Type.Tiled;
                    // One tile = the strip exactly as it looked on the design screen.
                    image.pixelsPerUnitMultiplier = image.sprite.rect.height / image.sprite.pixelsPerUnit * canvas.referencePixelsPerUnit / design.y;
                    EditorUtility.SetDirty(border); EditorUtility.SetDirty(image);
                    log.AppendLine($"{where}: {Path(border)} tiled, {shownWidth:0.#} x {design.y:0.#} per tile");
                    n++;
                }

                // Camp: the other players keep their place relative to the screen width, so a wide screen spreads them.
                var environment = t.Find("Environment") as RectTransform;
                if (environment != null)
                {
                    float width = DesignSize(environment, scaler).x;
                    foreach (var name in new[] { "Player_2", "Player_3", "Player_4" })
                    {
                        var player = environment.Find(name) as RectTransform;
                        if (player == null || player.anchorMin.x != 0.5f || player.anchorMax.x != 0.5f || player.anchoredPosition.x == 0) continue;
                        float x = 0.5f + player.anchoredPosition.x / width;
                        player.anchorMin = new Vector2(x, player.anchorMin.y);
                        player.anchorMax = new Vector2(x, player.anchorMax.y);
                        player.anchoredPosition = new Vector2(0, player.anchoredPosition.y);
                        EditorUtility.SetDirty(player);
                        log.AppendLine($"{where}: {Path(player)} anchored at {x:0.###} of the width");
                        n++;
                    }
                }
            }
            return n;
        }

        /// <summary>Widest screen the scenery must cover, as width / height (1 = square, a foldable's inner screen).</summary>
        private const float WidestAspect = 1f;

        /// <summary>
        /// Menu scenery is a few drawings placed for a 9:16 screen. A wider screen gets mirrored copies of the outermost
        /// trees and mountains, placed entirely outside the 9:16 view, so phones look exactly as before.
        /// </summary>
        private static int FillMenu(Transform root, StringBuilder log, string where)
        {
            int n = 0;
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true).Where(c => c.name == "Menu UI"))
            {
                // Done once in the prefab; copies added to a scene instance would come on top of the prefab's.
                if (PrefabUtility.IsPartOfPrefabInstance(canvas))
                {
                    foreach (var old in canvas.GetComponentsInChildren<Transform>(true)
                                 .Where(t => t.name.Contains(" Fill ") && PrefabUtility.IsAddedGameObjectOverride(t.gameObject)).ToList())
                    {
                        Object.DestroyImmediate(old.gameObject);
                        n++;
                    }
                    continue;
                }
                var scaler = canvas.GetComponent<CanvasScaler>();
                float designHalf = scaler.referenceResolution.x / 2f;
                float targetHalf = scaler.referenceResolution.y * WidestAspect / 2f;
                foreach (var layer in new[] { "Background/Trees", "Background/Mountains" })
                {
                    var group = canvas.transform.Find(layer) as RectTransform;
                    if (group == null) continue;
                    n += ExtendLayer(group, designHalf, targetHalf, log, where);
                }
            }
            return n;
        }

        /// <summary>
        /// Continues every drawing of a scenery layer whose edge would show on a screen wider than 9:16: it is mirrored
        /// about that edge (the pixels on both sides of the join match, so no seam), again until the widest screen
        /// is covered. Edges inside the 9:16 view were placed by the artists and are left alone.
        /// </summary>
        private static int ExtendLayer(RectTransform group, float designHalf, float targetHalf, StringBuilder log, string where)
        {
            float gx = group.anchoredPosition.x, gs = group.localScale.x;
            float Width(RectTransform t) => t.rect.width * Mathf.Abs(t.localScale.x);
            float Centre(RectTransform t) => t.anchoredPosition.x + (0.5f - t.pivot.x) * Width(t) * Mathf.Sign(t.localScale.x);
            float Edge(RectTransform t, int side) => gx + gs * (Centre(t) + side * Width(t) / 2f); // canvas units

            int made = 0;
            if (group.Cast<Transform>().Any(t => t.name.Contains(" Fill "))) return 0; // already filled
            var originals = group.Cast<Transform>().OfType<RectTransform>()
                .Where(t => !t.name.EndsWith(" Shadow") && !t.name.Contains(" Fill ")).ToList();
            foreach (var original in originals)
            foreach (int side in new[] { -1, 1 })
            {
                if (side * Edge(original, side) <= designHalf) continue; // inside the phone view: the artists' choice
                var piece = original;
                var pieceShadow = group.Find(original.name + " Shadow") as RectTransform;
                for (int i = 1; side * Edge(piece, side) < targetHalf && i <= 4; i++)
                {
                    string name = $"{original.name} Fill {(side < 0 ? "L" : "R")}{i}";
                    piece = Mirror(piece, side, name);
                    if (pieceShadow != null) pieceShadow = Mirror(pieceShadow, side, name + " Shadow");
                    made++;
                }
            }
            if (made > 0) log.AppendLine($"{where}: {Path(group)} +{made} mirrored copies (phones show x -{designHalf:0}..{designHalf:0}, filled to +-{targetHalf:0})");
            return made;

            RectTransform Mirror(RectTransform source, int side, string name)
            {
                var copy = (RectTransform)Object.Instantiate(source, group, false);
                copy.name = name;
                var scale = source.localScale;
                copy.localScale = new Vector3(-scale.x, scale.y, scale.z);
                float centre = Centre(source) + side * Width(source);
                copy.anchoredPosition = new Vector2(centre - (0.5f - copy.pivot.x) * Width(copy) * Mathf.Sign(copy.localScale.x), source.anchoredPosition.y);
                copy.SetSiblingIndex(source.GetSiblingIndex()); // same depth as its source, just behind it
                Undo.RegisterCreatedObjectUndo(copy.gameObject, "Responsive fill");
                return copy;
            }
        }

        /// <summary>
        /// Lobby forms span 80% of the screen width. Their fields and buttons are pictures drawn keeping their
        /// proportions, so on a tablet the picture stays phone-sized while the text area grows past it.
        /// The forms keep their width on the design screen instead, centred.
        /// </summary>
        private static int PhoneWidthForms(Transform root, StringBuilder log, string where)
        {
            int n = 0;
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true).Where(c => c.name == "Menu UI"))
            {
                float designWidth = canvas.GetComponent<CanvasScaler>().referenceResolution.x;
                foreach (var panel in new[] { "Host/Create Session/Create S", "Host/Show Session Players List/Content",
                                              "Join/Join Session/Join S", "Join/Show Session Players List/Content" })
                {
                    if (canvas.transform.Find(panel) is not RectTransform form || Mathf.Approximately(form.anchorMin.x, form.anchorMax.x)) continue;
                    float width = (form.anchorMax.x - form.anchorMin.x) * designWidth + form.sizeDelta.x;
                    float centre = ((form.anchorMin.x + form.anchorMax.x) / 2f - 0.5f) * designWidth + form.anchoredPosition.x;
                    Undo.RecordObject(form, "Responsive form");
                    form.anchorMin = new Vector2(0.5f, form.anchorMin.y);
                    form.anchorMax = new Vector2(0.5f, form.anchorMax.y);
                    form.sizeDelta = new Vector2(width, form.sizeDelta.y);
                    form.anchoredPosition = new Vector2(centre, form.anchoredPosition.y);
                    log.AppendLine($"{where}: {Path(form)} fixed at {width:0} wide");
                    n++;
                }
            }
            return n;
        }

        /// <summary>
        /// Card gallery: on a 9:16 screen the cards were taller than their sections and covered the section titles.
        /// Each section's cards are now sized to fit between its title and its bottom edge (never above their
        /// drawn size) and centred row by row. The action section lost a card (Échange, cut from the GDD), so its
        /// second row is centred instead of keeping a hole.
        /// </summary>
        private static int Gallery(Transform root, StringBuilder log, string where)
        {
            const float cardHeight = 450f, rowGap = 30f, column = 337f, titleBand = 125f, bottomMargin = 60f; // the back button sits under the last section
            int n = 0;
            foreach (var view in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Cartes Visualisation"))
            {
                float designHeight = view.GetComponentInParent<CanvasScaler>(true).referenceResolution.y;
                // The back button covered the first resource card: smaller (the lobby draws it at 0.55x) and in the
                // margin left of the cards.
                if (view.Find("Back To Menu B") is RectTransform back && !Mathf.Approximately(back.localScale.x, 0.7f))
                {
                    Undo.RecordObject(back, "Responsive gallery");
                    back.localScale = new Vector3(0.7f, 0.7f, 1f);
                    back.anchoredPosition = new Vector2(20f + back.rect.width * 0.7f * back.pivot.x, back.anchoredPosition.y);
                    log.AppendLine($"{where}: {Path(back)} 0.7x at x {back.anchoredPosition.x:0}");
                    n++;
                }
                foreach (var section in view.Cast<Transform>().OfType<RectTransform>())
                {
                    var cards = section.Cast<Transform>().OfType<RectTransform>()
                        .Where(t => t.GetComponent<OpenCardUI>() != null && t.gameObject.activeSelf).ToList();
                    if (cards.Count == 0) continue;
                    var rows = cards.GroupBy(t => Mathf.Round(t.anchoredPosition.y / 50f)).OrderByDescending(g => g.Key)
                        .Select(g => g.OrderBy(t => t.anchoredPosition.x).ToList()).ToList();
                    float height = (section.anchorMax.y - section.anchorMin.y) * designHeight + section.sizeDelta.y;
                    float room = height - titleBand - bottomMargin;
                    float scale = Mathf.Min(1f, room / (rows.Count * cardHeight + (rows.Count - 1) * rowGap));
                    float step = (cardHeight + rowGap) * scale;
                    float centre = (-titleBand + bottomMargin) / 2f;
                    bool changed = false;
                    for (int r = 0; r < rows.Count; r++)
                    for (int i = 0; i < rows[r].Count; i++)
                    {
                        var card = rows[r][i];
                        var position = new Vector2((i - (rows[r].Count - 1) / 2f) * column, centre + ((rows.Count - 1) / 2f - r) * step);
                        if ((card.anchoredPosition - position).sqrMagnitude < 0.01f && Mathf.Approximately(card.localScale.x, scale)) continue;
                        Undo.RecordObject(card, "Responsive gallery");
                        card.localScale = new Vector3(scale, scale, 1f);
                        card.anchoredPosition = position;
                        changed = true;
                    }
                    if (!changed) continue;
                    log.AppendLine($"{where}: {Path(section)} {cards.Count} cards at {scale:0.00}x in rows of {string.Join("/", rows.Select(g => g.Count))}");
                    n++;
                }
            }
            return n;
        }

        /// <summary>The intro film keeps its shape: black bars instead of a stretched picture.</summary>
        private static int Letterbox(Transform root, StringBuilder log, string where)
        {
            int n = 0;
            foreach (var screen in root.GetComponentsInChildren<RawImage>(true).Where(r => r.name == "Screen" && r.texture != null))
            {
                if (screen.TryGetComponent(out AspectRatioFitter _)) continue;
                var parent = screen.transform.parent;
                if (parent.Find("Letterbox") == null)
                {
                    var bars = new GameObject("Letterbox", typeof(RectTransform), typeof(Image));
                    var rt = (RectTransform)bars.transform;
                    rt.SetParent(parent, false);
                    rt.SetSiblingIndex(screen.transform.GetSiblingIndex());
                    rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                    var image = bars.GetComponent<Image>();
                    image.color = Color.black;
                    image.raycastTarget = false;
                    bars.SetActive(screen.gameObject.activeSelf);
                }
                var fitter = Undo.AddComponent<AspectRatioFitter>(screen.gameObject);
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = (float)screen.texture.width / screen.texture.height;
                log.AppendLine($"{where}: {Path(screen.transform)} letterboxed at {fitter.aspectRatio:0.###}");
                n++;
            }
            return n;
        }

        /// <summary>Puts the named child inside a Safe Area frame, away from camera cutouts and rounded corners.</summary>
        private static int SafeFrame(Transform canvas, string child, StringBuilder log, string where)
        {
            var target = canvas.Find(child);
            if (target == null) return 0;
            var frame = canvas.Find("SafeArea");
            if (frame == null)
            {
                var go = new GameObject("SafeArea", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(canvas, false);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var safe = go.AddComponent<SafeArea>();
                safe.ReferenceOrientation = ScreenOrientation.Portrait;
                safe.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left | SafeArea.SafeAreaMode.Right;
                frame = rt;
            }
            if (target.parent == frame) return 0;
            int index = target.GetSiblingIndex();
            target.SetParent(frame, false);
            frame.SetSiblingIndex(index);
            log.AppendLine($"{where}: {Path(target)} kept inside the safe area");
            return 1;
        }

        /// <summary>Lets a texture repeat mirrored horizontally (for MirrorFill).</summary>
        private static void MirrorWrap(Texture texture, StringBuilder log)
        {
            var path = AssetDatabase.GetAssetPath(texture);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.wrapModeU == TextureWrapMode.Mirror) return;
            importer.wrapModeU = TextureWrapMode.Mirror;
            importer.SaveAndReimport();
            log.AppendLine($"{path}: horizontal wrap set to Mirror");
        }

        /// <summary>A rect's size on the design screen, from its anchors up to the root canvas.</summary>
        private static Vector2 DesignSize(RectTransform rt, CanvasScaler scaler)
        {
            if (rt.GetComponent<CanvasScaler>() == scaler || rt.parent == null) return scaler.referenceResolution;
            var parent = DesignSize((RectTransform)rt.parent, scaler);
            return Vector2.Scale(rt.anchorMax - rt.anchorMin, parent) + rt.sizeDelta;
        }

        /// <summary>The canvas size, in canvas units, that a scaler gives on the design screen (Unity's own formula).</summary>
        public static Vector2 CanvasSizeOnDesignScreen(CanvasScaler s)
        {
            var screen = DesignScreen;
            var r = s.referenceResolution;
            float scale = s.screenMatchMode switch
            {
                CanvasScaler.ScreenMatchMode.Expand => Mathf.Min(screen.x / r.x, screen.y / r.y),
                CanvasScaler.ScreenMatchMode.Shrink => Mathf.Max(screen.x / r.x, screen.y / r.y),
                _ => Mathf.Pow(2, Mathf.Lerp(Mathf.Log(screen.x / r.x, 2), Mathf.Log(screen.y / r.y, 2), s.matchWidthOrHeight)),
            };
            return screen / scale;
        }

        private static string Path(Transform t)
        {
            var names = new List<string>();
            for (; t != null; t = t.parent) names.Insert(0, t.name);
            return string.Join("/", names);
        }
    }
}
