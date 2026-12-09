// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Globalization;

using ComicReaderUWP.Common.Actions;
using ComicReaderUWP.Common.Actions.Providers;
using ComicReaderUWP.Common.Constants;
using ComicReaderUWP.Common.Misc;
using ComicReaderUWP.Core.Common.DebugTools;
using ComicReaderUWP.Data.Database;
using ComicReaderUWP.Data.Models.Comic;
using ComicReaderUWP.Data.Models.Misc;
using ComicReaderUWP.Data.Models.Playback;
using ComicReaderUWP.Helpers.Navigation;

namespace ComicReaderUWP.Helpers.Misc;

internal static class OpenComicHelper
{
    private const string TAG = nameof(OpenComicHelper);

    public static Route GetComicRoute(
        ComicModel comic,
        double page = -1.0,
        PlaylistModel.Builder? playlist = null,
        PlaybackModel.Builder? playback = null)
    {
        if (comic.IsCollection)
        {
            return Route.Create(RouterConstants.SCHEME_APP + RouterConstants.HOST_COLLECTION)
                .WithParam(RouterConstants.ARG_ID, comic.Id.ToString());
        }

        playlist ??= new PlaylistModel.Builder();
        string itemId = playlist.EnsureComic(comic);

        playback ??= new PlaybackModel.Builder();
        playback.CurrentId = itemId;

        string playlistId = Guid.NewGuid().ToString();
        AppDB.MainRegistry.CreateKey(RegistryNames.PLAYLISTS).Set(playlistId, playlist.ToSerializedString());

        Route route = Route.Create(RouterConstants.SCHEME_APP + RouterConstants.HOST_READER)
            .WithParam(RouterConstants.ARG_PLAYLIST_ID, playlistId)
            .WithParam(RouterConstants.ARG_PLAYBACK, playback.ToSerializedString());

        if (double.IsFinite(page) && page >= 0.0)
        {
            route = route.WithParam(RouterConstants.ARG_PAGE, page.ToString(CultureInfo.InvariantCulture));
        }

        return route;
    }

    public static void OpenComic(ActionHandler actionHandler, Route route)
    {
        bool isCollection = route.Host == RouterConstants.HOST_COLLECTION;
        AppSettingsModel.OpenItemBehaviorEnum behavior = isCollection
            ? AppSettingsModel.OpenCollectionDefaultBehavior
            : AppSettingsModel.OpenComicDefaultBehavior;
        switch (behavior)
        {
            case AppSettingsModel.OpenItemBehaviorEnum.OpenInCurrentTab:
                {
                    ActionModel actionModel = ActionModel.Builder.Create(OpenTabProvider.NAME)
                        .AddParameter(OpenTabProvider.PARAM_URL, route.Url)
                        .Build();
                    actionHandler.HandleNoResult(actionModel);
                }
                break;
            case AppSettingsModel.OpenItemBehaviorEnum.OpenInNewTab:
                {
                    ActionModel actionModel = ActionModel.Builder.Create(OpenTabProvider.NAME)
                        .AddParameter(OpenTabProvider.PARAM_URL, route.Url)
                        .AddParameter(OpenTabProvider.PARAM_TAB_ID, string.Empty)
                        .Build();
                    actionHandler.HandleNoResult(actionModel);
                }
                break;
            case AppSettingsModel.OpenItemBehaviorEnum.OpenInLastActiveTab:
                {
                    Tuple<int, string>? lastActiveTab = isCollection
                        ? ActiveTabTrackers.Collection.Last
                        : ActiveTabTrackers.Reader.Last;
                    if (lastActiveTab is null)
                    {
                        goto case AppSettingsModel.OpenItemBehaviorEnum.OpenInNewTab;
                    }

                    ActionModel actionModel = ActionModel.Builder.Create(OpenTabProvider.NAME)
                        .AddParameter(OpenTabProvider.PARAM_URL, route.Url)
                        .AddParameter(OpenTabProvider.PARAM_WINDOW_ID, lastActiveTab.Item1.ToString())
                        .AddParameter(OpenTabProvider.PARAM_TAB_ID, lastActiveTab.Item2)
                        .Build();
                    actionHandler.HandleNoResult(actionModel);
                }
                break;
            default:
                Logger.F(TAG, $"Unknown enum value {behavior}");
                goto case AppSettingsModel.OpenItemBehaviorEnum.OpenInCurrentTab;
        }
    }
}
