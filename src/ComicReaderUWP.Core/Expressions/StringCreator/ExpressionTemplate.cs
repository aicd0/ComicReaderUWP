// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

namespace ComicReaderUWP.Core.Expressions.StringCreator;

public sealed class ExpressionTemplate
{
    internal IReadOnlyList<ExpressionNode> Nodes { get; }

    internal ExpressionTemplate(IReadOnlyList<ExpressionNode> nodes)
    {
        Nodes = nodes;
    }
}
