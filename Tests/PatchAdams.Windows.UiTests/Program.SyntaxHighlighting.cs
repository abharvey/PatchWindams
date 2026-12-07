using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using PatchAdams.Core;
using PatchAdamsSharp;

internal static partial class Program
{
    private static void RunSyntaxHighlightingTests()
    {
        var type = typeof(MainWindow).Assembly.GetType("PatchAdamsSharp.CodeEditor", throwOnError: true)!;
        var editor = (RichTextBox)Activator.CreateInstance(type)!;
        var setCode = type.GetMethod("SetCode")!;

        var php = Render("   1 |    1 | ECHO $review;", ".php", hasGutters: true);
        Check(HasColor(php, "ECHO", "#C678DD"), "PHP keyword uses the keyword brush");
        Check(HasColor(php, "$review", "#56B6C2"), "PHP variable uses the existing identifier color");
        Check(HasColor(php, "   1 |    1 | ", "#5C6370"), "PHP code does not color the diff gutter");

        var html = Render("+ <input value=\"Review\">", ".html", hasGutters: false);
        Check(HasColor(html, "\"Review\"", "#98C379"), "HTML attribute retains the existing string color");
        Check(HasColor(html, "<input value=", "#ABB2BF"), "HTML tag retains the existing plain color");
        Console.WriteLine("PASS WPF PHP highlighting and standalone HTML highlighting regression.");

        Run[] Render(string text, string extension, bool hasGutters)
        {
            setCode.Invoke(editor, [new[] { text }, Array.Empty<DisplayLine>(), extension, hasGutters, null]);
            var paragraph = (Paragraph)editor.Document.Blocks.Single();
            var runs = paragraph.Inlines.OfType<Run>().ToArray();
            Check(string.Concat(runs.Select(run => run.Text)) == text, $"{extension} highlighting preserves diff text");
            return runs;
        }

        static bool HasColor(Run[] runs, string text, string color) =>
            runs.Any(run => run.Text == text && run.Foreground is SolidColorBrush brush &&
                            brush.Color == ThemePalette.Current[color]);
    }
}
