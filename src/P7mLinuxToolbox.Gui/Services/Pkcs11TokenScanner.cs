// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.Services;

/// <summary>Probes a small set of known software PKCS#11 modules (SoftHSM first) for initialized tokens.</summary>
/// <remarks>Enumeration is read-only and never logs in, so no PIN is needed. Modules that cannot be
/// loaded are skipped; an explicitly configured module reports its error in the result instead.</remarks>
public sealed class Pkcs11TokenScanner : IPkcs11TokenScanner
{
    private readonly IPkcs11TokenProvider _provider;

    public Pkcs11TokenScanner(IPkcs11TokenProvider? provider = null)
        => _provider = provider ?? new Pkcs11TokenProvider();

    public async Task<SoftwareTokenScanResult> ScanAsync(string? preferredModule, CancellationToken cancellationToken = default)
    {
        var tokens = new List<DetectedSoftwareToken>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? error = null;

        foreach (var (module, isExplicit, exists) in CandidateModules(preferredModule))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!exists)
            {
                // Auto-discovered paths are best-effort; a configured module that is
                // missing is worth reporting so the user can fix the path (or browse for the DLL).
                if (isExplicit)
                    error ??= $"PKCS#11 module not found: {module}";
                continue;
            }

            try
            {
                var found = await Task.Run(
                    () => _provider.ListAsync(module, cancellationToken).AsTask(),
                    cancellationToken).ConfigureAwait(false);

                foreach (var token in found)
                {
                    var detected = new DetectedSoftwareToken(
                        module,
                        token.SlotId,
                        token.Label,
                        token.Manufacturer,
                        token.Model,
                        token.SerialNumber);
                    if (seen.Add(SoftwareTokenIdentity.SyntheticAtr(detected)))
                        tokens.Add(detected);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (isExplicit)
                    error ??= $"{Path.GetFileName(module)}: {ex.Message}";
            }
        }

        return new SoftwareTokenScanResult(tokens, error);
    }

    /// <summary>Configured module first, then $P7M_PKCS11_LIBRARY, then the usual SoftHSM install paths.</summary>
    /// <remarks>Explicit modules are yielded even when missing so the caller can report a
    /// "file not found" error; auto-discovered paths are yielded only when present.</remarks>
    private static IEnumerable<(string Module, bool IsExplicit, bool Exists)> CandidateModules(string? preferredModule)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var path in ExplicitModules(preferredModule))
        {
            if (string.IsNullOrWhiteSpace(path))
                continue;
            string full;
            try
            {
                full = Path.GetFullPath(path);
            }
            catch (Exception)
            {
                full = path;
            }
            if (seen.Add(full))
                yield return (full, true, File.Exists(full));
        }

        foreach (var path in KnownSoftHsmModules())
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                continue;

            var canonical = Canonicalize(path);
            if (seen.Add(canonical))
                yield return (canonical, false, true);
        }
    }

    private static IEnumerable<string> ExplicitModules(string? preferredModule)
    {
        if (!string.IsNullOrWhiteSpace(preferredModule))
            yield return preferredModule;

        var fromEnvironment = Environment.GetEnvironmentVariable("P7M_PKCS11_LIBRARY");
        if (!string.IsNullOrWhiteSpace(fromEnvironment)
            && !string.Equals(fromEnvironment, preferredModule, StringComparison.Ordinal))
            yield return fromEnvironment;
    }

    private static IEnumerable<string> KnownSoftHsmModules()
    {
        if (OperatingSystem.IsLinux())
        {
            yield return "/usr/lib/softhsm/libsofthsm2.so";
            yield return "/usr/lib/x86_64-linux-gnu/softhsm/libsofthsm2.so";
            yield return "/usr/lib/aarch64-linux-gnu/softhsm/libsofthsm2.so";
            yield return "/usr/lib64/pkcs11/libsofthsm2.so";
            yield return "/usr/lib64/softhsm/libsofthsm2.so";
            yield return "/usr/local/lib/softhsm/libsofthsm2.so";
            foreach (var extra in ConfSiblingModules("libsofthsm2.so"))
                yield return extra;
            foreach (var extra in FindOnPath("libsofthsm2.so"))
                yield return extra;
        }
        else if (OperatingSystem.IsWindows())
        {
            foreach (var dir in WindowsSoftHsmDirs())
            {
                yield return Path.Combine(dir, "lib", "softhsm2-x64.dll");
                yield return Path.Combine(dir, "lib", "softhsm2.dll");
                yield return Path.Combine(dir, "softhsm2-x64.dll");
                yield return Path.Combine(dir, "softhsm2.dll");
            }
            foreach (var extra in ConfSiblingModules("softhsm2-x64.dll", "softhsm2.dll"))
                yield return extra;
            foreach (var extra in FindOnPath("softhsm2-x64.dll", "softhsm2.dll"))
                yield return extra;
        }
        else if (OperatingSystem.IsMacOS())
        {
            yield return "/usr/local/lib/softhsm/libsofthsm2.so";
            yield return "/opt/homebrew/lib/softhsm/libsofthsm2.so";
            foreach (var extra in ConfSiblingModules("libsofthsm2.so"))
                yield return extra;
            foreach (var extra in FindOnPath("libsofthsm2.so"))
                yield return extra;
        }
    }

    /// <summary>Default install folders plus the location recorded by the SoftHSM installer, if any.</summary>
    private static IEnumerable<string> WindowsSoftHsmDirs()
    {
        foreach (var programFiles in new[]
                 {
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
                 })
        {
            if (!string.IsNullOrWhiteSpace(programFiles))
                yield return Path.Combine(programFiles, "SoftHSM2");
        }

        foreach (var dir in SoftHsmInstallLocationsFromRegistry())
            yield return dir;
    }

    /// <summary>Reads the SoftHSM install folder from the Windows Uninstall registry (MSI installs).</summary>
    /// <remarks>Only meaningful on Windows; anything unexpected yields nothing instead of failing the scan.</remarks>
    private static IEnumerable<string> SoftHsmInstallLocationsFromRegistry()
    {
        if (!OperatingSystem.IsWindows())
            yield break;

        const string uninstallPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        {
            // A 32-bit install on 64-bit Windows registers under the 32-bit view.
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                List<string>? found = null;
                try
                {
                    using var root = RegistryKey.OpenBaseKey(hive, view);
                    using var uninstall = root.OpenSubKey(uninstallPath);
                    if (uninstall is null)
                        continue;
                    found = [];
                    foreach (var name in uninstall.GetSubKeyNames())
                    {
                        try
                        {
                            using var key = uninstall.OpenSubKey(name);
                            var display = key?.GetValue("DisplayName") as string;
                            if (display is not null
                                && display.Contains("softhsm", StringComparison.OrdinalIgnoreCase)
                                && key?.GetValue("InstallLocation") is string location
                                && !string.IsNullOrWhiteSpace(location))
                            {
                                found.Add(location);
                            }
                        }
                        catch (Exception)
                        {
                            // One unreadable entry must not hide the others.
                        }
                    }
                }
                catch (Exception)
                {
                    // Registry unavailable: fall back to the well-known folders.
                    continue;
                }

                if (found is not null)
                {
                    foreach (var dir in found)
                        yield return dir;
                }
            }
        }
    }

    /// <summary>Looks for module files next to the SOFTHSM2_CONF config (portable installs).</summary>
    private static IEnumerable<string> ConfSiblingModules(params string[] fileNames)
    {
        var conf = Environment.GetEnvironmentVariable("SOFTHSM2_CONF");
        if (string.IsNullOrWhiteSpace(conf))
            yield break;

        string? dir;
        try
        {
            dir = Path.GetDirectoryName(Path.GetFullPath(conf));
        }
        catch (Exception)
        {
            yield break;
        }
        if (string.IsNullOrWhiteSpace(dir))
            yield break;

        var roots = new List<string> { dir };
        foreach (var relative in new[] { "..", Path.Combine("..", "lib") })
        {
            try
            {
                roots.Add(Path.GetFullPath(Path.Combine(dir, relative)));
            }
            catch (Exception)
            {
                // Ignore roots we cannot normalize.
            }
        }

        foreach (var root in roots)
        {
            foreach (var name in fileNames)
            {
                var candidate = Path.Combine(root, name);
                if (File.Exists(candidate))
                    yield return candidate;
            }
        }
    }

    /// <summary>Looks for module files on PATH (covers the portable ZIP setup, which adds its lib folder).</summary>
    private static IEnumerable<string> FindOnPath(params string[] fileNames)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path))
            yield break;

        foreach (var raw in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string dir;
            try
            {
                dir = Path.GetFullPath(raw.Trim().Trim('"'));
            }
            catch (Exception)
            {
                continue;
            }
            foreach (var name in fileNames)
            {
                var candidate = Path.Combine(dir, name);
                if (File.Exists(candidate))
                    yield return candidate;
            }
        }
    }

    private static string Canonicalize(string path)
    {
        try
        {
            var target = new FileInfo(path).ResolveLinkTarget(returnFinalTarget: true);
            return target?.FullName ?? Path.GetFullPath(path);
        }
        catch (Exception)
        {
            return Path.GetFullPath(path);
        }
    }
}

/// <summary>Display and identity helpers for software tokens.</summary>
public static class SoftwareTokenIdentity
{
    /// <summary>Human-readable list label, e.g. <c>SoftHSM · P7mTest</c> (data, not localized UI text).</summary>
    public static string DisplayName(DetectedSoftwareToken token)
    {
        var moduleName = Path.GetFileNameWithoutExtension(token.ModulePath);
        var kind = moduleName.Contains("softhsm", StringComparison.OrdinalIgnoreCase)
            ? "SoftHSM"
            : moduleName;
        var label = string.IsNullOrWhiteSpace(token.Label)
            ? $"slot {token.SlotId}"
            : token.Label;
        return $"{kind} · {label}";
    }

    /// <summary>
    /// Stable synthetic identifier used in place of a smart-card ATR. The <c>0F</c> prefix keeps it
    /// recognizably distinct from ISO 7816 ATRs, which start with <c>3B</c> or <c>3F</c>.
    /// </summary>
    public static string SyntheticAtr(DetectedSoftwareToken token)
    {
        var identity = string.Join(
            '\n',
            token.ModulePath,
            token.SerialNumber,
            token.Label,
            token.SlotId.ToString(CultureInfo.InvariantCulture));
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(identity));
        return "0F" + Convert.ToHexString(hash)[..14];
    }
}
