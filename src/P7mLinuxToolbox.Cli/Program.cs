// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Globalization;
using System.Text.Json;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;
using System.Security.Cryptography.X509Certificates;
using P7mLinuxToolbox.Core.Localization;

namespace P7mLinuxToolbox.Cli;

public static class Program
{
    public delegate IReadOnlyList<ISignaturePlugin> PluginResolverDelegate(
        string directory,
        Action<PluginLoadDiagnostic>? onDiagnostic);

    public static PluginResolverDelegate PluginResolver { get; set; } =
        PluginLoader.LoadFromDirectory;

    public static async Task<int> Main(string[] args)
    {
        try
        {
            return await RunAsync(args, Console.Out, Console.Error);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    public static async Task<int> RunAsync(string[] args, TextWriter stdout, TextWriter stderr)
    {
        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            PrintHelp(stdout);
            return 0;
        }

        var command = args[0].ToLowerInvariant();
        var rest = args.Skip(1).ToArray();
        var opts = ParseOptions(rest);
        var operations = new CadesOperations();
        var tokens = new Pkcs11TokenProvider();

        try
        {
            return await DispatchAsync(command, rest, opts, operations, tokens, stdout, stderr);
        }
        catch (Exception ex)
        {
            stderr.WriteLine(ex.Message);
            return 1;
        }
    }

    static async Task<int> DispatchAsync(string command, string[] rest, Dictionary<string, string?> opts, CadesOperations operations, Pkcs11TokenProvider tokens, TextWriter stdout, TextWriter stderr)
    {
        switch (command)
        {
            case "sign":
                return await SignAsync(operations, rest, opts, stdout, stderr);
            case "verify":
                return await VerifyAsync(operations, opts, stdout, stderr);
            case "extract":
                return await ExtractAsync(operations, opts, stdout, stderr);
            case "countersign":
                return await CounterSignAsync(operations, rest, opts, stdout, stderr);
            case "tokens":
                return await TokensAsync(tokens, opts, stdout, stderr);
            case "tsa":
                return await TsaAsync(rest, stdout, stderr);
            case "plugins":
                return await PluginsAsync(opts, stdout, stderr);
            case "test-files":
                return await TestFilesAsync(opts, stdout, stderr);
            case "pades":
                return await PadesAsync(rest, stdout, stderr);
            case "xades":
                return await XadesAsync(rest, stdout, stderr);
            default:
                stderr.WriteLine(Strings.Cli_Error_UnknownCommand(command));
                PrintHelp(stderr);
                return 2;
        }
    }

    static async Task<int> SignAsync(CadesOperations operations, string[] rawArgs, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var output = Require(opts, "output");
        var contentType = opts.GetValueOrDefault("detached") is not null ? CadesContentType.Detached : CadesContentType.Enveloped;
        var (level, tsaUrl) = ResolveSigning(opts);
        var content = await File.ReadAllBytesAsync(input);
        var credential = await ResolveCredentialAsync(rawArgs, opts, stderr);
        var timestamper = await ResolveTimestamperAsync(rawArgs, opts);
        var result = await operations.SignAsync(new CadesSignOptions(
            Content: content,
            Signer: credential.Signer,
            ContentType: contentType,
            Level: level,
            Certificate: credential.Certificate,
            RemoteSigner: credential.RemoteSigner,
            TsaUrl: tsaUrl,
            Timestamper: timestamper));
        await File.WriteAllBytesAsync(output, result.Signature);
        stdout.WriteLine(output);
        return 0;
    }

    static async Task<int> VerifyAsync(CadesOperations operations, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var signature = await File.ReadAllBytesAsync(input);
        var original = opts.TryGetValue("original", out var o) && o is not null ? await File.ReadAllBytesAsync(o) : null;
        var trustAnchors = LoadTrustAnchors(opts);
        var report = await operations.VerifyAsync(new CadesVerifyOptions(signature, original, UseSystemRoots(opts), trustAnchors));
        return await WriteVerifyReportAsync(report, opts, stdout);
    }

    static bool UseSystemRoots(Dictionary<string, string?> opts) => opts.ContainsKey("trust-system");

    static async Task<int> WriteVerifyReportAsync(ValidationReport report, Dictionary<string, string?> opts, TextWriter stdout)
    {
        var overall = Overall(report);

        var json = JsonSerializer.Serialize(new
        {
            indication = overall.ToString(),
            policy = report.PolicyName,
            trustSystemRoots = UseSystemRoots(opts),
            trustAnchorCount = TrustAnchorCount(opts),
            signers = report.Signers.Select(s => new
            {
                s.Index, subject = s.SignerSubject, s.IsSignatureValid, isCertificateChainValid = s.IsChainTrusted,
                indication = s.Indication.ToString(),
                s.SubIndication, s.SigningTime, s.Errors, s.Warnings,
                counterSignatures = s.CounterSignatures.Select(c => new { c.Index, subject = c.SignerSubject, indication = c.Indication.ToString(), c.IsSignatureValid, c.Errors })
            })
        }, new JsonSerializerOptions { WriteIndented = true });

        if (opts.TryGetValue("report", out var reportPath) && !string.IsNullOrWhiteSpace(reportPath))
            await File.WriteAllTextAsync(reportPath, json + Environment.NewLine);

        if (opts.ContainsKey("json"))
        {
            stdout.WriteLine(json);
        }
        else if (string.IsNullOrWhiteSpace(opts.GetValueOrDefault("report")))
        {
            stdout.WriteLine(overall);
            foreach (var s in report.Signers)
            {
                stdout.WriteLine($"[{s.Index}] {s.Indication} {s.SignerSubject}");
                foreach (var c in s.CounterSignatures)
                    stdout.WriteLine($"  counter [{c.Index}] {c.Indication} {c.SignerSubject}");
            }
        }

        if (opts.TryGetValue("report", out var saved) && !string.IsNullOrWhiteSpace(saved) && !opts.ContainsKey("json"))
            stdout.WriteLine(Strings.Cli_Verify_ReportSaved(saved));
        return overall == ValidationIndication.TotalFailed ? 3 : 0;
    }

    static ValidationIndication Overall(ValidationReport report)
    {
        if (report.Signers.Count == 0) return ValidationIndication.Indeterminate;
        if (report.Signers.Any(s => s.Indication == ValidationIndication.TotalFailed)) return ValidationIndication.TotalFailed;
        if (report.Signers.All(s => s.Indication == ValidationIndication.TotalPassed)) return ValidationIndication.TotalPassed;
        return ValidationIndication.Indeterminate;
    }

    static async Task<int> ExtractAsync(CadesOperations operations, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var output = Require(opts, "output");
        var signature = await File.ReadAllBytesAsync(input);
        var result = await operations.ExtractAsync(signature);
        await File.WriteAllBytesAsync(output, result.Content);
        stdout.WriteLine(output);
        return 0;
    }

    static async Task<int> CounterSignAsync(CadesOperations operations, string[] rawArgs, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var output = Require(opts, "output");
        var signerIndex = opts.TryGetValue("signer-index", out var si) && int.TryParse(si, out var i) ? i : 0;
        var (level, tsaUrl) = ResolveSigning(opts);
        var signature = await File.ReadAllBytesAsync(input);
        var credential = await ResolveCredentialAsync(rawArgs, opts, stderr);
        var timestamper = await ResolveTimestamperAsync(rawArgs, opts);
        var result = await operations.CounterSignAsync(new CadesCounterSignOptions(
            Signature: signature,
            Signer: credential.Signer,
            SignerIndex: signerIndex,
            Certificate: credential.Certificate,
            RemoteSigner: credential.RemoteSigner,
            Level: level,
            TsaUrl: tsaUrl,
            Timestamper: timestamper));
        await File.WriteAllBytesAsync(output, result);
        stdout.WriteLine(output);
        return 0;
    }

    static async Task<int> TsaAsync(string[] args, TextWriter stdout, TextWriter stderr)
    {
        var sub = args.Length > 0 ? args[0].ToLowerInvariant() : string.Empty;
        if (sub != "list")
        {
            stderr.WriteLine(Strings.Cli_Error_UnknownCommand("tsa " + sub));
            PrintHelp(stderr);
            return 2;
        }

        var opts = ParseOptions(args.Skip(1).ToArray());
        var catalog = TsaCatalogStore.LoadOrCreate(opts.GetValueOrDefault("config"));
        stdout.WriteLine(Strings.Cli_Tsa_ListHeader);
        foreach (var provider in catalog.Providers)
        {
            var selected = string.Equals(provider.Id, catalog.SelectedId, StringComparison.OrdinalIgnoreCase)
                ? Strings.Cli_Tsa_Selected
                : string.Empty;
            var qualified = provider.QualifiedClaim ? string.Empty : Strings.Cli_Tsa_NotQualified;
            stdout.WriteLine($"  {provider.Id}: {provider.Name} - {provider.Url}{selected}{qualified}");
        }
        return await Task.FromResult(0);
    }

    static async Task<int> TokensAsync(Pkcs11TokenProvider provider, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var library = Require(opts, "library");
        var tokens = await provider.ListAsync(library);
        var json = JsonSerializer.Serialize(tokens.Select(t => new
        {
            t.SlotId, t.Label, t.Manufacturer, t.Model, t.SerialNumber,
            certificates = t.Certificates.Select(c => new { c.Subject, c.Label, c.NotBefore, c.NotAfter, c.Thumbprint })
        }), new JsonSerializerOptions { WriteIndented = true });
        stdout.WriteLine(json);
        return 0;
    }

    static async Task<int> PluginsAsync(Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var dir = opts.GetValueOrDefault("plugins-dir") ?? "plugins";
        var diagnostics = new List<PluginLoadDiagnostic>();
        var plugins = PluginResolver(dir, diagnostics.Add);
        foreach (var diagnostic in diagnostics)
            stderr.WriteLine(Strings.Plugin_Skipped(Path.GetFileName(diagnostic.Path), diagnostic.Message));
        var json = JsonSerializer.Serialize(plugins.Select(p => new
        {
            p.Id, p.DisplayName, p.Description
        }), new JsonSerializerOptions { WriteIndented = true });
        stdout.WriteLine(json);
        return 0;
    }

    /// <summary>Writes manual-test PDFs (plain, with empty fields, PAdES-signed) into .local/ (git-ignored).</summary>
    static async Task<int> TestFilesAsync(Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var dir = opts.GetValueOrDefault("out") ?? ".local";
        Directory.CreateDirectory(dir);

        var plain = Path.Combine(dir, "plain.pdf");
        await File.WriteAllBytesAsync(plain, TestPdfBuilder.Minimal());
        stdout.WriteLine(plain);

        var fields = Path.Combine(dir, "fields.pdf");
        await File.WriteAllBytesAsync(fields, TestPdfBuilder.WithEmptySignatureFields("Signature1", "Signature2"));
        stdout.WriteLine(fields);

        var multipage = Path.Combine(dir, "fields-multipage.pdf");
        await File.WriteAllBytesAsync(multipage, TestPdfBuilder.WithEmptySignatureFieldsOnPages(
        [
            (1, "Sign_Page1"),
            (2, "Sign_Page2"),
            (3, "Sign_Page3")
        ], 3));
        stdout.WriteLine(multipage);

        using var rsa = System.Security.Cryptography.RSA.Create(2048);
        var req = new System.Security.Cryptography.X509Certificates.CertificateRequest(
            "CN=P7mLinuxToolbox Manual Test", rsa,
            System.Security.Cryptography.HashAlgorithmName.SHA256,
            System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension(false, false, 0, false));
        req.CertificateExtensions.Add(new System.Security.Cryptography.X509Certificates.X509KeyUsageExtension(System.Security.Cryptography.X509Certificates.X509KeyUsageFlags.DigitalSignature, false));
        using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var signed = await new PadesOperations().SignAsync(new PadesSignOptions(TestPdfBuilder.Minimal(), Certificate: cert));
        var signedPath = Path.Combine(dir, "signed-pades.pdf");
        await File.WriteAllBytesAsync(signedPath, signed.SignedPdf);
        stdout.WriteLine(signedPath);
        return 0;
    }

    static async Task<int> PadesAsync(string[] args, TextWriter stdout, TextWriter stderr)
    {
        if (args.Length == 0)
        {
            PrintHelp(stderr);
            return 2;
        }

        var sub = args[0].ToLowerInvariant();
        var rest = args.Skip(1).ToArray();
        var opts = ParseOptions(rest);
        var operations = new PadesOperations();

        switch (sub)
        {
            case "sign":
                return await PadesSignAsync(operations, rest, opts, stdout, stderr);
            case "verify":
                return await PadesVerifyAsync(operations, opts, stdout, stderr);
            case "fields":
                return await PadesFieldsAsync(operations, opts, stdout, stderr);
            default:
                stderr.WriteLine(Strings.Cli_Error_UnknownCommand("pades " + sub));
                PrintHelp(stderr);
                return 2;
        }
    }

    static async Task<int> PadesSignAsync(PadesOperations operations, string[] rawArgs, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var output = Require(opts, "output");
        var (level, tsaUrl) = ResolveSigning(opts);
        var pdf = await File.ReadAllBytesAsync(input);
        var credential = await ResolveCredentialAsync(rawArgs, opts, stderr);
        var visible = BuildVisibleSignature(opts);
        var timestamper = await ResolveTimestamperAsync(rawArgs, opts);
        var signed = await operations.SignAsync(new PadesSignOptions(
            PdfDocument: pdf,
            Signer: credential.Signer,
            Level: level,
            Certificate: credential.Certificate,
            VisibleSignature: visible,
            RemoteSigner: credential.RemoteSigner,
            TsaUrl: tsaUrl,
            Timestamper: timestamper));
        await File.WriteAllBytesAsync(output, signed.SignedPdf);
        stdout.WriteLine(output);
        return 0;
    }

    static async Task<int> PadesVerifyAsync(PadesOperations operations, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var pdf = await File.ReadAllBytesAsync(input);
        var trustAnchors = LoadTrustAnchors(opts);
        var report = await operations.VerifyAsync(new PadesVerifyOptions(pdf, UseSystemRoots(opts), trustAnchors));
        return await WriteVerifyReportAsync(report, opts, stdout);
    }

    static async Task<int> PadesFieldsAsync(PadesOperations operations, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var pdf = await File.ReadAllBytesAsync(input);
        var fields = await operations.ListEmptySignatureFieldsAsync(pdf);
        stdout.WriteLine(JsonSerializer.Serialize(fields, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }

    static async Task<int> XadesAsync(string[] args, TextWriter stdout, TextWriter stderr)
    {
        if (args.Length == 0)
        {
            PrintHelp(stderr);
            return 2;
        }

        var sub = args[0].ToLowerInvariant();
        var rest = args.Skip(1).ToArray();
        var opts = ParseOptions(rest);
        var operations = new XadesOperations();

        switch (sub)
        {
            case "sign":
                return await XadesSignAsync(operations, rest, opts, stdout, stderr);
            case "verify":
                return await XadesVerifyAsync(operations, opts, stdout, stderr);
            case "countersign":
                return await XadesCounterSignAsync(operations, rest, opts, stdout, stderr);
            default:
                stderr.WriteLine(Strings.Cli_Error_UnknownCommand("xades " + sub));
                PrintHelp(stderr);
                return 2;
        }
    }

    static async Task<int> XadesSignAsync(XadesOperations operations, string[] rawArgs, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var output = Require(opts, "output");
        var packaging = ParsePackaging(opts);
        var (level, tsaUrl) = ResolveSigning(opts);
        var content = await File.ReadAllBytesAsync(input);
        var credential = await ResolveCredentialAsync(rawArgs, opts, stderr);
        var dataUri = opts.GetValueOrDefault("data-uri");
        var timestamper = await ResolveTimestamperAsync(rawArgs, opts);
        var signed = await operations.SignAsync(new XadesSignOptions(
            Content: content,
            Signer: credential.Signer,
            Packaging: packaging,
            Level: level,
            Certificate: credential.Certificate,
            DataUri: dataUri,
            RemoteSigner: credential.RemoteSigner,
            TsaUrl: tsaUrl,
            Timestamper: timestamper));
        await File.WriteAllBytesAsync(output, signed.SignedXml);
        stdout.WriteLine(output);
        return 0;
    }

    static async Task<int> XadesVerifyAsync(XadesOperations operations, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var signedXml = await File.ReadAllBytesAsync(input);
        var original = opts.TryGetValue("original", out var o) && o is not null ? await File.ReadAllBytesAsync(o) : null;
        var trustAnchors = LoadTrustAnchors(opts);
        var report = await operations.VerifyAsync(new XadesVerifyOptions(signedXml, original, UseSystemRoots(opts), trustAnchors));
        return await WriteVerifyReportAsync(report, opts, stdout);
    }

    static async Task<int> XadesCounterSignAsync(XadesOperations operations, string[] rawArgs, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var output = Require(opts, "output");
        var signedXml = await File.ReadAllBytesAsync(input);
        var credential = await ResolveCredentialAsync(rawArgs, opts, stderr);
        var signatureId = opts.GetValueOrDefault("signature-id");
        var signerIndex = opts.TryGetValue("signer-index", out var si) && int.TryParse(si, out var i) ? i : 0;
        var (level, tsaUrl) = ResolveSigning(opts);
        var timestamper = await ResolveTimestamperAsync(rawArgs, opts);
        var counterSigned = await operations.CounterSignAsync(new XadesCounterSignOptions(
            SignedXml: signedXml,
            Signer: credential.Signer,
            SignatureId: signatureId,
            SignerIndex: signerIndex,
            Certificate: credential.Certificate,
            RemoteSigner: credential.RemoteSigner,
            Level: level,
            TsaUrl: tsaUrl,
            Timestamper: timestamper));
        await File.WriteAllBytesAsync(output, counterSigned);
        stdout.WriteLine(output);
        return 0;
    }

    static XadesPackaging ParsePackaging(Dictionary<string, string?> opts)
    {
        var value = opts.GetValueOrDefault("packaging") ?? "enveloped";
        return value.ToLowerInvariant() switch
        {
            "enveloped" => XadesPackaging.Enveloped,
            "enveloping" => XadesPackaging.Enveloping,
            "detached" => XadesPackaging.Detached,
            _ => throw new ArgumentException(Strings.Cli_Error_InvalidPackaging(value))
        };
    }

    static PadesVisibleSignatureOptions? BuildVisibleSignature(Dictionary<string, string?> opts)
    {
        var hasRect = opts.ContainsKey("x") || opts.ContainsKey("y") || opts.ContainsKey("width") || opts.ContainsKey("height");
        if (hasRect && (!opts.ContainsKey("x") || !opts.ContainsKey("y") || !opts.ContainsKey("width") || !opts.ContainsKey("height")))
            throw new ArgumentException(Strings.Cli_Error_MissingVisibleRect);

        PadesSignatureRect? rect = null;
        if (hasRect)
        {
            var page = opts.TryGetValue("page", out var pv) && int.TryParse(pv, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pi) ? pi : 1;
            rect = new PadesSignatureRect(
                page,
                float.Parse(Require(opts, "x"), CultureInfo.InvariantCulture),
                float.Parse(Require(opts, "y"), CultureInfo.InvariantCulture),
                float.Parse(Require(opts, "width"), CultureInfo.InvariantCulture),
                float.Parse(Require(opts, "height"), CultureInfo.InvariantCulture));
        }

        var fieldName = opts.GetValueOrDefault("field-name");
        var existingField = opts.GetValueOrDefault("existing-field");
        var reason = opts.GetValueOrDefault("reason");
        var location = opts.GetValueOrDefault("location");
        byte[]? png = null;
        byte[]? jpeg = null;
        if (opts.TryGetValue("image", out var imagePath) && !string.IsNullOrWhiteSpace(imagePath))
        {
            var bytes = File.ReadAllBytes(imagePath);
            if (imagePath.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || imagePath.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                jpeg = bytes;
            else
                png = bytes;
        }

        if (rect is null && fieldName is null && existingField is null && png is null && jpeg is null)
            return null;

        return new PadesVisibleSignatureOptions(
            Placement: rect,
            ExistingFieldName: existingField,
            FieldName: fieldName,
            Reason: reason,
            Location: location,
            ImagePng: png,
            ImageJpeg: jpeg,
            ShowDate: !opts.ContainsKey("no-date"));
    }

    sealed record Credential(X509Certificate2? Certificate, Pkcs11SignerSpec? Signer, IRemoteSigner? RemoteSigner);

    static async Task<Credential> ResolveCredentialAsync(string[] rawArgs, Dictionary<string, string?> opts, TextWriter stderr)
    {
        var cert = LoadCertificate(opts);
        var signer = BuildSigner(opts);
        var hasPlugin = opts.TryGetValue("plugin", out var pluginId) && !string.IsNullOrWhiteSpace(pluginId);

        if (hasPlugin && (cert is not null || signer is not null))
            throw new ArgumentException(Strings.Cli_Error_TooManyCredentials);

        if (!hasPlugin)
            return new Credential(cert, signer, null);

        var dir = opts.GetValueOrDefault("plugins-dir") ?? "plugins";
        var diagnostics = new List<PluginLoadDiagnostic>();
        var plugins = PluginResolver(dir, diagnostics.Add);
        foreach (var diagnostic in diagnostics)
            stderr.WriteLine(Strings.Plugin_Skipped(Path.GetFileName(diagnostic.Path), diagnostic.Message));
        var plugin = plugins.FirstOrDefault(p => string.Equals(p.Id, pluginId, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException(Strings.Cli_Error_PluginNotFound(pluginId!));
        var remote = await plugin.ConnectAsync(CollectPluginOptions(rawArgs), ConsolePromptHandler);
        return new Credential(null, null, remote);
    }

    static Dictionary<string, string?> CollectPluginOptions(string[] args)
    {
        var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            if (!string.Equals(args[i], "--plugin-opt", StringComparison.OrdinalIgnoreCase)) continue;
            if (i + 1 >= args.Length) break;
            var kv = args[i + 1];
            var eq = kv.IndexOf('=');
            if (eq > 0) dict[kv[..eq]] = kv[(eq + 1)..];
            i++;
        }
        return dict;
    }

    static async ValueTask<string?> ConsolePromptHandler(PluginPromptRequest request, CancellationToken cancellationToken)
    {
        Console.Out.Write($"{request.Title}: {request.Message} ");
        if (!request.IsSecret || Console.IsInputRedirected)
            return Console.In.ReadLine();

        var value = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace)
            {
                if (value.Length > 0) value.Length--;
                continue;
            }
            value.Append(key.KeyChar);
        }
        Console.Out.WriteLine();
        return value.ToString();
    }

    static AdesLevel ParseLevel(Dictionary<string, string?> opts)
    {
        var value = opts.GetValueOrDefault("level");
        if (string.IsNullOrWhiteSpace(value)) return AdesLevel.BasicB;
        return value.Trim().ToUpperInvariant() switch
        {
            "B-B" or "BB" => AdesLevel.BasicB,
            "B-T" or "BT" => AdesLevel.TimestampedT,
            "B-LT" or "BLT" => AdesLevel.LongTermLt,
            "B-LTA" or "BLTA" => AdesLevel.ArchiveLta,
            _ => throw new ArgumentException(Strings.Cli_Error_InvalidLevel(value))
        };
    }

    static (AdesLevel Level, string? TsaUrl) ResolveSigning(Dictionary<string, string?> opts)
    {
        var hasTsa = opts.TryGetValue("tsa", out var value) && !string.IsNullOrWhiteSpace(value);
        var hasPluginTsa = opts.TryGetValue("tsa-plugin", out var p) && !string.IsNullOrWhiteSpace(p);
        if (hasTsa && hasPluginTsa)
            throw new ArgumentException("Use either --tsa or --tsa-plugin, not both.");
        var level = opts.ContainsKey("level")
            ? ParseLevel(opts)
            : (hasTsa || hasPluginTsa) ? AdesLevel.TimestampedT : AdesLevel.BasicB;
        if (level == AdesLevel.BasicB)
            return (level, null);
        if (hasPluginTsa)
            return (level, null); // timestamp provided by plugin
        return (level, TsaCatalogStore.Resolve(hasTsa ? value : null).Url);
    }

    static async Task<ITimestamper?> ResolveTimestamperAsync(string[] rawArgs, Dictionary<string, string?> opts)
    {
        if (!opts.TryGetValue("tsa-plugin", out var pluginId) || string.IsNullOrWhiteSpace(pluginId))
            return null;

        // Mode 1 convenience: reuse the selected signing plugin as TSA source when it also implements ITimestampPlugin.
        if (IsSigningPluginTsaAlias(pluginId))
        {
            if (!opts.TryGetValue("plugin", out var signingPluginId) || string.IsNullOrWhiteSpace(signingPluginId))
                throw new ArgumentException("Use --plugin <id> together with --tsa-plugin signing-plugin.");
            pluginId = signingPluginId;
        }

        var dir = opts.GetValueOrDefault("plugins-dir") ?? "plugins";
        var plugins = PluginLoader.LoadTimestampPluginsFromDirectory(dir);
        var plugin = plugins.FirstOrDefault(p => string.Equals(p.Id, pluginId, StringComparison.OrdinalIgnoreCase));
        if (plugin is null)
            throw new ArgumentException($"Timestamp plugin '{pluginId}' not found. Use a timestamp plugin id, or 'signing-plugin' with --plugin.");
        var pluginOpts = CollectPluginOptions(rawArgs);
        return await plugin.ConnectAsync(pluginOpts, ConsolePromptHandler);
    }

    static bool IsSigningPluginTsaAlias(string value) =>
        value.Equals("signing-plugin", StringComparison.OrdinalIgnoreCase)
        || value.Equals("sign-plugin", StringComparison.OrdinalIgnoreCase)
        || value.Equals("use-signing-plugin", StringComparison.OrdinalIgnoreCase)
        || value.Equals("plugin", StringComparison.OrdinalIgnoreCase);

    static X509Certificate2? LoadCertificate(Dictionary<string, string?> opts)
    {
        if (opts.TryGetValue("pfx", out var pfx) && pfx is not null)
        {
            var pwd = opts.GetValueOrDefault("pfx-password");
            return X509CertificateLoader.LoadPkcs12(File.ReadAllBytes(pfx), pwd, X509KeyStorageFlags.EphemeralKeySet);
        }
        return null;
    }

    static IReadOnlyList<X509Certificate2>? LoadTrustAnchors(Dictionary<string, string?> opts)
    {
        if (!opts.TryGetValue("trust", out var trust) || trust is null) return null;
        return trust.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => X509CertificateLoader.LoadCertificate(File.ReadAllBytes(p)))
            .ToArray();
    }

    static int TrustAnchorCount(Dictionary<string, string?> opts)
    {
        if (!opts.TryGetValue("trust", out var trust) || string.IsNullOrWhiteSpace(trust)) return 0;
        return trust.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
    }

    static Pkcs11SignerSpec? BuildSigner(Dictionary<string, string?> opts)
    {
        if (!opts.TryGetValue("library", out var lib) || lib is null) return null;
        var pin = opts.GetValueOrDefault("pin") ?? "";
        var label = opts.GetValueOrDefault("cert-label");
        ulong? slot = opts.TryGetValue("slot", out var s) && ulong.TryParse(s, out var sv) ? sv : null;
        return new Pkcs11SignerSpec(lib, pin, label, slot);
    }

    static string Require(Dictionary<string, string?> opts, string name)
    {
        if (opts.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value)) return value;
        throw new ArgumentException(Strings.Cli_Error_MissingOption(name));
    }

    static Dictionary<string, string?> ParseOptions(string[] args)
    {
        var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal)) continue;
            var key = arg[2..];
            if (key.Equals("plugin-opt", StringComparison.OrdinalIgnoreCase))
            {
                i++;
                continue;
            }
            if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                dict[key] = args[i + 1];
                i++;
            }
            else
            {
                dict[key] = "true";
            }
        }
        return dict;
    }

    static void PrintHelp(TextWriter w)
    {
        w.WriteLine(Strings.Cli_Help_Header);
        w.WriteLine(Strings.Cli_Help_Commands);
        w.WriteLine(Strings.Cli_Help_Sign);
        w.WriteLine(Strings.Cli_Help_Verify);
        w.WriteLine(Strings.Cli_Help_Extract);
        w.WriteLine(Strings.Cli_Help_Countersign);
        w.WriteLine(Strings.Cli_Help_Tsa);
        w.WriteLine(Strings.Cli_Help_TsaSign);
        w.WriteLine(Strings.Cli_Help_Tokens);
        w.WriteLine(Strings.Cli_Help_Plugins);
        w.WriteLine(Strings.Cli_Help_TestFiles);
        w.WriteLine(Strings.Cli_Help_PadesSign);
        w.WriteLine(Strings.Cli_Help_PadesVerify);
        w.WriteLine(Strings.Cli_Help_PadesFields);
        w.WriteLine(Strings.Cli_Help_XadesSign);
        w.WriteLine(Strings.Cli_Help_XadesVerify);
        w.WriteLine(Strings.Cli_Help_XadesCountersign);
    }
}
