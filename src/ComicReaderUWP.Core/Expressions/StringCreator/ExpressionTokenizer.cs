// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Generic;
using System.Text;

namespace ComicReaderUWP.Core.Expressions.StringCreator;

internal static class ExpressionTokenizer
{
    private const char EscapeChar = '\\';
    private const char CallPrefix = '$';
    private const char VariableOpen = '{';
    private const char VariableClose = '}';
    private const char CallOpen = '(';
    private const char CallClose = ')';
    private const char ArgumentSeparator = ',';

    public static void Tokenize(string expression, LinkedList<ExpressionToken> tokens)
    {
        StringBuilder literal = new();
        int literalStart = 0;
        int index = 0;

        while (index < expression.Length)
        {
            char currentChar = expression[index];

            if (currentChar == EscapeChar)
            {
                if (literal.Length == 0)
                {
                    literalStart = index;
                }

                if (index + 1 < expression.Length && IsEscapable(expression[index + 1]))
                {
                    literal.Append(expression[index + 1]);
                    index += 2;
                }
                else
                {
                    literal.Append(currentChar);
                    index++;
                }
                continue;
            }

            if (currentChar == CallPrefix)
            {
                int nextIndex = index + 1;
                if (TryReadIdentifier(expression, ref nextIndex, out string name) && nextIndex < expression.Length && expression[nextIndex] == CallOpen)
                {
                    FlushLiteral(literal, literalStart, tokens);
                    tokens.AddLast(new ExpressionToken(ExpressionTokenType.CallStart, name, index));
                    index = nextIndex + 1;
                    continue;
                }
            }
            else if (currentChar == VariableOpen)
            {
                int nextIndex = index + 1;
                if (TryReadIdentifier(expression, ref nextIndex, out string name) && nextIndex < expression.Length && expression[nextIndex] == VariableClose)
                {
                    FlushLiteral(literal, literalStart, tokens);
                    tokens.AddLast(new ExpressionToken(ExpressionTokenType.Variable, name, index));
                    index = nextIndex + 1;
                    continue;
                }
            }
            else if (currentChar == ArgumentSeparator)
            {
                FlushLiteral(literal, literalStart, tokens);
                tokens.AddLast(new ExpressionToken(ExpressionTokenType.ArgumentSeparator, ",", index));
                index++;
                continue;
            }
            else if (currentChar == CallClose)
            {
                FlushLiteral(literal, literalStart, tokens);
                tokens.AddLast(new ExpressionToken(ExpressionTokenType.CallEnd, ")", index));
                index++;
                continue;
            }

            if (literal.Length == 0)
            {
                literalStart = index;
            }
            literal.Append(currentChar);
            index++;
        }

        FlushLiteral(literal, literalStart, tokens);
    }

    private static void FlushLiteral(StringBuilder literal, int startIndex, LinkedList<ExpressionToken> tokens)
    {
        if (literal.Length == 0)
        {
            return;
        }

        tokens.AddLast(new ExpressionToken(ExpressionTokenType.Literal, literal.ToString(), startIndex));
        literal.Clear();
    }

    private static bool IsEscapable(char c)
    {
        return c == '\\' || c == '$' || c == ',' || c == '(' || c == ')' || c == '{' || c == '}';
    }

    private static bool IsIdentifierStart(char c)
    {
        return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '_';
    }

    private static bool IsIdentifierPart(char c)
    {
        return IsIdentifierStart(c) || (c >= '0' && c <= '9');
    }

    private static bool TryReadIdentifier(string source, ref int index, out string name)
    {
        int start = index;
        if (index >= source.Length || !IsIdentifierStart(source[index]))
        {
            name = string.Empty;
            return false;
        }

        index++;
        while (index < source.Length && IsIdentifierPart(source[index]))
        {
            index++;
        }

        name = source[start..index];
        return true;
    }
}
