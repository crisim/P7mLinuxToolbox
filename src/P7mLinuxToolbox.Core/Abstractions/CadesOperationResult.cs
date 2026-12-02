namespace P7mLinuxToolbox.Core.Abstractions;

public sealed record CadesSignResult(
    byte[] Signature,
    string ContentType);

public sealed record ExtractionResult(
    byte[] Content,
    bool WasEnveloped);
