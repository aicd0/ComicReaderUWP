// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

using ComicReaderUWP.Core.Common.DebugTools;
using ComicReaderUWP.Core.Expressions.StringCreator;

namespace ComicReaderUWP.Data.Models.Misc;

internal class LinksModel
{
    private const string TAG = nameof(LinksModel);

    public static LinksModel Parse(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return new();
        }

        JsonModel? jsonModel = null;
        try
        {
            jsonModel = JsonSerializer.Deserialize<JsonModel>(json);
        }
        catch (JsonException ex)
        {
            Logger.E(TAG, ex);
        }

        return FromJsonModel(jsonModel);
    }

    public static LinksModel FromJsonModel(JsonModel? jsonModel)
    {
        LinksModel model = new();

        if (jsonModel?.Links != null)
        {
            foreach (LinkJsonModel? link in jsonModel.Links)
            {
                if (link is null)
                {
                    continue;
                }

                model.Links.Add(new()
                {
                    Name = link.Name ?? string.Empty,
                    Link = link.Link ?? string.Empty,
                });
            }
        }

        return model;
    }

    public List<LinkModel> Links { get; set; } = [];

    public class LinkModel
    {
        public string Name { get; set; } = string.Empty;
        public string Link { get; set; } = string.Empty;

        public LinkModel? GetEvaluatedLink(IReadOnlyDictionary<string, string> variables)
        {
            ExpressionTemplate template = ExpressionParser.Parse(Link);

            string link;
            try
            {
                link = ExpressionEvaluator.Evaluate(template, variables, ExpressionFunctions.Default);
            }
            catch (EvaluationException)
            {
                return null;
            }

            return new LinkModel
            {
                Name = Name,
                Link = link,
            };
        }
    }

    public JsonModel ToJsonModel()
    {
        JsonModel jsonModel = new()
        {
            Links = [],
        };

        foreach (LinkModel link in Links)
        {
            jsonModel.Links.Add(new LinkJsonModel
            {
                Name = link.Name,
                Link = link.Link,
            });
        }

        return jsonModel;
    }

    public string Serialize()
    {
        return JsonSerializer.Serialize(ToJsonModel());
    }

    public class JsonModel
    {
        [JsonPropertyName("Links")]
        public List<LinkJsonModel?>? Links { get; set; }
    }

    public class LinkJsonModel
    {
        [JsonPropertyName("Name")]
        public string? Name { get; set; }

        [JsonPropertyName("Link")]
        public string? Link { get; set; }
    }
}
