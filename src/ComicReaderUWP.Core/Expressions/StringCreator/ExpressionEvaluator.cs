// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Text;

namespace ComicReaderUWP.Core.Expressions.StringCreator;

public static class ExpressionEvaluator
{
    public static string Evaluate(ExpressionTemplate template, IReadOnlyDictionary<string, string> variables, IReadOnlyDictionary<string, ExpressionFunction> functions)
    {
        StringBuilder builder = new();
        AppendTemplate(builder, template, variables, functions);
        return builder.ToString();
    }

    private static void AppendTemplate(StringBuilder builder, ExpressionTemplate template, IReadOnlyDictionary<string, string> variables, IReadOnlyDictionary<string, ExpressionFunction> functions)
    {
        foreach (ExpressionNode node in template.Nodes)
        {
            AppendNode(builder, node, variables, functions);
        }
    }

    private static void AppendNode(StringBuilder builder, ExpressionNode node, IReadOnlyDictionary<string, string> variables, IReadOnlyDictionary<string, ExpressionFunction> functions)
    {
        switch (node)
        {
            case LiteralNode literal:
                builder.Append(literal.Text);
                break;
            case VariableNode variable:
                if (!variables.TryGetValue(variable.Name, out string? value))
                {
                    throw new EvaluationException($"Variable '{variable.Name}' is not defined.");
                }

                builder.Append(value);
                break;
            case CallNode call:
                AppendCall(builder, call, variables, functions);
                break;
        }
    }

    private static void AppendCall(StringBuilder builder, CallNode call, IReadOnlyDictionary<string, string> variables, IReadOnlyDictionary<string, ExpressionFunction> functions)
    {
        if (!functions.TryGetValue(call.Name, out ExpressionFunction? function))
        {
            throw new EvaluationException($"Function '{call.Name}' is not defined.");
        }

        List<string> arguments = [];
        foreach (ExpressionTemplate argument in call.Arguments)
        {
            arguments.Add(Evaluate(argument, variables, functions));
        }

        builder.Append(function(arguments));
    }
}
