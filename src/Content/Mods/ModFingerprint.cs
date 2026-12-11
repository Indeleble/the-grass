using System;

namespace TheGrass.Content.Mods;

public static class ModFingerprint
{
    /// <returns>The SHA-256 fingerprint of the files the game loads from a mod (ADR-0021 D9).</returns>
    public static byte[] Of(DiscoveredMod mod) => throw new NotImplementedException();
}
