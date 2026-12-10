// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Reflection;
using System.Runtime.Loader;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Core;

/// <summary>A non-fatal problem found while discovering plugins.</summary>
/// <param name="Path">The file or folder that was rejected.</param>
/// <param name="Message">A human-readable explanation (never contains secrets).</param>
public sealed record PluginLoadDiagnostic(string Path, string Message);

/// <summary>Discovers external plugins (<see cref="ISignaturePlugin"/> / <see cref="ITimestampPlugin"/>) from assemblies or a plugins directory.</summary>
/// <remarks>
/// <para>Deployment layout (recommended): one folder per plugin under the host's <c>plugins/</c> directory,
/// containing the plugin DLL and any private dependencies:</para>
/// <code>
/// plugins/
///   remote-sign/
///     P7mLinuxToolbox.Plugin.Example.dll
///     SomePrivateDependency.dll
/// </code>
/// <para>Top-level <c>*.dll</c> files are still loaded for backward compatibility.</para>
/// <para>Each folder is loaded in its own collectible <see cref="AssemblyLoadContext"/>. Assemblies owned by
/// the host (plugin contracts, Core, Avalonia, CommunityToolkit.Mvvm, and the BCL/runtime) always resolve to the host
/// copy; everything else is probed in the plugin folder first and then falls back to the host application.
/// This lets a plugin both ship private dependencies and use any assembly already available to the host.</para>
/// <para>A plugin assembly must report the same informational version (release version, without
/// <c>+build</c> metadata) as the host's <c>P7mLinuxToolbox.PluginContracts</c>. Mismatches are discarded and reported
/// through <see cref="PluginLoadDiagnostic"/>. The contracts version is independent from the app version.</para>
/// <para>No plugin ships in this repository.</para>
/// </remarks>
public static class PluginLoader
{
    /// <summary>The plugin contracts release version plugins must match (informational version without build metadata).</summary>
    public static string HostVersion { get; } = NormalizeInformationalVersion(
        typeof(ISignaturePlugin).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    /// <summary>Compatibility gate for plugins: the <c>P7mLinuxToolbox.PluginContracts</c> version (independent from app version).</summary>
    public static string ContractsVersion => HostVersion;

    /// <summary>Loads signature plugins from <paramref name="directory"/>: one subfolder per plugin, plus legacy top-level <c>*.dll</c> files.</summary>
    public static IReadOnlyList<ISignaturePlugin> LoadFromDirectory(string directory) =>
        LoadFromDirectory(directory, onDiagnostic: null);

    /// <summary>Loads signature plugins from <paramref name="directory"/> and reports rejected plugins through <paramref name="onDiagnostic"/>.</summary>
    public static IReadOnlyList<ISignaturePlugin> LoadFromDirectory(
        string directory,
        Action<PluginLoadDiagnostic>? onDiagnostic) =>
        LoadFromDirectory(directory, onDiagnostic, IsHostCompatible);

    internal static IReadOnlyList<ISignaturePlugin> LoadFromDirectory(
        string directory,
        Action<PluginLoadDiagnostic>? onDiagnostic,
        Func<Assembly, bool> isCompatible) =>
        LoadFromDirectory(directory, onDiagnostic, isCompatible, static a => GetPluginTypes(a, typeof(ISignaturePlugin)), static (t, _) => (ISignaturePlugin?)Activator.CreateInstance(t));

    /// <summary>Loads timestamp plugins from <paramref name="directory"/>.</summary>
    public static IReadOnlyList<ITimestampPlugin> LoadTimestampPluginsFromDirectory(string directory) =>
        LoadTimestampPluginsFromDirectory(directory, onDiagnostic: null);

    /// <summary>Loads timestamp plugins from <paramref name="directory"/> and reports rejected plugins through <paramref name="onDiagnostic"/>.</summary>
    public static IReadOnlyList<ITimestampPlugin> LoadTimestampPluginsFromDirectory(
        string directory,
        Action<PluginLoadDiagnostic>? onDiagnostic) =>
        LoadTimestampPluginsFromDirectory(directory, onDiagnostic, IsHostCompatible);

    internal static IReadOnlyList<ITimestampPlugin> LoadTimestampPluginsFromDirectory(
        string directory,
        Action<PluginLoadDiagnostic>? onDiagnostic,
        Func<Assembly, bool> isCompatible) =>
        LoadFromDirectory(directory, onDiagnostic, isCompatible, static a => GetPluginTypes(a, typeof(ITimestampPlugin)), static (t, _) => (ITimestampPlugin?)Activator.CreateInstance(t));

    internal static IReadOnlyList<TPlugin> LoadFromDirectory<TPlugin>(
        string directory,
        Action<PluginLoadDiagnostic>? onDiagnostic,
        Func<Assembly, bool> isCompatible,
        Func<Assembly, IReadOnlyList<Type>> getTypes,
        Func<Type, Assembly, TPlugin?> factory)
        where TPlugin : class
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("The plugins directory cannot be empty.", nameof(directory));

        if (!Directory.Exists(directory))
            return [];

        var plugins = new List<TPlugin>();

        // Preferred layout: one isolated load context per plugin folder.
        foreach (var folder in Directory.EnumerateDirectories(directory).OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            LoadFolder(folder, plugins, onDiagnostic, isCompatible, getTypes, factory);

        // Backward compatibility: loose DLLs directly under plugins/.
        foreach (var dll in Directory.EnumerateFiles(directory, "*.dll", SearchOption.TopDirectoryOnly))
            LoadLooseDll(dll, Path.GetDirectoryName(Path.GetFullPath(dll))!, plugins, onDiagnostic, isCompatible, getTypes, factory);

        return plugins;
    }

    /// <summary>Instantiates signature plugins exported by an already-loaded assembly (used by tests and hosts).</summary>
    /// <remarks>Version enforcement only applies to directory/deployment loading; in-process assemblies are trusted.</remarks>
    public static IReadOnlyList<ISignaturePlugin> LoadFromAssembly(System.Reflection.Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return Instantiate(assembly, GetPluginTypes(assembly, typeof(ISignaturePlugin)), static (t, _) => (ISignaturePlugin?)Activator.CreateInstance(t));
    }

    /// <summary>Instantiates timestamp plugins exported by an already-loaded assembly (used by tests and hosts).</summary>
    public static IReadOnlyList<ITimestampPlugin> LoadTimestampPluginsFromAssembly(System.Reflection.Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return Instantiate(assembly, GetPluginTypes(assembly, typeof(ITimestampPlugin)), static (t, _) => (ITimestampPlugin?)Activator.CreateInstance(t));
    }

    /// <summary>Normalizes an informational version by dropping <c>+build</c> metadata (e.g., <c>0.3.0+abc</c> → <c>0.3.0</c>).</summary>
    internal static string NormalizeInformationalVersion(string? informationalVersion)
    {
        if (string.IsNullOrWhiteSpace(informationalVersion))
            return "0.0.0";
        var plus = informationalVersion.IndexOf('+');
        return (plus >= 0 ? informationalVersion[..plus] : informationalVersion).Trim();
    }

    /// <summary>Whether an assembly reports the same release version as the host contract.</summary>
    internal static bool IsHostCompatible(Assembly assembly)
    {
        var version = NormalizeInformationalVersion(
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
        return string.Equals(version, HostVersion, StringComparison.OrdinalIgnoreCase);
    }

    private static void LoadFolder<TPlugin>(
        string folder,
        List<TPlugin> plugins,
        Action<PluginLoadDiagnostic>? onDiagnostic,
        Func<Assembly, bool> isCompatible,
        Func<Assembly, IReadOnlyList<Type>> getTypes,
        Func<Type, Assembly, TPlugin?> factory)
        where TPlugin : class
    {
        var context = new PluginLoadContext(folder);
        foreach (var dll in Directory.EnumerateFiles(folder, "*.dll", SearchOption.TopDirectoryOnly)
                     .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            LoadIntoContext(context, dll, plugins, onDiagnostic, isCompatible, getTypes, factory);
        }
    }

    private static void LoadLooseDll<TPlugin>(
        string dll,
        string folder,
        List<TPlugin> plugins,
        Action<PluginLoadDiagnostic>? onDiagnostic,
        Func<Assembly, bool> isCompatible,
        Func<Assembly, IReadOnlyList<Type>> getTypes,
        Func<Type, Assembly, TPlugin?> factory)
        where TPlugin : class
    {
        var context = new PluginLoadContext(folder);
        LoadIntoContext(context, dll, plugins, onDiagnostic, isCompatible, getTypes, factory);
    }

    private static void LoadIntoContext<TPlugin>(
        PluginLoadContext context,
        string dll,
        List<TPlugin> plugins,
        Action<PluginLoadDiagnostic>? onDiagnostic,
        Func<Assembly, bool> isCompatible,
        Func<Assembly, IReadOnlyList<Type>> getTypes,
        Func<Type, Assembly, TPlugin?> factory)
        where TPlugin : class
    {
        // Never load a second copy of a host-owned assembly: the runtime must see exactly one
        // Core/Avalonia/toolkit instance. Dependency resolution already routes these names back
        // to the host, so skip them during the eager scan too.
        if (PluginLoadContext.IsHostOwned(Path.GetFileNameWithoutExtension(dll)))
            return;

        System.Reflection.Assembly assembly;
        try
        {
            assembly = context.LoadFromAssemblyPath(Path.GetFullPath(dll));
        }
        catch (BadImageFormatException)
        {
            // Native or otherwise non-managed file: ignore silently, it is not a plugin.
            return;
        }
        catch (Exception ex)
        {
            Report(onDiagnostic, dll, $"cannot load: {ex.Message}");
            return;
        }

        var types = getTypes(assembly);
        if (types.Count == 0)
            return; // A private dependency, not a plugin entry point.

        if (!isCompatible(assembly))
        {
            var actual = NormalizeInformationalVersion(
                assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
            Report(onDiagnostic, dll, $"contract version mismatch: plugin {actual}, host contracts {HostVersion}");
            return;
        }

        foreach (var plugin in Instantiate(assembly, types, factory))
        {
            plugins.Add(plugin);
            if (plugin is ISignaturePlugin signaturePlugin)
                CheckLocalization(signaturePlugin, Path.GetDirectoryName(Path.GetFullPath(dll))!, dll, onDiagnostic);
        }
    }

    /// <summary>Warns when a plugin declares localization but ships nothing usable: an empty language
    /// list, or a <c>locale/</c> folder missing a file for a declared language. The plugin still loads.</summary>
    private static void CheckLocalization(
        ISignaturePlugin plugin,
        string folder,
        string dll,
        Action<PluginLoadDiagnostic>? onDiagnostic)
    {
        IReadOnlyList<string>? supported;
        try
        {
            supported = (plugin as IPluginLocalization)?.SupportedLanguages;
        }
        catch
        {
            return; // Never let metadata probing break plugin loading.
        }
        if (supported is null)
            return; // Legacy plugin: no localization metadata, no warning.

        if (supported.Count == 0)
        {
            Report(onDiagnostic, dll, $"localization: plugin '{plugin.Id}' declares no supported languages; provide at least one.");
            return;
        }

        List<string> missing;
        try
        {
            missing = supported
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(l => l.Trim().ToLowerInvariant())
                .Distinct()
                .Where(lang => !File.Exists(Path.Combine(folder, "locale", $"{lang}.json")))
                .ToList();
        }
        catch
        {
            return;
        }
        if (missing.Count > 0)
            Report(onDiagnostic, dll, $"localization: plugin '{plugin.Id}' is missing locale file(s): {string.Join(", ", missing)}.");
    }

    private static List<Type> GetPluginTypes(System.Reflection.Assembly assembly, Type pluginType)
    {
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            // Tolerate assemblies with unloadable types (e.g., a plugin view needing a framework
            // the host does not reference): skip what cannot load, keep what can.
            types = ex.Types.Where(t => t is not null).ToArray()!;
        }
        catch
        {
            return [];
        }

        return types
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                        && pluginType.IsAssignableFrom(t)
                        && t.GetConstructor(Type.EmptyTypes) is not null)
            .ToList();
    }

    private static List<TPlugin> Instantiate<TPlugin>(System.Reflection.Assembly assembly, IReadOnlyList<Type> types, Func<Type, Assembly, TPlugin?> factory)
        where TPlugin : class
    {
        var result = new List<TPlugin>();
        foreach (var type in types)
        {
            try
            {
                if (factory(type, assembly) is TPlugin plugin)
                    result.Add(plugin);
            }
            catch
            {
                // Skip misbehaving plugin constructors.
            }
        }

        return result;
    }

    private static void Report(Action<PluginLoadDiagnostic>? onDiagnostic, string path, string message) =>
        onDiagnostic?.Invoke(new PluginLoadDiagnostic(path, message));

    /// <summary>Isolated load context: host-owned assemblies come from the host, everything else probes the plugin folder.</summary>
    private sealed class PluginLoadContext : AssemblyLoadContext
    {
        private readonly string _folder;

        public PluginLoadContext(string folder)
            : base(name: Path.GetFileName(folder), isCollectible: true)
        {
            _folder = folder;
        }

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            var name = assemblyName.Name;
            if (string.IsNullOrEmpty(name) || IsHostOwned(name))
                return null; // Fall back to the host's default context.

            var candidate = Path.Combine(_folder, name + ".dll");
            return File.Exists(candidate) ? LoadFromAssemblyPath(candidate) : null;
        }

        /// <summary>Assemblies that must have a single copy in the process, provided by the host.</summary>
        internal static bool IsHostOwned(string name)
        {
            // Contract, UI toolkit and MVVM toolkit: the host owns these types.
            if (name is "P7mLinuxToolbox.PluginContracts" or "P7mLinuxToolbox.Core" or "CommunityToolkit.Mvvm")
                return true;
            if (name == "Avalonia" || name.StartsWith("Avalonia.", StringComparison.Ordinal))
                return true;

            // BCL/runtime: never load a private copy, or the plugin gets duplicate core types.
            if (name is "System" or "mscorlib" or "netstandard" or "Microsoft.CSharp")
                return true;
            if (name.StartsWith("System.", StringComparison.Ordinal))
                return true;
            if (name.StartsWith("Microsoft.Win32.", StringComparison.Ordinal))
                return true;

            // Anything else may be a private plugin dependency; otherwise the host fallback applies.
            return false;
        }
    }
}
