// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Cristian Antonioli (crisim)

using CommunityToolkit.Mvvm.ComponentModel;
using P7mLinuxToolbox.Core.Abstractions;

namespace P7mLinuxToolbox.Gui.ViewModels;

/// <summary>Read-only list shown after a successful smart-card or PFX test.</summary>
public sealed class CertificateListViewModel : ObservableObject
{
    public CertificateListViewModel(
        IReadOnlyList<SigningCertificateInfo> certificates,
        UiStrings strings,
        string hint)
    {
        Strings = strings ?? throw new ArgumentNullException(nameof(strings));
        Hint = hint ?? string.Empty;
        Items = certificates.Select(item => new CertificateListItem(item, strings)).ToArray();
    }

    public UiStrings Strings { get; }

    /// <summary>Source-specific explanation: tested token or tested certificate file.</summary>
    public string Hint { get; }

    public IReadOnlyList<CertificateListItem> Items { get; }
}

/// <summary>Pre-formatted certificate row, so the view stays free of formatting logic.</summary>
public sealed class CertificateListItem
{
    public CertificateListItem(SigningCertificateInfo certificate, UiStrings strings)
    {
        Subject = certificate.Subject;
        LabelLine = string.IsNullOrWhiteSpace(certificate.Label)
            ? string.Empty
            : strings.CertificateLabelFormat(certificate.Label);
        IssuerLine = strings.CertificateIssuerFormat(certificate.Issuer);
        ValidityLine = strings.CertificateValidUntilFormat(
            certificate.NotAfter.ToLocalTime().ToString("d"));
        ThumbprintLine = strings.CertificateThumbprintFormat(certificate.Thumbprint);

        var token = string.Join(
            " · ",
            new[] { certificate.TokenLabel, certificate.TokenSerialNumber }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
        TokenLine = string.IsNullOrWhiteSpace(token) ? string.Empty : strings.CertificateTokenFormat(token);
    }

    public string Subject { get; }
    public string LabelLine { get; }
    public string IssuerLine { get; }
    public string ValidityLine { get; }
    public string TokenLine { get; }
    public string ThumbprintLine { get; }

    public bool HasLabel => LabelLine.Length > 0;
    public bool HasToken => TokenLine.Length > 0;
}
