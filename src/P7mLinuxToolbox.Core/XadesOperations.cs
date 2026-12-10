// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using P7mLinuxToolbox.Core.Abstractions;
using SimpleSign.Core.Http;
using SimpleSign.Core.Signing;
using SimpleSign.Core.Validation;
using SimpleSign.Signers.Pkcs11;
using SimpleSign.XAdES;

namespace P7mLinuxToolbox.Core;

/// <summary>XAdES facade over SimpleSign. CLI and GUI depend on this class, not on SimpleSign directly.</summary>
public sealed class XadesOperations : IXadesOperations
{
    private static readonly XNamespace XmlDsigNs = "http://www.w3.org/2000/09/xmldsig#";

    public async ValueTask<XadesSignResult> SignAsync(XadesSignOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var profile = ToProfile(options.Level, options.TsaUrl, options.Timestamper);
        var form = ToXadesForm(options.Packaging);

        if (options.Certificate is { } certificate)
        {
            var builder = XadesSigner.Document(options.Content)
                .WithCertificate(certificate)
                .WithForm(form)
                .WithLevel(profile);
            if (options.Timestamper is not null)
                builder = builder.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
            if (options.Packaging == Abstractions.XadesPackaging.Detached)
                builder = builder.WithDataUri(options.DataUri ?? "document.bin");
            var signed = await builder.SignWithDetailsAsync(cancellationToken);
            return ToResult(signed);
        }

        if (options.RemoteSigner is { } remote)
        {
            var adapter = new RemoteSignerAdapter(remote);
            var remoteBuilder = XadesSigner.Document(options.Content)
                .WithExternalSigner(remote.Certificate, adapter, remote.Chain)
                .WithForm(form)
                .WithLevel(profile);
            if (options.Timestamper is not null)
                remoteBuilder = remoteBuilder.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
            if (options.Packaging == Abstractions.XadesPackaging.Detached)
                remoteBuilder = remoteBuilder.WithDataUri(options.DataUri ?? "document.bin");
            var remoteSigned = await remoteBuilder.SignWithDetailsAsync(cancellationToken);
            return ToResult(remoteSigned);
        }

        using var token = Pkcs11Signer.Open(ToPkcs11Options(options.Signer!));
        var tokenBuilder = XadesSigner.Document(options.Content)
            .WithExternalSigner(token.Certificate, token, token.Chain)
            .WithForm(form)
            .WithLevel(profile);
        if (options.Timestamper is not null)
            tokenBuilder = tokenBuilder.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
        if (options.Packaging == Abstractions.XadesPackaging.Detached)
            tokenBuilder = tokenBuilder.WithDataUri(options.DataUri ?? "document.bin");
        var tokenSigned = await tokenBuilder.SignWithDetailsAsync(cancellationToken);
        return ToResult(tokenSigned);
    }

    public async ValueTask<ValidationReport> VerifyAsync(XadesVerifyOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var validationOptions = new ValidationOptions
        {
            CheckRevocation = false,
            TrustSystemRoots = options.TrustSystemRoots,
            Level = ValidationLevel.BasicSignatures
        };

        var validator = new XadesSignatureValidator(
            new DefaultHttpClientProvider(),
            validationOptions,
            NullLogger<XadesSignatureValidator>.Instance);

        var results = await validator.ValidateAllAsync(
            options.SignedXml,
            options.TrustAnchors ?? [],
            options.OriginalContent,
            cancellationToken);

        var signers = results
            .Select((r, index) => MapSigner(index, r))
            .ToArray();

        return new ValidationReport(signers, PolicyName: ValidationPolicy.Name);
    }

    public async ValueTask<byte[]> CounterSignAsync(XadesCounterSignOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var signatureId = !string.IsNullOrWhiteSpace(options.SignatureId)
            ? options.SignatureId
            : ResolveSignatureId(options.SignedXml, options.SignerIndex);
        var counterProfile = ToProfile(options.Level, options.TsaUrl, options.Timestamper);

        if (options.Certificate is { } certificate)
        {
            var b = XadesSigner.CounterSign(options.SignedXml, signatureId)
                .WithCertificate(certificate)
                .WithLevel(counterProfile);
            if (options.Timestamper is not null)
                b = b.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
            var signed = await b.SignWithDetailsAsync(cancellationToken);
            return signed.SignedArtifact;
        }

        if (options.RemoteSigner is { } remote)
        {
            var adapter = new RemoteSignerAdapter(remote);
            var b = XadesSigner.CounterSign(options.SignedXml, signatureId)
                .WithExternalSigner(remote.Certificate, adapter, remote.Chain)
                .WithLevel(counterProfile);
            if (options.Timestamper is not null)
                b = b.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
            var remoteSigned = await b.SignWithDetailsAsync(cancellationToken);
            return remoteSigned.SignedArtifact;
        }

        using var token = Pkcs11Signer.Open(ToPkcs11Options(options.Signer!));
        var tb = XadesSigner.CounterSign(options.SignedXml, signatureId)
            .WithExternalSigner(token.Certificate, token, token.Chain)
            .WithLevel(counterProfile);
        if (options.Timestamper is not null)
            tb = tb.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
        var tokenSigned = await tb.SignWithDetailsAsync(cancellationToken);
        return tokenSigned.SignedArtifact;
    }

    /// <summary>Removes enveloped XAdES signatures, returning the unsigned XML document.</summary>
    public ValueTask<byte[]> StripSignaturesAsync(byte[] signedXml, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signedXml);
        if (signedXml.Length == 0)
            throw new ArgumentException("The signed XML cannot be empty.", nameof(signedXml));

        using var input = new MemoryStream(signedXml, writable: false);
        var document = XDocument.Load(input, LoadOptions.PreserveWhitespace);
        var signatures = document.Descendants(XmlDsigNs + "Signature").ToList();
        if (signatures.Count == 0)
            throw new InvalidOperationException("The XML document contains no XAdES signatures to remove.");
        foreach (var signature in signatures)
            signature.Remove();

        using var output = new MemoryStream();
        document.Save(output);
        return ValueTask.FromResult(output.ToArray());
    }

    private static string ResolveSignatureId(byte[] signedXml, int signerIndex)
    {
        if (signerIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(signerIndex), "Signer index must be non-negative.");

        using var ms = new MemoryStream(signedXml, writable: false);
        var doc = XDocument.Load(ms);

        var signatureIds = doc.Descendants(XmlDsigNs + "Signature")
            .Where(s => !s.Ancestors().Any(a => a.Name.LocalName == "CounterSignature"))
            .Select(s => (string?)s.Attribute("Id"))
            .ToList();

        if (signerIndex >= signatureIds.Count)
            throw new InvalidOperationException($"Signature index {signerIndex} is out of range (found {signatureIds.Count} signatures).");

        var id = signatureIds[signerIndex];
        if (string.IsNullOrWhiteSpace(id))
            throw new InvalidOperationException($"Signature at index {signerIndex} does not have an Id attribute required for countersigning.");

        return id;
    }

    private static SignerValidationResult MapSigner(int index, XadesValidationResult result) =>
        new(
            index,
            result.SignerCertificate?.Subject ?? result.SignerId ?? result.SignatureId ?? string.Empty,
            result.IsSignatureValid && result.IsIntegrityValid,
            result.IsCertificateChainValid,
            MapIndication(result.Indication),
            result.SubIndication?.ToString(),
            result.SigningTime,
            result.Errors,
            result.Warnings,
            result.CounterSignatures.Select((c, csIndex) => MapSigner(csIndex, c)).ToArray());

    private static ValidationIndication MapIndication(SignatureIndication indication) => indication switch
    {
        SignatureIndication.Valid => ValidationIndication.TotalPassed,
        SignatureIndication.Invalid => ValidationIndication.TotalFailed,
        _ => ValidationIndication.Indeterminate
    };

    private static XadesSignResult ToResult(XadesSigningResult signed) =>
        new(signed.SignedArtifact, signed.AchievedLevel.ToString(), signed.HasSignatureTimestamp);

    private static XadesForm ToXadesForm(XadesPackaging packaging) => packaging switch
    {
        XadesPackaging.Enveloped => XadesForm.Enveloped,
        XadesPackaging.Enveloping => XadesForm.Enveloping,
        XadesPackaging.Detached => XadesForm.Detached,
        _ => throw new ArgumentOutOfRangeException(nameof(packaging))
    };

    private static AdesBaselineProfile ToProfile(AdesLevel level, string? tsaUrl, ITimestamper? timestamper = null)
    {
        if (level == AdesLevel.BasicB)
            return AdesBaselineProfile.Basic();

        if (timestamper is null && string.IsNullOrWhiteSpace(tsaUrl))
            throw new ArgumentException(
                $"A TSA URL, configured TSA provider, or timestamp plugin is required for level {level}.",
                nameof(tsaUrl));

        var ts = timestamper is not null
            ? new TimestampOptions(new Uri("https://plugin.invalid/timestamp"))
            : new TimestampOptions(new Uri(tsaUrl!.Trim(), UriKind.Absolute));
        return level switch
        {
            AdesLevel.TimestampedT => AdesBaselineProfile.Timestamped(ts, SigningLevelFailureBehavior.Throw),
            AdesLevel.LongTermLt => AdesBaselineProfile.LongTerm(
                ts,
                new LongTermValidationOptions(null),
                SigningLevelFailureBehavior.Throw),
            AdesLevel.ArchiveLta => AdesBaselineProfile.Archive(
                ts,
                new LongTermValidationOptions(null),
                new ArchiveTimestampOptions(null, null),
                SigningLevelFailureBehavior.Throw),
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unsupported AdES level.")
        };
    }

    private static Pkcs11SignerOptions ToPkcs11Options(Pkcs11SignerSpec signer) => new()
    {
        LibraryPath = signer.LibraryPath,
        Pin = signer.Pin,
        KeyLabel = signer.CertificateLabel,
        SlotId = signer.SlotId
    };
}
