// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

namespace ComicReaderUWP.Common.Constants;

internal static class RegistryNames
{
    //
    // Main Registry
    //

    public const string GLOBAL = "/Global";
    public const string SETTINGS = $"{GLOBAL}/Settings";
    public const string COMIC_IMPORT_EXCLUSIONS = $"{SETTINGS}/ComicImportExclusions";
    public const string STATE = $"{GLOBAL}/State";
    public const string SEARCH_HISTORY = $"{STATE}/SearchHistory";
    public const string TAG_HISTORY = $"{STATE}/TagHistory";
    public const string RESOURCES = "/Resources";
    public const string RUNTIME_RESOURCES = $"{RESOURCES}/Runtime";
    public const string PLAYLISTS = $"{RUNTIME_RESOURCES}/Playlists";
    public const string TAB_RESOURCES = $"{RESOURCES}/Tabs";

    public static class StateKey
    {
        public const string COLLECTION_VIEW_TYPE = "CollectionViewType";
        public const string LOG_STARTED = "LogStarted";
        public const string READER_OVERLAY_PINNED = "ReaderOverlayPinned";
        public const string SELECTED_READER_SETTINGS_TAB = "SelectedReaderSettingsTab";
        public const string SELECTION_INCLUDE_COLLECTION_COMICS = "SelectionIncludeCollectionComics";
        public const string SHOW_INSTALL_PLUGIN_WARNING = "ShowInstallPluginWarning";
    }
}
