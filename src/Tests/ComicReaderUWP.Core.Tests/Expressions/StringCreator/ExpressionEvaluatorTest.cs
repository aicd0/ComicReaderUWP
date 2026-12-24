// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using ComicReaderUWP.Core.Expressions.StringCreator;

namespace ComicReaderUWP.Core.Tests.Expressions.StringCreator;

public class ExpressionEvaluatorTest
{
    [Test]
    public void Evaluate_LiteralAndEscapes()
    {
        ExpressionTemplate template = ExpressionParser.Parse(@"a\\b\$c\,d\(e\)f\{g\}");
        Assert.That(Evaluate(template), Is.EqualTo(@"a\b$c,d(e)f{g}"));
    }

    [Test]
    public void Evaluate_Variables()
    {
        Dictionary<string, string> variables = new()
        {
            ["tag"] = "a%20b",
            ["tag_category"] = "Cat%2F1",
        };

        ExpressionTemplate template = ExpressionParser.Parse("pre-{tag}-{tag_category}-post");
        Assert.That(Evaluate(template, variables), Is.EqualTo("pre-a%20b-Cat%2F1-post"));
    }

    [Test]
    public void Evaluate_VariableValueIsOpaque()
    {
        Dictionary<string, string> variables = new()
        {
            ["tag"] = @"{tag}$replace(a,b,c)\",
        };

        ExpressionTemplate template = ExpressionParser.Parse("{tag}");
        Assert.That(Evaluate(template, variables), Is.EqualTo(@"{tag}$replace(a,b,c)\"));
    }

    [Test]
    public void Evaluate_EscapeFunction()
    {
        Assert.That(Evaluate(ExpressionParser.Parse("$esc(a b/c?d=e&f)")), Is.EqualTo("a%20b%2Fc%3Fd%3De%26f"));
        AssertEvaluationFails(ExpressionParser.Parse("$esc()"));
        AssertEvaluationFails(ExpressionParser.Parse("$esc(a,b)"));

        Dictionary<string, string> variables = new()
        {
            ["tag"] = "a b c",
            ["tag_category"] = "cat/1",
        };

        Assert.That(Evaluate(ExpressionParser.Parse("https://example.com/{tag_category}/?q=$esc({tag})"), variables), Is.EqualTo("https://example.com/cat/1/?q=a%20b%20c"));
        Assert.That(Evaluate(ExpressionParser.Parse("$replace($esc({tag}),%20,+)"), variables), Is.EqualTo("a+b+c"));
    }

    [Test]
    public void Evaluate_ReplaceFunction()
    {
        Assert.That(Evaluate(ExpressionParser.Parse("$replace(abcabc,b,x)")), Is.EqualTo("axcaxc"));
        Assert.That(Evaluate(ExpressionParser.Parse("$replace(abc,,x)")), Is.EqualTo("abc"));
        Assert.That(Evaluate(ExpressionParser.Parse("$replace(abcabc,b,)")), Is.EqualTo("acac"));
        Assert.That(Evaluate(ExpressionParser.Parse("$replace(ABC,b,x)")), Is.EqualTo("ABC"));
        Assert.That(Evaluate(ExpressionParser.Parse("$replace( a ,a,b)")), Is.EqualTo(" b "));
        AssertEvaluationFails(ExpressionParser.Parse("$replace(a,b)"));
        AssertEvaluationFails(ExpressionParser.Parse("$replace(a,b,c,d)"));
    }

    [Test]
    public void Evaluate_NestedCallsAndVariables()
    {
        Dictionary<string, string> variables = new()
        {
            ["tag"] = "banana",
        };

        ExpressionTemplate template = ExpressionParser.Parse("pre-$replace($replace({tag},a,x),x,c)-post");
        Assert.That(Evaluate(template, variables), Is.EqualTo("pre-bcncnc-post"));
    }

    [Test]
    public void Evaluate_FunctionResultIsOpaque()
    {
        Dictionary<string, string> variables = new()
        {
            ["tag"] = "X",
        };
        Dictionary<string, ExpressionFunction> functions = new()
        {
            ["echo"] = Echo,
        };

        ExpressionTemplate template = ExpressionParser.Parse("$echo()");
        Assert.That(Evaluate(template, variables, functions), Is.EqualTo("{tag}"));
    }

    [Test]
    public void Evaluate_MissingInjectionFails()
    {
        AssertEvaluationFails(ExpressionParser.Parse("{missing}"));
        AssertEvaluationFails(ExpressionParser.Parse("$unknown(a)"));
    }

    [Test]
    public void Evaluate_NestedFailureFails()
    {
        AssertEvaluationFails(ExpressionParser.Parse("prefix-$replace(abc,{missing},x)"));
        AssertEvaluationFails(ExpressionParser.Parse("prefix-$replace(abc,$unknown(x),x)"));
    }

    [Test]
    public void Evaluate_EmptyVariableValueSucceeds()
    {
        Dictionary<string, string> variables = new()
        {
            ["tag"] = string.Empty,
        };

        Assert.That(Evaluate(ExpressionParser.Parse("a{tag}b"), variables), Is.EqualTo("ab"));
    }

    [Test]
    public void Evaluate_EmptyTemplate()
    {
        Assert.That(Evaluate(ExpressionParser.Parse(string.Empty)), Is.EqualTo(string.Empty));
    }

    private static string Echo(IReadOnlyList<string> arguments)
    {
        return "{tag}";
    }

    private static string Evaluate(ExpressionTemplate template, IReadOnlyDictionary<string, string>? variables = null, IReadOnlyDictionary<string, ExpressionFunction>? functions = null)
    {
        return ExpressionEvaluator.Evaluate(
            template,
            variables ?? new Dictionary<string, string>(),
            functions ?? ExpressionFunctions.Default);
    }

    private static void AssertEvaluationFails(ExpressionTemplate template, IReadOnlyDictionary<string, string>? variables = null, IReadOnlyDictionary<string, ExpressionFunction>? functions = null)
    {
        Assert.Throws<EvaluationException>(() =>
        {
            Evaluate(template, variables, functions);
        });
    }
}
