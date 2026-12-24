// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

namespace ComicReaderUWP.Core.Expressions.StringCreator;

public static class ExpressionParser
{
    public static ExpressionTemplate Parse(string? expression)
    {
        string source = expression ?? string.Empty;
        LinkedList<ExpressionToken> tokens = [];
        ExpressionTokenizer.Tokenize(source, tokens);
        return new ExpressionTemplate(ParseTokens(source, tokens));
    }

    private static List<ExpressionNode> ParseTokens(string source, LinkedList<ExpressionToken> tokens)
    {
        List<ExpressionNode> nodes = [];
        Stack<CallFrame> callStack = [];

        foreach (ExpressionToken token in tokens)
        {
            switch (token.Type)
            {
                case ExpressionTokenType.Literal:
                    AppendLiteral(GetCurrentNodes(nodes, callStack), token.Text);
                    break;
                case ExpressionTokenType.Variable:
                    GetCurrentNodes(nodes, callStack).Add(new VariableNode(token.Text));
                    break;
                case ExpressionTokenType.CallStart:
                    callStack.Push(new CallFrame(token.Text, token.StartIndex));
                    break;
                case ExpressionTokenType.ArgumentSeparator:
                    if (callStack.Count == 0)
                    {
                        AppendLiteral(nodes, token.Text);
                    }
                    else
                    {
                        CallFrame frame = callStack.Peek();
                        frame.Arguments.Add(new ExpressionTemplate(frame.CurrentArgumentNodes));
                        frame.CurrentArgumentNodes = [];
                    }
                    break;
                case ExpressionTokenType.CallEnd:
                    if (callStack.Count == 0)
                    {
                        AppendLiteral(nodes, token.Text);
                    }
                    else
                    {
                        AppendCallNode(nodes, callStack);
                    }
                    break;
            }
        }

        if (callStack.Count > 0)
        {
            int startIndex = 0;
            while (callStack.Count > 0)
            {
                startIndex = callStack.Pop().StartIndex;
            }
            AppendLiteral(nodes, source[startIndex..]);
        }

        return nodes;
    }

    private static List<ExpressionNode> GetCurrentNodes(List<ExpressionNode> nodes, Stack<CallFrame> callStack)
    {
        if (callStack.Count == 0)
        {
            return nodes;
        }

        return callStack.Peek().CurrentArgumentNodes;
    }

    private static void AppendCallNode(List<ExpressionNode> nodes, Stack<CallFrame> callStack)
    {
        CallFrame frame = callStack.Pop();
        if (frame.CurrentArgumentNodes.Count > 0 || frame.Arguments.Count > 0)
        {
            frame.Arguments.Add(new ExpressionTemplate(frame.CurrentArgumentNodes));
        }

        AppendNode(GetCurrentNodes(nodes, callStack), new CallNode(frame.Name, frame.Arguments));
    }

    private static void AppendNode(List<ExpressionNode> nodes, ExpressionNode node)
    {
        if (node is LiteralNode literal)
        {
            AppendLiteral(nodes, literal.Text);
            return;
        }

        nodes.Add(node);
    }

    private static void AppendLiteral(List<ExpressionNode> nodes, string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (nodes.Count > 0 && nodes[^1] is LiteralNode previous)
        {
            nodes[^1] = new LiteralNode(previous.Text + text);
            return;
        }

        nodes.Add(new LiteralNode(text));
    }

    private sealed class CallFrame
    {
        public string Name { get; }
        public int StartIndex { get; }
        public List<ExpressionTemplate> Arguments { get; } = [];
        public List<ExpressionNode> CurrentArgumentNodes { get; set; } = [];

        public CallFrame(string name, int startIndex)
        {
            Name = name;
            StartIndex = startIndex;
        }
    }
}
