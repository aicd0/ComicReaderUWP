// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Generic;

namespace ComicReaderUWP.Data.Models.Favorite;

internal enum FavoriteNodeType
{
    Item,
    Filter,
}

internal sealed class FavoriteNode(FavoriteNodeType type, string name, long comicId, IReadOnlyList<FavoriteNode> children)
{
    public FavoriteNodeType Type { get; } = type;
    public string Name { get; } = name;
    public long ComicId { get; } = comicId;
    public IReadOnlyList<FavoriteNode> Children { get; } = children;
}
