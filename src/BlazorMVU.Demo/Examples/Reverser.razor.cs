using System.Globalization;

namespace BlazorMVU.Demo.Examples;

public partial class Reverser
{
    // Derived values are computed from the model, never stored next to it.
    public sealed record Model(string Text)
    {
        public string Reversed => string.Concat(Graphemes(Text).Reverse());
        public int Length => new StringInfo(Text).LengthInTextElements;
        public bool IsPalindrome => Text.Length > 1 && Normalize(Text) == Normalize(Reversed);

        private static string Normalize(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

        // Reverse by text element so emoji and accents survive.
        private static IEnumerable<string> Graphemes(string s)
        {
            var e = StringInfo.GetTextElementEnumerator(s);
            while (e.MoveNext()) yield return e.GetTextElement();
        }
    }

    public abstract record Msg
    {
        public sealed record TextChanged(string Text) : Msg;
    }

    protected override Model Init() => new("");

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        Msg.TextChanged changed => model with { Text = changed.Text },
        _ => model
    };
}
