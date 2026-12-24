// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Text;

namespace ComicReaderUWP.Core.Expressions.Filter.Tokens;

public class FinalVariableTokenExtra(IEnumerable<string> path) : ITokenExtra
{
    public readonly IReadOnlyList<string> Path = (string[])[.. path];

    public void ToString(StringBuilder stringBuilder)
    {
        for (int i = 0; i < Path.Count; i++)
        {
            if (i > 0)
            {
                stringBuilder.Append('.');
            }
            stringBuilder.Append(Path[i]);
        }
    }
}
