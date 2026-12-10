namespace Wendogo
{
    /// <summary>
    /// A text that is resolved in the player's language each time it is shown: a table key and its arguments
    /// (arguments may be <see cref="Txt"/> too, like a card name inside a message). The match journal and the
    /// toasts keep these, so switching language rewrites what is already on screen.
    /// </summary>
    public readonly struct Txt
    {
        private readonly string _table;
        private readonly string _key;
        private readonly object[] _args;
        private readonly string _literal;

        private Txt(string table, string key, object[] args, string literal)
        {
            _table = table;
            _key = key;
            _args = args;
            _literal = literal;
        }

        /// <summary>A UI text.</summary>
        public static Txt Of(string key, params object[] args) => new(Loc.UI, key, args, null);

        /// <summary>A text from another table.</summary>
        public static Txt From(string table, string key, params object[] args) => new(table, key, args, null);

        /// <summary>Text that is the same in every language (a player's name, a number).</summary>
        public static Txt Literal(string text) => new(null, null, null, text ?? "");

        public bool IsEmpty => _key == null && string.IsNullOrEmpty(_literal);

        public override string ToString()
        {
            if (_key == null) return _literal ?? "";
            object[] args = null;
            if (_args is { Length: > 0 })
            {
                args = new object[_args.Length];
                for (int i = 0; i < args.Length; i++) args[i] = _args[i] is Txt t ? t.ToString() : _args[i];
            }
            return Loc.Get(_table, _key, args);
        }
    }
}
