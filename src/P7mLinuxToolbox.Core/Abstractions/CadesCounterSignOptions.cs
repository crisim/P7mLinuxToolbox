namespace P7mLinuxToolbox.Core.Abstractions;

/// <summary>Options for countersigning an existing CAdES signature.</summary>
public sealed record CadesCounterSignOptions(
    byte[] Signature,
    Pkcs11SignerSpec Signer,
    int SignerIndex = 0)
{
    public byte[] Signature { get; } = Signature is { Length: > 0 }
        ? Signature
        : throw new ArgumentException("The signature content cannot be empty.", nameof(Signature));

    public Pkcs11SignerSpec Signer { get; } = Signer ?? throw new ArgumentNullException(nameof(Signer));
}
