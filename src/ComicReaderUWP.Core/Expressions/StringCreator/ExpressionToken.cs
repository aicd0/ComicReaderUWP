// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

namespace ComicReaderUWP.Core.Expressions.StringCreator;

internal enum ExpressionTokenType
{
    Literal,
    Variable,
    CallStart,
    ArgumentSeparator,
    CallEnd,
}

internal sealed class ExpressionToken
{
    public ExpressionTokenType Type { get; }
    public string Text { get; }
    public int StartIndex { get; }

    public ExpressionToken(ExpressionTokenType type, string text, int startIndex)
    {
        Type = type;
        Text = text;
        StartIndex = startIndex;
    }
}
