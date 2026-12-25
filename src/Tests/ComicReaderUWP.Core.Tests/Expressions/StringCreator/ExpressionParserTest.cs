// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using ComicReaderUWP.Core.Expressions.StringCreator;

namespace ComicReaderUWP.Core.Tests.Expressions.StringCreator;

public class ExpressionParserTest
{
    [Test]
    public void Parse_Empty()
    {
        Assert.That(Dump(ExpressionParser.Parse(null)), Is.EqualTo(string.Empty));
        Assert.That(Dump(ExpressionParser.Parse(string.Empty)), Is.EqualTo(string.Empty));
    }

    [Test]
    public void Parse_Literal()
    {
        Assert.That(Dump(ExpressionParser.Parse("abc")), Is.EqualTo("L(abc)"));
        Assert.That(Dump(ExpressionParser.Parse("a,b(c)")), Is.EqualTo("L(a,b(c))"));
    }

    [Test]
    public void Parse_Escapes()
    {
        Assert.That(
            Dump(ExpressionParser.Parse(@"a\\b\$c\,d\(e\)f\{g\}h")),
            Is.EqualTo(@"L(a\b$c,d(e)f{g}h)"));
        Assert.That(Dump(ExpressionParser.Parse(@"C:\temp\")), Is.EqualTo(@"L(C:\temp\)"));
        Assert.That(Dump(ExpressionParser.Parse(@"\{tag}")), Is.EqualTo("L({tag})"));
        Assert.That(Dump(ExpressionParser.Parse(@"\$replace(a,b,c)")), Is.EqualTo("L($replace(a,b,c))"));
    }

    [Test]
    public void Parse_Variables()
    {
        Assert.That(Dump(ExpressionParser.Parse("a{tag}b{tag_category}")), Is.EqualTo("L(a)|V(tag)|L(b)|V(tag_category)"));
        Assert.That(Dump(ExpressionParser.Parse("{Tag}")), Is.EqualTo("V(Tag)"));
        Assert.That(Dump(ExpressionParser.Parse("{}a{ tag }b{tag")), Is.EqualTo("L({}a{ tag }b{tag)"));
    }

    [Test]
    public void Parse_Calls()
    {
        Assert.That(Dump(ExpressionParser.Parse("$replace(a,b,c)")), Is.EqualTo("C(replace,[L(a)|L(b)|L(c)])"));
        Assert.That(Dump(ExpressionParser.Parse("$replace({tag},a,b)")), Is.EqualTo("C(replace,[V(tag)|L(a)|L(b)])"));
        Assert.That(Dump(ExpressionParser.Parse("$f()")), Is.EqualTo("C(f,[])"));
        Assert.That(Dump(ExpressionParser.Parse("a$f(x)b")), Is.EqualTo("L(a)|C(f,[L(x)])|L(b)"));
    }

    [Test]
    public void Parse_NestedCalls()
    {
        Assert.That(
            Dump(ExpressionParser.Parse("$replace(a,$replace(b,c,d),e)")),
            Is.EqualTo("C(replace,[L(a)|C(replace,[L(b)|L(c)|L(d)])|L(e)])"));
    }

    [Test]
    public void Parse_CallArgumentEscapesAndParens()
    {
        Assert.That(
            Dump(ExpressionParser.Parse(@"$f(a\,b,c\)d,e\(f)")),
            Is.EqualTo("C(f,[L(a,b)|L(c)d)|L(e(f)])"));
        Assert.That(Dump(ExpressionParser.Parse("$f(a(b,c)")), Is.EqualTo("C(f,[L(a(b)|L(c)])"));
    }

    [Test]
    public void Parse_CallWhitespaceAndEmptyArguments()
    {
        Assert.That(Dump(ExpressionParser.Parse("$f( X , Y )")), Is.EqualTo("C(f,[L( X )|L( Y )])"));
        Assert.That(Dump(ExpressionParser.Parse("$f (x)")), Is.EqualTo("L($f (x))"));
        Assert.That(Dump(ExpressionParser.Parse("$f(,)")), Is.EqualTo("C(f,[|])"));
        Assert.That(Dump(ExpressionParser.Parse("$f(a,)")), Is.EqualTo("C(f,[L(a)|])"));
        Assert.That(Dump(ExpressionParser.Parse("$f(,a)")), Is.EqualTo("C(f,[|L(a)])"));
    }

    [Test]
    public void Parse_NonConstructAndUnterminatedCallAreLiteral()
    {
        Assert.That(Dump(ExpressionParser.Parse("a$5$$b$f")), Is.EqualTo("L(a$5$$b$f)"));
        Assert.That(Dump(ExpressionParser.Parse("$f(a")), Is.EqualTo("L($f(a)"));
        Assert.That(Dump(ExpressionParser.Parse("a$f(b")), Is.EqualTo("L(a$f(b)"));
    }

    private static string Dump(ExpressionTemplate template)
    {
        List<string> parts = [];
        foreach (ExpressionNode node in template.Nodes)
        {
            parts.Add(DumpNode(node));
        }
        return string.Join("|", parts);
    }

    private static string DumpNode(ExpressionNode node)
    {
        switch (node)
        {
            case LiteralNode literal:
                return $"L({literal.Text})";
            case VariableNode variable:
                return $"V({variable.Name})";
            case CallNode call:
                List<string> arguments = [];
                foreach (ExpressionTemplate argument in call.Arguments)
                {
                    arguments.Add(Dump(argument));
                }
                return $"C({call.Name},[{string.Join("|", arguments)}])";
            default:
                throw new InvalidOperationException();
        }
    }
}
