// Copyright (c) aicd0. All rights reserved.
// Licensed under the MIT License.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;

using ComicReaderUWP.Common.Constants;
using ComicReaderUWP.Common.InitTask;
using ComicReaderUWP.Core.Common.DebugTools;
using ComicReaderUWP.Core.Common.Lifecycle;
using ComicReaderUWP.Core.Common.Storage;
using ComicReaderUWP.Core.Common.Utils;
using ComicReaderUWP.Data.Database;
using ComicReaderUWP.SDK.Plugins;

using Microsoft.UI.Xaml.Markup;

namespace ComicReaderUWP.Common.Plugins;

internal partial class PluginManager
{
    private const string TAG = nameof(PluginManager);
    private const string KEY_DISABLED_PLUGINS = "DisabledPlugins";

    public static readonly PluginManager Instance = new();

    public static string PluginsFolderPath => Path.Combine(StorageLocation.LocalFolderPath, "plugins");

    private static readonly MutableLiveData<bool> _pluginsChanged = new(false);
    public static ILiveData<bool> PluginsChanged => _pluginsChanged;

    private int _pluginLoaded = 0;
    private volatile bool _pluginInitialized = false;
    private readonly Dictionary<string, PluginContext> _plugins = [];
    private readonly ConcurrentDictionary<string, bool> _disabledPlugins = [];

    private PluginManager() { }

    public void LoadPlugins()
    {
        if (Interlocked.Exchange(ref _pluginLoaded, 1) == 1)
        {
            return;
        }

        ReadDisabledPlugins();
        string pluginsDir = PluginsFolderPath;
        Directory.CreateDirectory(pluginsDir);
        string[] pluginFiles = Directory.GetFiles(pluginsDir);
        foreach (string pluginFile in pluginFiles)
        {
            PluginFileLoadContext? loadContext = LoadPluginFile(pluginFile);
            if (loadContext is null || loadContext.Plugins.Count == 0)
            {
                Logger.E(TAG, $"Failed to load assembly '{Path.GetFileName(pluginFile)}'");
                continue;
            }

            Logger.I(TAG, $"Loaded assembly '{pluginFile}'");
            List<PluginContext> plugins = [];
            HashSet<string> pluginNames = [];
            foreach (IPlugin plugin in loadContext.Plugins)
            {
                string? name = GetPluginName(plugin);
                if (name is null)
                {
                    continue;
                }

                pluginNames.Add(name);
                if (!PluginNameRegex().IsMatch(name))
                {
                    Logger.E(TAG, $"Invalid plugin name: '{name}'");
                    continue;
                }

                if (_plugins.ContainsKey(name))
                {
                    Logger.E(TAG, $"Duplicated plugin name: '{name}'");
                    continue;
                }

                if (!loadContext.PluginMetadata.TryGetValue(name, out PluginMetaEntry? metadata))
                {
                    Logger.E(TAG, $"Missing metadata for plugin '{name}' in 'PluginMeta.json' of '{Path.GetFileName(pluginFile)}'");
                    continue;
                }

                PluginContext pluginContext = new(plugin, name, metadata, pluginFile, loadContext);
                _plugins.Add(name, pluginContext);

                if (!InitTaskManager.Instance.SafeMode && !_disabledPlugins.ContainsKey(pluginContext.Name))
                {
                    plugins.Add(pluginContext);
                }
            }

            foreach (string metaPluginName in loadContext.PluginMetadata.Keys)
            {
                if (!pluginNames.Contains(metaPluginName))
                {
                    Logger.W(TAG, $"Plugin '{metaPluginName}' is listed in 'PluginMeta.json' of '{Path.GetFileName(pluginFile)}' but not found in the assembly");
                }
            }

            if (plugins.Count > 0)
            {
                PluginXamlMetadataProvider.AddProviders(loadContext.XamlMetadataProviders);

                foreach (PluginContext plugin in plugins)
                {
                    plugin.Initialize();
                    Logger.I(TAG, $"Loaded plugin '{plugin.Name}'");
                }
            }
        }

        _pluginInitialized = true;
        WriteDisabledPlugins();
        NotifyPluginsChanged();
    }

    public PluginContext? GetPlugin(string pluginName)
    {
        if (!_pluginInitialized)
        {
            return null;
        }

        _plugins.TryGetValue(pluginName, out PluginContext? context);
        return context;
    }

    public PluginContext? GetActivePlugin(string pluginName)
    {
        PluginContext? plugin = GetPlugin(pluginName);
        if (plugin is null || !plugin.IsActive)
        {
            return null;
        }

        return plugin;
    }

    public IEnumerable<PluginContext> GetAllPlugins()
    {
        if (!_pluginInitialized)
        {
            yield break;
        }

        foreach (PluginContext context in _plugins.Values)
        {
            yield return context;
        }
    }

    public IEnumerable<PluginContext> GetActivePlugins()
    {
        if (!_pluginInitialized)
        {
            yield break;
        }

        foreach (PluginContext context in _plugins.Values)
        {
            if (!context.IsActive)
            {
                continue;
            }

            yield return context;
        }
    }

    public bool IsPluginEnabled(string pluginName)
    {
        if (!_pluginInitialized)
        {
            return false;
        }

        return !_disabledPlugins.ContainsKey(pluginName);
    }

    public void SetPluginEnabled(string pluginName, bool enabled)
    {
        if (!_pluginInitialized)
        {
            return;
        }

        if (enabled)
        {
            _disabledPlugins.TryRemove(pluginName, out _);
        }
        else
        {
            _disabledPlugins[pluginName] = true;
        }

        WriteDisabledPlugins();
        NotifyPluginsChanged();
    }

    private void ReadDisabledPlugins()
    {
        _disabledPlugins.Clear();
        string json = AppDB.AppKV.GetCollection(KVNames.KV_LIB_PLUGINS).GetValueOrDefault(KEY_DISABLED_PLUGINS, "[]");
        IEnumerable<string>? disabledPlugins;
        try
        {
            disabledPlugins = System.Text.Json.JsonSerializer.Deserialize<IEnumerable<string>>(json);
        }
        catch (Exception ex)
        {
            Logger.E(TAG, ex);
            return;
        }

        if (disabledPlugins is null)
        {
            return;
        }

        foreach (string pluginName in disabledPlugins)
        {
            _disabledPlugins[pluginName] = true;
        }
    }

    private void WriteDisabledPlugins()
    {
        if (!_pluginInitialized)
        {
            return;
        }

        foreach (string pluginName in _disabledPlugins.Keys)
        {
            if (!_plugins.ContainsKey(pluginName))
            {
                _disabledPlugins.TryRemove(pluginName, out _);
            }
        }

        List<string> disabledPlugins = [.. _disabledPlugins.Keys];
        disabledPlugins.Sort();
        string json = JsonSerializer.Serialize(disabledPlugins);
        AppDB.AppKV.GetCollection(KVNames.KV_LIB_PLUGINS).Set(KEY_DISABLED_PLUGINS, json);
    }

    private static void NotifyPluginsChanged()
    {
        _pluginsChanged.Emit(true);
    }

    private static PluginFileLoadContext? LoadPluginFile(string pluginFile)
    {
        string extension = Path.GetExtension(pluginFile).ToLowerInvariant();
        return extension switch
        {
            ".zip" => LoadZipPlugin(pluginFile),
            _ => null,
        };
    }

    private static PluginFileLoadContext? LoadZipPlugin(string pluginFile)
    {
        string pluginFileName = Path.GetFileNameWithoutExtension(pluginFile);
        string extractDir = Path.Combine(StorageLocation.LocalCacheFolderPath, "Plugins", pluginFileName);

        string? sourceVersion = FileUtils.GetFileSignature(pluginFile);
        if (string.IsNullOrEmpty(sourceVersion))
        {
            Logger.E(TAG, $"Failed to calculate signature for plugin '{pluginFile}'");
            return null;
        }

        string cacheVersionFile = Path.Combine(extractDir, "CacheVersion.txt");
        if (!VersionMatched(sourceVersion, cacheVersionFile))
        {
            try
            {
                Directory.Delete(extractDir, true);
            }
            catch (DirectoryNotFoundException)
            {
            }
            catch (Exception ex)
            {
                Logger.F(TAG, ex);
                return null;
            }

            try
            {
                Directory.CreateDirectory(extractDir);
                System.IO.Compression.ZipFile.ExtractToDirectory(pluginFile, extractDir);
                File.WriteAllText(cacheVersionFile, sourceVersion);
            }
            catch (Exception ex)
            {
                Logger.F(TAG, ex);
                return null;
            }
        }

        string metaFile = Path.Combine(extractDir, "PluginMeta.json");
        PluginMeta? meta = LoadPluginMeta(metaFile);
        if (meta is null)
        {
            Logger.E(TAG, $"Failed to load PluginMeta.json for plugin '{pluginFile}'");
            return null;
        }

        string[] depFiles = Directory.GetFiles(extractDir, "*.deps.json", SearchOption.TopDirectoryOnly);
        if (depFiles.Length != 1)
        {
            Logger.E(TAG, $"Expected exactly one .deps.json file in plugin '{pluginFile}', but found {depFiles.Length}");
            return null;
        }

        string[] dllFiles = Directory.GetFiles(extractDir, "*.dll", SearchOption.TopDirectoryOnly);
        Dictionary<string, string> assemblies = [];
        foreach (string dllFile in dllFiles)
        {
            string assemblyName = Path.GetFileNameWithoutExtension(dllFile);
            assemblies.Add(assemblyName, dllFile);
        }

        string mainAssemblyName = Path.GetFileName(depFiles[0])[..^10];
        if (!assemblies.TryGetValue(mainAssemblyName, out _))
        {
            Logger.E(TAG, $"Main assembly '{mainAssemblyName}' not found in plugin '{pluginFile}'");
            return null;
        }

        // Load shared assemblies
        List<IXamlMetadataProvider> xamlMetaProviders = [];
        foreach (string assemblyName in meta.SharedAssemblies)
        {
            string assemblyPath = Path.Combine(extractDir, assemblyName + ".dll");
            Assembly assembly;
            try
            {
                assembly = Assembly.LoadFrom(assemblyPath);
            }
            catch (Exception ex)
            {
                Logger.E(TAG, $"Failed to load shared assembly '{assemblyName}' for plugin '{pluginFile}'", ex);
                continue;
            }

            xamlMetaProviders.AddRange(CreateInstancesFromAssembly<IXamlMetadataProvider>(assembly));
            Logger.I(TAG, $"Loaded shared assembly '{assemblyName}' for plugin '{pluginFile}'");
        }

        // Load main assembly
        string mainAssemblyPath = assemblies[mainAssemblyName];
        PluginAssemblyLoader loadContext = new(mainAssemblyPath);
        foreach (string assemblyName in meta.SharedAssemblies)
        {
            loadContext.AddSharedAssemblyName(assemblyName);
        }

        Assembly mainAssembly;
        try
        {
            mainAssembly = loadContext.LoadFromAssemblyPath(mainAssemblyPath);
        }
        catch (Exception ex)
        {
            Logger.E(TAG, ex);
            return null;
        }

        List<IPlugin> plugins = CreateInstancesFromAssembly<IPlugin>(mainAssembly);
        xamlMetaProviders.AddRange(CreateInstancesFromAssembly<IXamlMetadataProvider>(mainAssembly));

        return new()
        {
            AssemblyLoader = loadContext,
            PluginMetadata = meta.Plugins,
            Plugins = plugins,
            XamlMetadataProviders = xamlMetaProviders,
            PluginRootDirectoryPath = extractDir,
            Assemblies = assemblies,
        };
    }

    private static bool VersionMatched(string sourceVersion, string cacheVersionFile)
    {
        string cacheVersion;
        try
        {
            cacheVersion = File.ReadAllText(cacheVersionFile);
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            return false;
        }
        catch (Exception ex)
        {
            Logger.F(TAG, ex);
            return false;
        }

        if (string.IsNullOrEmpty(cacheVersion))
        {
            return false;
        }

        return cacheVersion == sourceVersion;
    }

    private static PluginMeta? LoadPluginMeta(string filePath)
    {
        PluginMetaJsonModel? jsonModel;
        try
        {
            string json = File.ReadAllText(filePath);
            jsonModel = JsonSerializer.Deserialize<PluginMetaJsonModel>(json);
        }
        catch (Exception ex)
        {
            Logger.E(TAG, ex);
            return null;
        }

        if (jsonModel is null)
        {
            return null;
        }

        Dictionary<string, PluginMetaEntry> metadata = new();
        foreach (PluginMetaEntryJsonModel pluginModel in jsonModel.Plugins)
        {
            string? name = pluginModel.Name?.Trim();
            if (string.IsNullOrEmpty(name))
            {
                Logger.E(TAG, $"Missing plugin name in '{filePath}'");
                continue;
            }

            if (!PluginNameRegex().IsMatch(name))
            {
                Logger.E(TAG, $"Invalid plugin name '{name}' in '{filePath}'");
                continue;
            }

            string? version = pluginModel.Version?.Trim();
            if (version is null || !Version.TryParse(version, out _))
            {
                Logger.E(TAG, $"Invalid version '{pluginModel.Version}' for plugin '{name}' in '{filePath}'");
                continue;
            }

            PluginMetaEntry entry = new()
            {
                Version = version,
                Publisher = pluginModel.Publisher?.Trim() ?? string.Empty,
                Description = pluginModel.Description?.Trim() ?? string.Empty,
            };

            if (!metadata.TryAdd(name, entry))
            {
                Logger.E(TAG, $"Duplicated plugin '{name}' in '{filePath}'");
            }
        }

        return new()
        {
            Plugins = metadata,
            SharedAssemblies = jsonModel.SharedAssemblies,
        };
    }

    private static List<T> CreateInstancesFromAssembly<T>(Assembly assembly) where T : class
    {
        List<Type> types;
        try
        {
            types = [.. assembly
                .GetTypes()
                .Where(t => typeof(T).IsAssignableFrom(t) && !t.IsAbstract)];
        }
        catch (Exception ex)
        {
            Logger.E(TAG, ex);
            return [];
        }

        List<T> instances = [];
        foreach (Type type in types)
        {
            T instance;
            try
            {
                instance = (T)Activator.CreateInstance(type)!;
            }
            catch (Exception ex)
            {
                Logger.E(TAG, ex);
                continue;
            }

            instances.Add(instance);
        }

        return instances;
    }

    [GeneratedRegex(@"^[a-zA-Z0-9_]+$")]
    private static partial Regex PluginNameRegex();

    private static string? GetPluginName(IPlugin plugin)
    {
        try
        {
            return plugin.Name;
        }
        catch (Exception ex)
        {
            Logger.E(TAG, $"Failed to read the name of plugin type '{plugin.GetType().FullName}'", ex);
            return null;
        }
    }

    private class PluginMeta
    {
        public required Dictionary<string, PluginMetaEntry> Plugins { get; set; }
        public List<string> SharedAssemblies { get; set; } = [];
    }

    private class PluginMetaJsonModel
    {
        [JsonPropertyName("Plugins")]
        public List<PluginMetaEntryJsonModel> Plugins { get; set; } = [];

        [JsonPropertyName("SharedAssemblies")]
        public List<string> SharedAssemblies { get; set; } = [];
    }

    private class PluginMetaEntryJsonModel
    {
        [JsonPropertyName("Name")]
        public string? Name { get; set; }

        [JsonPropertyName("Version")]
        public string? Version { get; set; }

        [JsonPropertyName("Publisher")]
        public string? Publisher { get; set; }

        [JsonPropertyName("Description")]
        public string? Description { get; set; }
    }
}
