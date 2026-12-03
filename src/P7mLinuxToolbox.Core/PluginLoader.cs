// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Reflection;
using System.Runtime.Loader;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Core;

/// <summary>Discovers external signature plugins (<see cref="ISignaturePlugin"/>) from assemblies or a plugins directory.</summary>
/// <remarks>Plugins are loaded in isolated <see cref="AssemblyLoadContext"/> instances when loaded from disk. No plugin ships in this repository.</remarks>
public static class PluginLoader
{
    /// <summary>Loads plugins from all managed assemblies in <paramref name="directory"/> (non-recursive, *.dll).</summary>
    public static IReadOnlyList<ISignaturePlugin> LoadFromDirectory(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("The plugins directory cannot be empty.", nameof(directory));

        if (!Directory.Exists(directory))
            return [];

        var plugins = new List<ISignaturePlugin>();
        foreach (var dll in Directory.EnumerateFiles(directory, "*.dll", SearchOption.TopDirectoryOnly))
        {
            try
            {
                var context = new AssemblyLoadContext(Path.GetFileNameWithoutExtension(dll), isCollectible: true);
                var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(dll));
                plugins.AddRange(Instantiate(assembly));
            }
            catch
            {
                // Skip unloadable files: a broken plugin must never break host startup.
            }
        }

        return plugins;
    }

    /// <summary>Instantiates plugins exported by an already-loaded assembly (used by tests and hosts).</summary>
    public static IReadOnlyList<ISignaturePlugin> LoadFromAssembly(System.Reflection.Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return Instantiate(assembly);
    }

    private static IReadOnlyList<ISignaturePlugin> Instantiate(System.Reflection.Assembly assembly)
    {
        var result = new List<ISignaturePlugin>();
        Type pluginType = typeof(ISignaturePlugin);
        // Tolerate assemblies with unloadable types (e.g., a plugin view needing Avalonia
        // in a host that does not reference it): skip what cannot load, keep what can.
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types.Where(t => t is not null).ToArray()!;
        }
        foreach (var type in types)
        {
            if (type.IsAbstract || type.IsInterface)
                continue;
            if (!pluginType.IsAssignableFrom(type))
                continue;
            if (type.GetConstructor(Type.EmptyTypes) is null)
                continue;
            try
            {
                if (Activator.CreateInstance(type) is ISignaturePlugin plugin)
                    result.Add(plugin);
            }
            catch
            {
                // Skip misbehaving plugin constructors.
            }
        }

        return result;
    }
}
