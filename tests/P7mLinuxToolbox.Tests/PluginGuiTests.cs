// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;
using P7mLinuxToolbox.Gui.ViewModels;

namespace P7mLinuxToolbox.Tests;

internal sealed class FakeGuiRemoteSigner : IRemoteSigner
{
    private readonly RSA _key;

    public FakeGuiRemoteSigner(X509Certificate2 certificate, RSA key)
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

internal sealed class FakeGuiPlugin : ISignaturePlugin, IPluginAuthRequirements
{
    private readonly RSA _key = RSA.Create(2048);
    private readonly X509Certificate2 _cert;

    public FakeGuiPlugin()
    {
        var req = new CertificateRequest("CN=Fake GUI Plugin", _key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, false));
        _cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    public string Id => "fake-gui";
    public string DisplayName => "Fake GUI Plugin";
    public string Description => "In-memory GUI test plugin.";
    public PluginAuthKind AuthKind => PluginAuthKind.UsernamePasswordOtp;
    public IReadOnlyDictionary<string, string?>? ReceivedOptions { get; private set; }
    public X509Certificate2 Certificate => _cert;

    public ValueTask<IRemoteSigner> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default)
    {
        ReceivedOptions = options;
        IRemoteSigner signer = new FakeGuiRemoteSigner(_cert, _key);
        return ValueTask.FromResult(signer);
    }
}

internal sealed class FakeCustomViewPlugin : ISignaturePlugin, ISignaturePluginViewProvider
{
    public string Id => "fake-custom-view";
    public string DisplayName => "Fake Custom View Plugin";
    public string Description => "Plugin with a non-Avalonia view object (headless-safe).";
    public string PluginId => Id;

    public object CreateConfigurationView() => new object();

    public ValueTask<IRemoteSigner> ConnectAsync(
        IReadOnlyDictionary<string, string?> options,
        PluginPromptHandler? prompt = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Custom view plugin is view-only in this test.");
}

public sealed class PluginGuiTests
{
    [Fact]
    public void Method_selector_lists_builtins_and_plugins_with_standard_auth_view()
    {
        using var culture = new UiCultureScope("en");
        var plugin = new FakeGuiPlugin();
        var config = new ToolConfig();
        var vm = new SignViewModel(
            new UiStrings(), config, new FakePreviewService(),
            pluginSource: () => [plugin]);

        Assert.Equal(3, vm.AvailableMethods.Count);
        Assert.True(vm.IsPkcs11Method);
        Assert.False(vm.IsPfxMethod);
        Assert.False(vm.IsPluginMethod);

        vm.SelectedMethod = Assert.Single(vm.AvailableMethods, m => m.IsPlugin);

        Assert.True(vm.IsPluginMethod);
        Assert.False(vm.IsPkcs11Method);
        Assert.False(vm.IsPfxMethod);
        var auth = Assert.IsType<PluginStandardAuthViewModel>(vm.PluginView);
        Assert.True(auth.ShowOtp);

        auth.Username = "user";
        auth.Password = "secret";
        auth.Otp = "123456";
        var options = auth.GetOptions();
        Assert.Equal("user", options["username"]);
        Assert.Equal("secret", options["password"]);
        Assert.Equal("123456", options["otp"]);
    }

    [Fact]
    public void Plugin_custom_view_is_preferred_over_standard_auth()
    {
        using var culture = new UiCultureScope("en");
        var config = new ToolConfig();
        var vm = new SignViewModel(
            new UiStrings(), config, new FakePreviewService(),
            pluginSource: () => [new FakeCustomViewPlugin()]);

        vm.SelectedMethod = Assert.Single(vm.AvailableMethods, m => m.IsPlugin);

        // Headless tests cannot host Avalonia controls: a non-Control view is ignored, never crashes.
        Assert.Null(vm.PluginView);
        Assert.True(vm.IsPluginMethod);
    }

    [Fact]
    public async Task Sign_with_plugin_uses_standard_auth_options()
    {
        using var culture = new UiCultureScope("en");
        var plugin = new FakeGuiPlugin();
        var config = new ToolConfig();
        var dir = Path.Combine(Path.GetTempPath(), $"p7m-gui-plugin-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            var vm = new SignViewModel(
                new UiStrings(), config, new FakePreviewService(),
                pluginSource: () => [plugin]);
            vm.SelectedMethod = Assert.Single(vm.AvailableMethods, m => m.IsPlugin);
            var auth = Assert.IsType<PluginStandardAuthViewModel>(vm.PluginView);
            auth.Username = "alice";
            auth.Password = "s3cret";
            auth.Otp = "654321";

            var input = Path.Combine(dir, "doc.bin");
            await File.WriteAllBytesAsync(input, "plugin gui sign"u8.ToArray());
            await vm.LoadDocumentAutoAsync(await File.ReadAllBytesAsync(input), input);
            var output = Path.Combine(dir, "doc.bin.p7m");
            await vm.SignAsync(input, output);

            Assert.True(File.Exists(output));
            Assert.Equal("alice", plugin.ReceivedOptions!["username"]);
            Assert.Equal("s3cret", plugin.ReceivedOptions!["password"]);
            Assert.Equal("654321", plugin.ReceivedOptions!["otp"]);

            using var anchor = TestCertificates.PublicCopy(plugin.Certificate);
            var report = await new CadesOperations().VerifyAsync(new CadesVerifyOptions(
                Signature: await File.ReadAllBytesAsync(output),
                TrustAnchors: [anchor]));
            Assert.Equal(ValidationIndication.TotalPassed, Assert.Single(report.Signers).Indication);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private sealed class UiCultureScope : IDisposable
    {
        private readonly System.Globalization.CultureInfo _previous;

        public UiCultureScope(string culture)
        {
            _previous = System.Globalization.CultureInfo.CurrentUICulture;
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
        }

        public void Dispose() => System.Globalization.CultureInfo.CurrentUICulture = _previous;
    }
}
