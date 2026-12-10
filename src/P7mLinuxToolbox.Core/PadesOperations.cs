// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using Microsoft.Extensions.Logging.Abstractions;
using P7mLinuxToolbox.Core.Abstractions;
using SimpleSign.Core.Http;
using SimpleSign.Core.Signing;
using SimpleSign.Core.Validation;
using SimpleSign.PAdES;
using SimpleSign.PAdES.Pdf;
using SimpleSign.PAdES.Signing;
using SimpleSign.PAdES.Validation;
using SimpleSign.Signers.Pkcs11;
using CoreValidationIndication = P7mLinuxToolbox.Core.Abstractions.ValidationIndication;

namespace P7mLinuxToolbox.Core;

/// <summary>PAdES facade over SimpleSign. CLI and GUI depend on this class, not on SimpleSign directly.</summary>
public sealed class PadesOperations : IPadesOperations
{
    public async ValueTask<PadesSignResult> SignAsync(PadesSignOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var profile = ToProfile(options.Level, options.TsaUrl, options.Timestamper);
        var builder = PadesSigner.Document(options.PdfDocument).WithLevel(profile);
        if (options.Timestamper is not null)
            builder = builder.WithHttpClientProvider(new PluginTimestampHttpClientProvider(options.Timestamper));
        builder = ApplyVisibleOptions(builder, options.VisibleSignature);

        if (options.Certificate is { } certificate)
        {
            var signed = await builder
                .WithCertificate(certificate)
                .SignWithDetailsAsync(cancellationToken);
            return ToResult(signed);
        }

        if (options.RemoteSigner is { } remote)
        {
            var adapter = new RemoteSignerAdapter(remote);
            var remoteSigned = await builder
                .WithExternalSigner(remote.Certificate, adapter, remote.Chain)
                .SignWithDetailsAsync(cancellationToken);
            return ToResult(remoteSigned);
        }

        using var token = Pkcs11Signer.Open(ToPkcs11Options(options.Signer!));
        var tokenSigned = await builder
            .WithExternalSigner(token.Certificate, token, token.Chain)
            .SignWithDetailsAsync(cancellationToken);
        return ToResult(tokenSigned);
    }

    public async ValueTask<ValidationReport> VerifyAsync(PadesVerifyOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var validationOptions = new ValidationOptions
        {
            CheckRevocation = false,
            TrustSystemRoots = options.TrustSystemRoots,
            Level = ValidationLevel.BasicSignatures,
            TrustedRoots = options.TrustAnchors?.ToArray() ?? []
        };

        var validator = new PdfSignatureValidator(
            new DefaultHttpClientProvider(),
            validationOptions,
            NullLogger<PdfSignatureValidator>.Instance);

        await using var stream = new MemoryStream(options.PdfDocument, writable: false);
        var results = await validator.ValidateAsync(stream, string.Empty, cancellationToken);

        var signers = results
            .Select((r, index) => MapSigner(index, r))
            .ToArray();

        return new ValidationReport(signers, PolicyName: ValidationPolicy.Name);
    }

    public async ValueTask<int> CountSignaturesAsync(byte[] pdfDocument, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdfDocument);
        if (pdfDocument.Length == 0)
            throw new ArgumentException("The PDF document cannot be empty.", nameof(pdfDocument));

        await using var stream = new MemoryStream(pdfDocument, writable: false);
        var fields = await PdfStructureReader.ReadSignatureFieldsAsync(stream, NullLogger.Instance, cancellationToken);
        return fields.Count;
    }

    public async ValueTask<IReadOnlyList<string>> ListEmptySignatureFieldsAsync(byte[] pdfDocument, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pdfDocument);
        if (pdfDocument.Length == 0)
            throw new ArgumentException("The PDF document cannot be empty.", nameof(pdfDocument));

        await using var stream = new MemoryStream(pdfDocument, writable: false);
        return await PdfStructureReader.ReadEmptySignatureFieldNamesAsync(stream, cancellationToken);
    }

    private static PadesSignerBuilder ApplyVisibleOptions(PadesSignerBuilder builder, PadesVisibleSignatureOptions? visible)
    {
        if (visible is null) return builder;

        SignatureAppearance? appearance = null;
        if (visible.Placement is not null || visible.ImagePng is { Length: > 0 } || visible.ImageJpeg is { Length: > 0 })
        {
            var showReason = !string.IsNullOrWhiteSpace(visible.Reason);
            var showLocation = !string.IsNullOrWhiteSpace(visible.Location);

            appearance = visible.Placement is { } rect
                ? new SignatureAppearance
                {
                    Page = rect.Page,
                    X = rect.X,
                    Y = rect.Y,
                    Width = rect.Width,
                    Height = rect.Height,
                    ShowDate = visible.ShowDate,
                    ShowReason = showReason,
                    ShowLocation = showLocation,
                    BackgroundImageFit = SignatureImageFit.Contain,
                    BackgroundImagePosition = SignatureImagePosition.Left
                }
                : new SignatureAppearance
                {
                    AutoPosition = true,
                    ShowDate = visible.ShowDate,
                    ShowReason = showReason,
                    ShowLocation = showLocation,
                    BackgroundImageFit = SignatureImageFit.Contain,
                    BackgroundImagePosition = SignatureImagePosition.Left
                };

            if (visible.ImagePng is { Length: > 0 } png)
                appearance = appearance.WithBackgroundImagePng(png);
            else if (visible.ImageJpeg is { Length: > 0 } jpeg)
                appearance = appearance.WithBackgroundImageJpeg(jpeg);
        }

        var existingField = string.IsNullOrWhiteSpace(visible.ExistingFieldName) ? null : visible.ExistingFieldName;
        var fieldName = existingField is null && !string.IsNullOrWhiteSpace(visible.FieldName)
            ? visible.FieldName
            : new SignatureFieldOptions().FieldName;

        builder = builder.WithFieldOptions(new SignatureFieldOptions
        {
            Reason = visible.Reason,
            Location = visible.Location,
            ExistingFieldName = existingField,
            FieldName = fieldName,
            Appearance = appearance
        });

        if (existingField is not null)
            builder = builder.WithExistingField(existingField);

        return builder;
    }

    private static SignerValidationResult MapSigner(int index, SignatureValidationResult result) =>
        new(
            index,
            result.SignerCertificate?.Subject ?? result.SignerName ?? result.SignerId ?? string.Empty,
            result.IsSignatureValid && result.IsIntegrityValid,
            result.IsCertificateChainValid,
            MapIndication(result.Indication),
            result.SubIndication?.ToString(),
            result.SigningTime,
            result.Errors,
            result.Warnings,
            []);

    private static CoreValidationIndication MapIndication(SignatureIndication indication) => indication switch
    {
        SignatureIndication.Valid => CoreValidationIndication.TotalPassed,
        SignatureIndication.Invalid => CoreValidationIndication.TotalFailed,
        _ => CoreValidationIndication.Indeterminate
    };

    private static PadesSignResult ToResult(PadesSigningResult signed) =>
        new(signed.SignedArtifact, signed.AchievedLevel.ToString(), signed.HasSignatureTimestamp);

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
