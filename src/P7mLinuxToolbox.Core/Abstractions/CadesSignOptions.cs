namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for signing a byte payload as CAdES/P7M.</summary>
public sealed record CadesSignOptions(
    byte[] Content,
    Pkcs11SignerSpec Signer,
    CadesContentType ContentType = CadesContentType.Enveloped,
    AdesLevel Level = AdesLevel.BasicB)
{
    public byte[] Content { get; } = Content is { Length: > 0 }
        ? Content
        : throw new ArgumentException("The signed content cannot be empty.", nameof(Content));

    public Pkcs11SignerSpec Signer { get; } = Signer ?? throw new ArgumentNullException(nameof(Signer));
}
