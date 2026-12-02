// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using ComicReaderUWP.Common.Constants;
using ComicReaderUWP.Common.Utils;
using ComicReaderUWP.Data.Database;
using ComicReaderUWP.Data.Models.Comic;
using ComicReaderUWP.SDK.Models;

namespace ComicReaderUWP.Data.Models.Misc;

internal sealed class TagHistoryModel
{
    private const int MAX_HISTORY = 1024;
    private const int CLEAN_THRESHOLD = 128;
    private const int MAX_KEY_LENGTH = 256;
    private const char KEY_SEPARATOR = ':';

    public static TagHistoryModel Instance { get; } = new();

    private readonly Lock _lock = new();
    private readonly Lazy<IRegistryKey> _registryKey = new(() => AppDB.MainRegistry.CreateKey(RegistryNames.TAG_HISTORY));

    private TagHistoryModel() { }

    public void Record(IEnumerable<TagKey> entries)
    {
        long updateTime = DateTimeOffset.UtcNow.Ticks;
        lock (_lock)
        {
            IRegistryKey registryKey = _registryKey.Value;
            bool updated = false;
            foreach (TagKey entry in entries)
            {
                string category = entry.Category.Trim();
                string tag = entry.Tag.Trim();
                if (category.Length == 0 || tag.Length == 0)
                {
                    continue;
                }

                string key = $"{category}{KEY_SEPARATOR}{tag}";
                if (key.Length > MAX_KEY_LENGTH)
                {
                    continue;
                }

                registryKey.Set(key, updateTime);
                updated = true;
            }

            if (updated)
            {
                CleanupNoLock(registryKey);
            }
        }
    }

    public async IAsyncEnumerable<TagHistoryEntry> Search(string categoryPrefix, string query)
    {
        categoryPrefix = categoryPrefix.Trim();
        string internalQuery = query.Trim().ToLowerInvariant();
        string[] keywords = [internalQuery];
        bool matchAll = internalQuery.Length == 0;

        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        foreach (TagHistoryEntry entry in SearchHistory(categoryPrefix, keywords, matchAll))
        {
            seen.Add(GetDedupKey(entry.Category, entry.Tag));
            yield return entry;
        }

        List<TagKey> databaseTags = await ComicModel.GetAllTags();
        IEnumerable<TagKey> orderedTags = databaseTags
            .OrderBy(x => x.Category, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Tag, StringComparer.OrdinalIgnoreCase);
        foreach (TagKey tag in orderedTags)
        {
            string dedupKey = GetDedupKey(tag.Category, tag.Tag);
            if (seen.Contains(dedupKey) || !Matches(categoryPrefix, keywords, matchAll, tag.Category, tag.Tag))
            {
                continue;
            }

            seen.Add(dedupKey);
            yield return new TagHistoryEntry(tag.Category, tag.Tag, 0);
        }
    }

    private List<TagHistoryEntry> SearchHistory(string categoryPrefix, string[] keywords, bool matchAll)
    {
        List<TagHistoryEntry> entries = [];
        lock (_lock)
        {
            IRegistryKey registryKey = _registryKey.Value;
            foreach (string key in registryKey.Keys)
            {
                if (!registryKey.TryGet(key, out long updateTime))
                {
                    continue;
                }

                int separatorIndex = key.IndexOf(KEY_SEPARATOR);
                if (separatorIndex <= 0 || separatorIndex >= key.Length - 1)
                {
                    continue;
                }

                string category = key[..separatorIndex];
                string tag = key[(separatorIndex + 1)..];
                if (Matches(categoryPrefix, keywords, matchAll, category, tag))
                {
                    entries.Add(new TagHistoryEntry(category, tag, updateTime));
                }
            }
        }

        entries.Sort((a, b) => b.UpdateTime.CompareTo(a.UpdateTime));
        return entries;
    }

    private static bool Matches(string categoryPrefix, string[] keywords, bool matchAll, string category, string tag)
    {
        if (categoryPrefix.Length > 0 && !category.StartsWith(categoryPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (matchAll)
        {
            return true;
        }

        if (StringUtils.FastMatch(keywords, tag.ToLowerInvariant()) > 0)
        {
            return true;
        }

        return categoryPrefix.Length == 0 && StringUtils.FastMatch(keywords, category.ToLowerInvariant()) > 0;
    }

    private static string GetDedupKey(string category, string tag)
    {
        return $"{category}\0{tag}";
    }

    private static void CleanupNoLock(IRegistryKey registryKey)
    {
        if (registryKey.Count <= MAX_HISTORY + CLEAN_THRESHOLD)
        {
            return;
        }

        var queue = new PriorityQueue<string, long>();
        foreach (string key in registryKey.Keys)
        {
            if (registryKey.TryGet(key, out long updateTime))
            {
                queue.Enqueue(key, updateTime);
            }
        }

        // PriorityQueue dequeues the smallest priority first, which is the oldest update time.
        int removeCount = queue.Count - MAX_HISTORY;
        for (int i = 0; i < removeCount; i++)
        {
            if (queue.TryDequeue(out string? key, out _))
            {
                registryKey.Remove(key);
            }
        }
    }
}

internal sealed class TagHistoryEntry(string category, string tag, long updateTime)
{
    public string Category { get; } = category;
    public string Tag { get; } = tag;
    public long UpdateTime { get; } = updateTime;
}
