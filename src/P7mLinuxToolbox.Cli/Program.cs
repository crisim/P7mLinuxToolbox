// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Text.Json;
using P7mLinuxToolbox.Core;
using P7mLinuxToolbox.Core.Abstractions;
using System.Security.Cryptography.X509Certificates;

namespace P7mLinuxToolbox.Cli;

public static class Program
{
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
        var opts = ParseOptions(args.Skip(1).ToArray());
        var operations = new CadesOperations();
        var tokens = new Pkcs11TokenProvider();

        switch (command)
        {
            case "sign":
                return await SignAsync(operations, opts, stdout, stderr);
            case "verify":
                return await VerifyAsync(operations, opts, stdout, stderr);
            case "extract":
                return await ExtractAsync(operations, opts, stdout, stderr);
            case "countersign":
                return await CounterSignAsync(operations, opts, stdout, stderr);
            case "tokens":
                return await TokensAsync(tokens, opts, stdout, stderr);
            default:
                stderr.WriteLine($"Unknown command '{command}'.");
                PrintHelp(stderr);
                return 2;
        }
    }

    static async Task<int> SignAsync(CadesOperations operations, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var output = Require(opts, "output");
        var contentType = opts.GetValueOrDefault("detached") is not null ? CadesContentType.Detached : CadesContentType.Enveloped;
        var content = await File.ReadAllBytesAsync(input);
        var cert = LoadCertificate(opts);
        var signer = BuildSigner(opts);

        var result = await operations.SignAsync(new CadesSignOptions(content, signer, contentType, AdesLevel.BasicB, cert));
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
        var report = await operations.VerifyAsync(new CadesVerifyOptions(signature, original, false, trustAnchors));
        var overall = Overall(report);

        if (opts.ContainsKey("json"))
        {
            var json = JsonSerializer.Serialize(new
            {
                indication = overall.ToString(),
                signers = report.Signers.Select(s => new
                {
                    s.Index, subject = s.SignerSubject, s.IsSignatureValid, isCertificateChainValid = s.IsChainTrusted,
                    indication = s.Indication.ToString(),
                    s.SubIndication, s.SigningTime, s.Errors, s.Warnings,
                    counterSignatures = s.CounterSignatures.Select(c => new { c.Index, subject = c.SignerSubject, indication = c.Indication.ToString(), c.IsSignatureValid, c.Errors })
                })
            }, new JsonSerializerOptions { WriteIndented = true });
            stdout.WriteLine(json);
        }
        else
        {
            stdout.WriteLine(overall);
            foreach (var s in report.Signers)
            {
                stdout.WriteLine($"[{s.Index}] {s.Indication} {s.SignerSubject}");
                foreach (var c in s.CounterSignatures)
                    stdout.WriteLine($"  counter [{c.Index}] {c.Indication} {c.SignerSubject}");
            }
        }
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

    static async Task<int> CounterSignAsync(CadesOperations operations, Dictionary<string, string?> opts, TextWriter stdout, TextWriter stderr)
    {
        var input = Require(opts, "input");
        var output = Require(opts, "output");
        var signerIndex = opts.TryGetValue("signer-index", out var si) && int.TryParse(si, out var i) ? i : 0;
        var signature = await File.ReadAllBytesAsync(input);
        var cert = LoadCertificate(opts);
        var signer = BuildSigner(opts);
        var result = await operations.CounterSignAsync(new CadesCounterSignOptions(signature, signer, signerIndex, cert));
        await File.WriteAllBytesAsync(output, result);
        stdout.WriteLine(output);
        return 0;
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
        throw new ArgumentException($"Missing required option --{name}.");
    }

    static Dictionary<string, string?> ParseOptions(string[] args)
    {
        var dict = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal)) continue;
            var key = arg[2..];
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
        w.WriteLine("P7mLinuxToolbox CLI");
        w.WriteLine("Commands:");
        w.WriteLine("  sign --input <file> --output <file> [--detached] (--pfx <file> [--pfx-password <pwd>] | --library <path> --pin <pin> [--cert-label <label>] [--slot <id>])");
        w.WriteLine("  verify --input <file.p7m|p7s> [--original <file>] [--trust <cert.cer;...>] [--json]");
        w.WriteLine("  extract --input <file.p7m> --output <file>");
        w.WriteLine("  countersign --input <file.p7m> --output <file.p7m> [--signer-index <n>] (--pfx ... | --library ...)");
        w.WriteLine("  tokens --library <path>");
    }
}
