namespace P7mLinuxToolbox.Core.Abstractions;

public sealed record CadesSignResult(
    byte[] Signature,
    string ContentType,
    string AchievedLevel = "",
    bool HasSignatureTimestamp = false);

public sealed record ExtractionResult(
    byte[] Content,
    bool WasEnveloped);
