using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Wendogo
{
    /// <summary>
    /// Shows a table entry on the text component of this GameObject (TextMeshPro or legacy Text), and follows
    /// language changes. Put it on every label written in the scene or a prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string table = Loc.UI;
        [SerializeField] private string key;

        public string Key => key;

        /// <summary>The text in the current language.</summary>
        public string Value => string.IsNullOrEmpty(key) ? "" : Loc.Get(table, key);

        public void Set(string tableName, string entryKey)
        {
            table = tableName;
            key = entryKey;
            Refresh();
        }

        private void OnEnable()
        {
            Loc.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => Loc.Changed -= Refresh;

        public void Refresh()
        {
            if (string.IsNullOrEmpty(key)) return;
            string value = Loc.Get(table, key);
            if (TryGetComponent<TMP_Text>(out var tmp)) { if (tmp.text != value) tmp.text = value; }
            else if (TryGetComponent<Text>(out var text)) { if (text.text != value) text.text = value; }
        }
    }
}
