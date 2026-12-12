using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
int W = __W__, H = __H__;
var asm = typeof(EditorWindow).Assembly;
var gameViewType = asm.GetType("UnityEditor.GameView");
var sizesType = asm.GetType("UnityEditor.GameViewSizes");
var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { (int)sizesType.GetProperty("currentGroupType").GetValue(sizes) });
var groupType = group.GetType();
int count = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
int index = -1;
for (int i = 0; i < count; i++)
{
    var s = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
    if ((int)s.GetType().GetProperty("width").GetValue(s) == W && (int)s.GetType().GetProperty("height").GetValue(s) == H) { index = i; break; }
}
if (index < 0)
{
    var size = Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"), Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), W, H, $"{W}x{H}");
    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
    index = count;
}
var view = Resources.FindObjectsOfTypeAll(gameViewType).Cast<EditorWindow>().FirstOrDefault();
if (view == null) return "no game view";
gameViewType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(view, new object[] { index, null });
view.Repaint();
return $"game view {W}x{H} (index {index}); screen {Screen.width}x{Screen.height}";
