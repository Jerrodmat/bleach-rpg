namespace BleachRpg.Core.Netcode;

public enum TransportMode
{
    SoloLoopback,
    DirectEnetUdp,
    EosConnectP2P
}

public enum RealmId
{
    KarakuraTown,
    Seireitei,
    HuecoMundo,
    UraharaUnderground,
    InnerWorld
}

/// <summary>
/// Bandwidth-safe 60Hz client input packet.
/// Notice Beam Clash mash/pour inputs are piggybacked here (never separate RPCs per keypress).
/// </summary>
public readonly record struct CombatInputCmd(
    uint Sequence,
    int ClientTick,
    float MoveX,
    float MoveZ,
    float MoveY,
    bool LightAttackPressed,
    bool HeavyAttackPressed,
    bool GuardHeld,
    bool BlinkPressed,
    bool OverlayCancelPressed,
    bool ReleasePressed,
    bool BeamPourHeld,
    byte ClashBeatPulseMask,
    int RequestedHotbarSlot);

public sealed record CharacterSaveSnapshot(
    string CharacterId,
    string AccountId,
    string Name,
    string RaceId,
    int ReiatsuGrade,
    float PillarZanjutsu,
    float PillarHoho,
    float PillarHakuda,
    float PillarArts,
    RealmId CurrentRealm,
    long SaveVersion,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Persistence boundary shared between Local Loopback JSON cache, Cloudflare Workers/D1 ($0/mo),
/// and co-located SQLite WAL ($5.35/mo VPS).
/// </summary>
public interface IPersistenceProvider
{
    Task<CharacterSaveSnapshot?> LoadCharacterAsync(string characterId, CancellationToken ct = default);
    Task<bool> SaveCharacterAsync(CharacterSaveSnapshot snapshot, CancellationToken ct = default);
}
