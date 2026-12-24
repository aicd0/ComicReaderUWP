// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;

namespace ComicReaderUWP.Core.Expressions.StringCreator;

public static class ExpressionFunctions
{
    public static IReadOnlyDictionary<string, ExpressionFunction> Default { get; } = new Dictionary<string, ExpressionFunction>
    {
        ["esc"] = Escape,
        ["replace"] = Replace,
    };

    public static string Escape(IReadOnlyList<string> arguments)
    {
        if (arguments.Count != 1)
        {
            throw new EvaluationException("Function 'esc' expects 1 argument.");
        }

        return Uri.EscapeDataString(arguments[0]);
    }

    public static string Replace(IReadOnlyList<string> arguments)
    {
        if (arguments.Count != 3)
        {
            throw new EvaluationException("Function 'replace' expects 3 arguments.");
        }

        string source = arguments[0];
        string oldValue = arguments[1];
        if (oldValue.Length == 0)
        {
            return source;
        }

        string newValue = arguments[2];
        return source.Replace(oldValue, newValue, StringComparison.Ordinal);
    }
}
