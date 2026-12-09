// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

using ComicReaderUWP.Common.Misc;
using ComicReaderUWP.Core.Database.JSON;

namespace ComicReaderUWP.Data.Models.Favorite;

class FavoriteModel : JsonDatabase<FavoriteModel.JsonModel>
{
    private const string TYPE_ITEM = "i";
    private const string TYPE_FILTER = "f";

    public static readonly FavoriteModel Instance = new();

    private FavoriteModel() : base(new SimpleConfigDatabaseLayer("favorites.json")) { }

    protected override JsonModel InitializeModel(JsonModel? model)
    {
        model ??= new();
        return model;
    }

    public IReadOnlyList<FavoriteNode> GetNodes()
    {
        return Read(model =>
        {
            List<FavoriteNode> nodes = [];
            if (model.Children is not null)
            {
                foreach (JsonNodeModel? child in model.Children)
                {
                    FavoriteNode? node = ConvertToDomainNode(child);
                    if (node is not null)
                    {
                        nodes.Add(node);
                    }
                }
            }
            return nodes;
        });
    }

    public void SetNodes(IReadOnlyList<FavoriteNode> nodes)
    {
        Write(m =>
        {
            m.Children = [.. nodes.Select(ConvertToJsonNode)];
        });
        Save();
        DispatchUpdateEvent();
    }

    public bool Contains(long comicId)
    {
        return Read(model => FromComicIdNoLock(model, comicId) != null);
    }

    public IReadOnlySet<long> GetAllComicIds()
    {
        return Read(model =>
        {
            HashSet<long> ids = [];
            CollectItemIds(model.Children, ids);
            return ids;
        });

        static void CollectItemIds(List<JsonNodeModel?>? nodes, HashSet<long> ids)
        {
            if (nodes is null)
            {
                return;
            }

            foreach (JsonNodeModel? node in nodes)
            {
                if (node is null)
                {
                    continue;
                }

                if (node.Type == TYPE_ITEM)
                {
                    if (node.Id.HasValue)
                    {
                        ids.Add(node.Id.Value);
                    }
                }
                else
                {
                    CollectItemIds(node.Children, ids);
                }
            }
        }
    }

    public bool RemoveWithComicId(long comicId, bool sendEvent)
    {
        bool helper(List<JsonNodeModel?>? e)
        {
            if (e is null)
            {
                return false;
            }

            for (int i = 0; i < e.Count; ++i)
            {
                JsonNodeModel? node = e[i];
                if (node is null)
                {
                    continue;
                }

                if (node.Type == TYPE_ITEM)
                {
                    if (node.Id == comicId)
                    {
                        e.RemoveAt(i);
                        return true;
                    }
                }
                else if (helper(node.Children))
                {
                    return true;
                }
            }

            return false;
        }

        bool result = Write(model => helper(model.Children));
        Save();

        if (sendEvent)
        {
            DispatchUpdateEvent();
        }

        return result;
    }

    public void BatchRemoveWithComicIds(List<long> comicIds)
    {
        if (comicIds == null || comicIds.Count == 0)
        {
            return;
        }

        bool helper(List<JsonNodeModel?>? e)
        {
            if (e is null)
            {
                return false;
            }

            bool updated = false;
            for (int i = e.Count - 1; i >= 0; --i)
            {
                JsonNodeModel? node = e[i];
                if (node is null)
                {
                    continue;
                }

                if (node.Type == TYPE_ITEM)
                {
                    if (node.Id.HasValue && comicIds.Contains(node.Id.Value))
                    {
                        e.RemoveAt(i);
                        updated = true;
                    }
                }
                else if (helper(node.Children))
                {
                    updated = true;
                }
            }

            return updated;
        }

        bool updated = Write(model => helper(model.Children));
        if (updated)
        {
            Save();
            DispatchUpdateEvent();
        }
    }

    public void Add(long comicId, string title, bool sendEvent)
    {
        bool updated = Write(model =>
        {
            JsonNodeModel? node = FromComicIdNoLock(model, comicId);
            if (node != null)
            {
                return false;
            }

            node = new JsonNodeModel
            {
                Type = TYPE_ITEM,
                Name = title,
                Id = comicId
            };
            model.Children ??= [];
            model.Children.Add(node);
            return true;
        });

        if (updated)
        {
            Save();

            if (sendEvent)
            {
                DispatchUpdateEvent();
            }
        }
    }

    public void BatchAdd(List<FavoriteItem> items)
    {
        if (items == null || items.Count == 0)
        {
            return;
        }

        bool updated = Write(model =>
        {
            bool updated = false;
            foreach (FavoriteItem item in items)
            {
                JsonNodeModel? node = FromComicIdNoLock(model, item.ComicId);
                if (node != null)
                {
                    continue;
                }

                node = new JsonNodeModel
                {
                    Type = TYPE_ITEM,
                    Name = item.Title,
                    Id = item.ComicId
                };
                model.Children ??= [];
                model.Children.Add(node);
                updated = true;
            }
            return updated;
        });

        if (updated)
        {
            Save();
            DispatchUpdateEvent();
        }
    }

    private static JsonNodeModel? FromComicIdNoLock(JsonModel model, long comicId)
    {
        JsonNodeModel? helper(List<JsonNodeModel?>? e)
        {
            if (e is null)
            {
                return null;
            }

            foreach (JsonNodeModel? node in e)
            {
                if (node is null)
                {
                    continue;
                }

                if (node.Type == TYPE_ITEM)
                {
                    if (node.Id == comicId)
                    {
                        return node;
                    }
                }
                else
                {
                    JsonNodeModel? result = helper(node.Children);
                    if (result != null)
                    {
                        return result;
                    }
                }
            }

            return null;
        }

        return helper(model.Children);
    }

    private static void DispatchUpdateEvent()
    {
        GlobalEvent.Instance.FavoriteUpdated.Emit(0);
    }

    private static FavoriteNode? ConvertToDomainNode(JsonNodeModel? node)
    {
        if (node is null || !node.Id.HasValue || string.IsNullOrEmpty(node.Type) || string.IsNullOrEmpty(node.Name))
        {
            return null;
        }

        List<FavoriteNode> children = [];
        if (node.Children is not null)
        {
            foreach (JsonNodeModel? child in node.Children)
            {
                FavoriteNode? childNode = ConvertToDomainNode(child);
                if (childNode is not null)
                {
                    children.Add(childNode);
                }
            }
        }

        FavoriteNodeType type = node.Type == TYPE_ITEM ? FavoriteNodeType.Item : FavoriteNodeType.Filter;
        return new FavoriteNode(type, node.Name, node.Id.Value, children);
    }

    private static JsonNodeModel ConvertToJsonNode(FavoriteNode node)
    {
        List<JsonNodeModel?> children = [];
        foreach (FavoriteNode child in node.Children)
        {
            children.Add(ConvertToJsonNode(child));
        }

        return new JsonNodeModel
        {
            Type = node.Type == FavoriteNodeType.Item ? TYPE_ITEM : TYPE_FILTER,
            Name = node.Name,
            Id = node.ComicId,
            Children = children,
        };
    }

    public struct FavoriteItem
    {
        public string Title;
        public long ComicId;
    }

    internal sealed class JsonModel
    {
        [JsonPropertyName("children")]
        public List<JsonNodeModel?>? Children { get; set; }
    }

    internal sealed class JsonNodeModel
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("id")]
        public long? Id { get; set; }

        [JsonPropertyName("children")]
        public List<JsonNodeModel?>? Children { get; set; }
    }
}
