using PatchAdams.Core;

static class PhpSyntaxTests
{
    public static void FixtureUsesPhpVocabularyAndLiterals()
    {
        const string fixture = "Fixtures/syntax/php/ReviewExample.php";
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, fixture)))
            root = root.Parent;
        if (root is null) throw new DirectoryNotFoundException("PHP syntax fixture not found.");

        var language = SyntaxHighlighter.LanguageForPath(fixture);
        Assert.Equal(".php", language, "PHP extension detected");
        Assert.Equal(".php", SyntaxHighlighter.LanguageForPath("src/Review.PHP"), "extension detection ignores case");
        var tokens = File.ReadLines(Path.Combine(root.FullName, fixture)).SelectMany(line =>
        {
            var parsed = SyntaxHighlighter.TokenizeLine(line, language);
            Assert.True(parsed.All(token => token.Start >= 0 && token.Length > 0 && token.Start + token.Length <= line.Length),
                "PHP tokens stay inside their source line");
            Assert.True(parsed.Zip(parsed.Skip(1)).All(pair => pair.First.Start + pair.First.Length <= pair.Second.Start),
                "PHP tokens are sorted and nonoverlapping");
            return parsed.Select(token => (token.Kind, Text: line.Substring(token.Start, token.Length)));
        }).ToHashSet();

        foreach (var keyword in new[] { "<?php", "declare", "namespace", "function", "ECHO", "return" })
            Has(SyntaxTokenKind.Keyword, keyword);
        foreach (var type in new[] { "string", "int" })
            Has(SyntaxTokenKind.Type, type);
        foreach (var variable in new[] { "$match", "$count", "$équipe" })
            Has(SyntaxTokenKind.Variable, variable);
        foreach (var number in new[] { "1_000", "0xCA_FE", "0b10_01", "0o17", ".5e+2" })
            Has(SyntaxTokenKind.Number, number);
        Has(SyntaxTokenKind.String, "\"https://example.invalid/#reviews\"");
        Has(SyntaxTokenKind.String, "\"say \\\"// not a comment\\\"\"");
        Has(SyntaxTokenKind.Comment, "# Keep the original label when no patch is available.");
        Has(SyntaxTokenKind.Comment, "/* Show the label as text. */");
        Has(SyntaxTokenKind.Comment, "// Display only.");
        Has(SyntaxTokenKind.Function, "Reviewable");
        Has(SyntaxTokenKind.Function, "formatReview");

        void Has(SyntaxTokenKind kind, string text) =>
            Assert.True(tokens.Contains((kind, text)), $"{kind}: {text}");
    }

    public static void PhpRulesStayIsolatedAndRespectBoundaries()
    {
        Expect("<?= \"# // ?>\", $return // keep ?>",
            (SyntaxTokenKind.Keyword, "<?="), (SyntaxTokenKind.String, "\"# // ?>\""),
            (SyntaxTokenKind.Variable, "$return"), (SyntaxTokenKind.Comment, "// keep "),
            (SyntaxTokenKind.Keyword, "?>"));
        Expect("#[Attribute] $class = 'it\\'s # text'; # keep ?>",
            (SyntaxTokenKind.Variable, "$class"), (SyntaxTokenKind.String, "'it\\'s # text'"),
            (SyntaxTokenKind.Comment, "# keep "), (SyntaxTokenKind.Keyword, "?>"));
        Expect("<?PHP ECHO $item2; /* fake(123) # note",
            (SyntaxTokenKind.Keyword, "<?PHP"), (SyntaxTokenKind.Keyword, "ECHO"),
            (SyntaxTokenKind.Variable, "$item2"), (SyntaxTokenKind.Comment, "/* fake(123) # note"));
        Expect("echoValue éecho 12suffix <?phpSuffix");

        Assert.Equal(0, SyntaxHighlighter.TokenizeLine("echo $item # comment", ".html").Count,
            "PHP-specific words, variables and comments do not leak into HTML");
        Assert.Equal("text", SyntaxHighlighter.LanguageForPath("review.phtml"), "PHP templates remain unsupported");
        Assert.Equal(0, SyntaxHighlighter.TokenizeLine("<?= $value ?>", ".phtml").Count,
            "PHP templates stay plain text");

        static void Expect(string line, params (SyntaxTokenKind Kind, string Text)[] expected)
        {
            var parsed = SyntaxHighlighter.TokenizeLine(line, ".PHP");
            Assert.Equal(expected.Length, parsed.Count, $"PHP token count: {line}");
            var afterPrevious = 0;
            for (var i = 0; i < expected.Length; i++)
            {
                var (kind, text) = expected[i];
                var start = line.IndexOf(text, afterPrevious, StringComparison.Ordinal);
                Assert.Equal(new SyntaxToken(start, text.Length, kind), parsed[i], $"exact PHP token: {text}");
                afterPrevious = start + text.Length;
            }
        }
    }
}
