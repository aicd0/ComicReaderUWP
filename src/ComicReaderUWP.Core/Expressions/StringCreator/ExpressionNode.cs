// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Generic;

namespace ComicReaderUWP.Core.Expressions.StringCreator;

internal abstract class ExpressionNode
{
}

internal sealed class LiteralNode : ExpressionNode
{
    public string Text { get; }

    public LiteralNode(string text)
    {
        Text = text;
    }
}

internal sealed class VariableNode : ExpressionNode
{
    public string Name { get; }

    public VariableNode(string name)
    {
        Name = name;
    }
}

internal sealed class CallNode : ExpressionNode
{
    public string Name { get; }
    public IReadOnlyList<ExpressionTemplate> Arguments { get; }

    public CallNode(string name, IReadOnlyList<ExpressionTemplate> arguments)
    {
        Name = name;
        Arguments = arguments;
    }
}
