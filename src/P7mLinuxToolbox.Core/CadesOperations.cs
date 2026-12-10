// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging.Abstractions;
using P7mLinuxToolbox.Core.Abstractions;
using SimpleSign.CAdES;
using SimpleSign.Core.Http;
using SimpleSign.Core.Signing;
using SimpleSign.Core.Validation;
using SimpleSign.Signers.Pkcs11;
using CadesContentTypeCore = P7mLinuxToolbox.Core.Abstractions.CadesContentType;
using CadesContentTypeSimple = SimpleSign.CAdES.CadesContentType;

namespace P7mLinuxToolbox.Core;

/// <summary>CAdES/P7M facade over SimpleSign. CLI and GUI must depend on this class, not on SimpleSign directly.</summary>
public sealed class CadesOperations : ICadesOperations
{
    public async ValueTask<CadesSignResult> SignAsync(CadesSignOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var contentType = ToSimpleContentType(options.ContentType);
        var profile = ToProfile(options.Level, options.TsaUrl, options.Timestamper);

        if (options.Certificate is { } certificate)
        {
            var builder = CadesSigner.Document(options.Content)
                .WithCertificate(certificate)
                .WithContentType(contentType)
                .WithLevel(profile);
            if (options.Timestamper is not null)
                builder = builder.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
            var signed = await builder.SignWithDetailsAsync(cancellationToken);
            return ToResult(signed, options.ContentType);
        }

        if (options.RemoteSigner is { } remote)
        {
            var adapter = new RemoteSignerAdapter(remote);
            var builder = CadesSigner.Document(options.Content)
                .WithExternalSigner(remote.Certificate, adapter, remote.Chain)
                .WithContentType(contentType)
                .WithLevel(profile);
            if (options.Timestamper is not null)
                builder = builder.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
            var remoteSigned = await builder.SignWithDetailsAsync(cancellationToken);
            return ToResult(remoteSigned, options.ContentType);
        }

        using var token = Pkcs11Signer.Open(new Pkcs11SignerOptions
        {
            LibraryPath = options.Signer!.LibraryPath,
            Pin = options.Signer.Pin,
            KeyLabel = options.Signer.CertificateLabel,
            SlotId = options.Signer.SlotId
        });

        var tokenBuilder = CadesSigner.Document(options.Content)
            .WithExternalSigner(token.Certificate, token, token.Chain)
            .WithContentType(contentType)
            .WithLevel(profile);
        if (options.Timestamper is not null)
            tokenBuilder = tokenBuilder.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
        var tokenSigned = await tokenBuilder.SignWithDetailsAsync(cancellationToken);
        return ToResult(tokenSigned, options.ContentType);
    }

    public async ValueTask<ValidationReport> VerifyAsync(CadesVerifyOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var anchors = options.TrustAnchors ?? [];
        var validationOptions = new ValidationOptions
        {
            CheckRevocation = false,
            TrustSystemRoots = options.TrustSystemRoots,
            TrustedRoots = anchors,
            Level = ValidationLevel.BasicSignatures
        };

        var validator = new CadesSignatureValidator(
            new DefaultHttpClientProvider(),
            validationOptions,
            NullLogger.Instance);

        var report = await validator.ValidateAllAsync(
            options.Signature,
            options.OriginalContent,
            anchors,
            cancellationToken);

        return new ValidationReport(
            report.Signers.Select(MapSigner).ToArray(),
            PolicyName: ValidationPolicy.Name);
    }

    public ValueTask<ExtractionResult> ExtractAsync(byte[] signature, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(signature);
        if (signature.Length == 0)
            throw new ArgumentException("The signature content cannot be empty.", nameof(signature));

        try
        {
            var content = CadesSigner.ExtractContent(signature);
            return ValueTask.FromResult(new ExtractionResult(content, WasEnveloped: true));
        }
        catch (ArgumentException ex) when (ex.Message.Contains("detached", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Cannot extract content: the signature is detached and does not encapsulate the original document.", ex);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FormatException)
        {
            throw new InvalidOperationException("Cannot extract content from the CMS envelope.", ex);
        }
    }

    public async ValueTask<byte[]> CounterSignAsync(CadesCounterSignOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var profile = ToProfile(options.Level, options.TsaUrl, options.Timestamper);

        if (options.Certificate is { } certificate)
        {
            var b = CadesSigner.CounterSign(options.Signature, options.SignerIndex)
                .WithCertificate(certificate)
                .WithLevel(profile);
            if (options.Timestamper is not null)
                b = b.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
            return await b.SignAsync(cancellationToken);
        }

        if (options.RemoteSigner is { } remote)
        {
            var adapter = new RemoteSignerAdapter(remote);
            var b = CadesSigner.CounterSign(options.Signature, options.SignerIndex)
                .WithExternalSigner(remote.Certificate, adapter, remote.Chain)
                .WithLevel(profile);
            if (options.Timestamper is not null)
                b = b.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
            return await b.SignAsync(cancellationToken);
        }

        using var token = Pkcs11Signer.Open(ToPkcs11Options(options.Signer!));
        var tb = CadesSigner.CounterSign(options.Signature, options.SignerIndex)
            .WithExternalSigner(token.Certificate, token, token.Chain)
            .WithLevel(profile);
        if (options.Timestamper is not null)
            tb = tb.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
        return await tb.SignAsync(cancellationToken);
    }

    private static SignerValidationResult MapSigner(CadesSignerValidationResult signer)
    {
        var result = signer.Result;
        return new SignerValidationResult(
            signer.Index,
            result.SignerCertificate?.Subject ?? result.SignerId ?? string.Empty,
            result.IsSignatureValid,
            result.IsCertificateChainValid,
            MapIndication(result.Indication),
            result.SubIndication?.ToString(),
            result.SigningTime,
            result.Errors,
            result.Warnings,
            signer.CounterSignatures.Select(MapSigner).ToArray());
    }

    private static ValidationIndication MapIndication(SignatureIndication indication) => indication switch
    {
        SignatureIndication.Valid => ValidationIndication.TotalPassed,
        SignatureIndication.Invalid => ValidationIndication.TotalFailed,
        _ => ValidationIndication.Indeterminate
    };

    private static CadesSignResult ToResult(CadesSigningResult signed, CadesContentTypeCore contentType) =>
        new(signed.SignedArtifact, ToMediaType(contentType), signed.AchievedLevel.ToString(), signed.HasSignatureTimestamp);

    private static CadesContentTypeSimple ToSimpleContentType(CadesContentTypeCore contentType) =>
        contentType switch
        {
            CadesContentTypeCore.Detached => CadesContentTypeSimple.Detached,
            CadesContentTypeCore.Enveloped => CadesContentTypeSimple.Enveloped,
            _ => throw new ArgumentOutOfRangeException(nameof(contentType))
        };

    private static string ToMediaType(CadesContentTypeCore contentType) => contentType switch
    {
        CadesContentTypeCore.Detached => "application/pkcs7-signature",
        CadesContentTypeCore.Enveloped => "application/pkcs7-mime",
        _ => throw new ArgumentOutOfRangeException(nameof(contentType))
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
