// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Tests;

/// <summary>Fake remote signer that signs locally: proves the plugin host contract without any HTTPS service.</summary>
internal sealed class FakeRemoteSigner : IRemoteSigner
{
    private readonly RSA _key;

    public FakeRemoteSigner(X509Certificate2 certificate, RSA key)
    {
        Certificate = certificate;
        Chain = [];
        _key = key;
    }

    public X509Certificate2 Certificate { get; }

    public IReadOnlyList<X509Certificate2> Chain { get; }

    public ValueTask<byte[]> SignAsync(RemoteSignRequest request, CancellationToken cancellationToken = default)
    {
        var signature = _key.SignHash(
            SHA256.HashData(request.DataToSign),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        return ValueTask.FromResult(signature);
    }
}

internal sealed class FakeSignaturePlugin : ISignaturePlugin
{
    public string Id => "fake-test";

    public string DisplayName => "Fake Test Plugin";

    public string Description => "In-memory test plugin (no network).";

    public ValueTask<IRemoteSigner> ConnectAsync(IReadOnlyDictionary<string, string?> options, PluginPromptHandler? prompt = null, CancellationToken cancellationToken = default)
    {
        var key = RSA.Create(2048);
        var req = new CertificateRequest("CN=Fake Plugin", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));
        var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        IRemoteSigner signer = new FakeRemoteSigner(cert, key);
        return ValueTask.FromResult(signer);
    }
}

public sealed class PluginSystemTests
{
    [Fact]
    public async Task Plugin_loader_discovers_fake_plugin()
    {
        var plugins = PluginLoader.LoadFromAssembly(typeof(FakeSignaturePlugin).Assembly);
        Assert.Contains(plugins, p => p.Id == "fake-test");
    }

    [Fact]
    public void Host_version_ignores_build_metadata()
    {
        Assert.Equal("0.3.0", PluginLoader.NormalizeInformationalVersion("0.3.0+abc123"));
        Assert.Equal("0.3.0", PluginLoader.NormalizeInformationalVersion("0.3.0"));
        Assert.Equal("0.3.0-alpha", PluginLoader.NormalizeInformationalVersion("0.3.0-alpha+abc123"));
    }

    [Fact]
    public void Plugin_version_must_match_contracts_informational_version()
    {
        Assert.True(PluginLoader.IsHostCompatible(DynamicAssemblyWithVersion(PluginLoader.HostVersion + "+build")));
        Assert.False(PluginLoader.IsHostCompatible(DynamicAssemblyWithVersion("0.0.1")));
        Assert.Equal(PluginLoader.HostVersion, PluginLoader.ContractsVersion);
    }

    [Fact]
    public void Plugin_loader_discovers_plugin_in_per_plugin_subfolder()
    {
        var root = CreatePluginFolderCopy("fake-test");
        try
        {
            var diagnostics = new List<PluginLoadDiagnostic>();
            var plugins = PluginLoader.LoadFromDirectory(root, diagnostics.Add);

            Assert.Contains(plugins, p => p.Id == "fake-test");
            Assert.DoesNotContain(diagnostics, d => d.Message.Contains("version mismatch", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            TryDelete(root);
        }
    }

    [Fact]
    public void Plugin_loader_uses_host_core_when_a_copy_ships_in_the_plugin_folder()
    {
        var root = CreatePluginFolderCopy("fake-test");
        try
        {
            var core = typeof(PluginLoader).Assembly.Location;
            File.Copy(core, Path.Combine(root, "fake-test", Path.GetFileName(core)));

            var plugins = PluginLoader.LoadFromDirectory(root, _ => { });
            var plugin = Assert.Single(plugins, p => p.Id == "fake-test");

            var context = AssemblyLoadContext.GetLoadContext(plugin.GetType().Assembly);
            Assert.NotNull(context);
            Assert.DoesNotContain(context.Assemblies, a => a.GetName().Name == "P7mLinuxToolbox.Core");
            Assert.DoesNotContain(context.Assemblies, a => a.GetName().Name == "P7mLinuxToolbox.PluginContracts");
        }
        finally
        {
            TryDelete(root);
        }
    }

    [Fact]
    public void Plugin_loader_discards_version_mismatch_and_reports_it()
    {
        var root = CreatePluginFolderCopy("fake-test");
        try
        {
            var diagnostics = new List<PluginLoadDiagnostic>();
            var plugins = PluginLoader.LoadFromDirectory(root, diagnostics.Add, _ => false);

            Assert.DoesNotContain(plugins, p => p.Id == "fake-test");
            Assert.Contains(diagnostics, d => d.Message.Contains("contract version mismatch", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            TryDelete(root);
        }
    }

    [Fact]
    public async Task Remote_signer_signs_cades_pades_xades_and_verifies()
    {
        var plugin = new FakeSignaturePlugin();
        var remote = await plugin.ConnectAsync(new Dictionary<string, string?>());
        using var anchor = TestCertificates.PublicCopy(remote.Certificate);

        // CAdES
        var cades = new CadesOperations();
        var cadesSigned = await cades.SignAsync(new CadesSignOptions(
            Content: "via plugin"u8.ToArray(),
            RemoteSigner: remote));
        var cadesReport = await cades.VerifyAsync(new CadesVerifyOptions(
            Signature: cadesSigned.Signature,
            TrustAnchors: [anchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(cadesReport.Signers).Indication);

        // PAdES
        var pades = new PadesOperations();
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj\n<< >>\nendobj\ntrailer\n<< /Root 1 0 R >>\n");
        var padesSigned = await pades.SignAsync(new PadesSignOptions(
            PdfDocument: MakeMinimalPdf(),
            RemoteSigner: remote));
        var padesReport = await pades.VerifyAsync(new PadesVerifyOptions(
            PdfDocument: padesSigned.SignedPdf,
            TrustAnchors: [anchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(padesReport.Signers).Indication);

        // XAdES
        var xades = new XadesOperations();
        var xadesSigned = await xades.SignAsync(new XadesSignOptions(
            Content: "<doc>plugin</doc>"u8.ToArray(),
            RemoteSigner: remote));
        var xadesReport = await xades.VerifyAsync(new XadesVerifyOptions(
            SignedXml: xadesSigned.SignedXml,
            TrustAnchors: [anchor]));
        Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(xadesReport.Signers).Indication);
    }

    private static Assembly DynamicAssemblyWithVersion(string version)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("VersionProbe" + Guid.NewGuid().ToString("N")),
            AssemblyBuilderAccess.Run);
        var ctor = typeof(AssemblyInformationalVersionAttribute).GetConstructor([typeof(string)])!;
        assembly.SetCustomAttribute(new CustomAttributeBuilder(ctor, [version]));
        return assembly;
    }

    private static string CreatePluginFolderCopy(string folderName)
    {
        var root = Path.Combine(Path.GetTempPath(), "p7m-plugins-" + Guid.NewGuid().ToString("N"));
        var folder = Path.Combine(root, folderName);
        Directory.CreateDirectory(folder);
        var source = typeof(FakeSignaturePlugin).Assembly.Location;
        File.Copy(source, Path.Combine(folder, Path.GetFileName(source)));
        return root;
    }

    private static void TryDelete(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch
        {
            // Best-effort cleanup: a collectible load context may still hold the file.
        }
    }

    private static byte[] MakeMinimalPdf()
    {
        var sb = new StringBuilder();
        var offsets = new List<int>();
        sb.Append("%PDF-1.4\n");
        void Obj(int id, string body) { offsets.Add(sb.Length); sb.Append($"{id} 0 obj\n{body}\nendobj\n"); }
        Obj(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Obj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] >>");
        var xref = sb.Length;
        sb.Append($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(sb.ToString());
    }
}
