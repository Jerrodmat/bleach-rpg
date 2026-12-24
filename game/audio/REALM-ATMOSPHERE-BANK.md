# Optional realm atmosphere performance bank (PIPE09)

Existing original environmental PCM only. No new audio, musical material,
recordings, source substitution, gain, routing or event changes. The direct
original `RealmAtmosphereSynth.RenderBed` remains the universal fallback.

`realm-atmosphere-v1.dat` is optional and default off. Use custom user argument
`--realm-atmosphere-bank` only on the verified Linux x64 Godot 4.8-stable
(official), .NET 10.0.16 runtime. The exact native donor was Debian GNU/Linux
13 (trixie); cross-platform or arbitrary-host bit parity is not asserted.
Never enable by default on Windows or macOS. Unsupported platform or toolchain,
missing bank, wrong fixed header or size, invalid slot bytes: original source.
The old cache remains the sole managed PCM cache and loads only requested beds.

The exact native v109 export was verified against both real `WorldArt.Build`
playback PCM and independent original source rendering in all three realms, and
against all six cold/warm PIPE08 native summary samples. Original source SHA256:
`2420107109274c0514ce2e55867ed7a3a52115e65db4ff124504778c35f50b23`.
The only change to that source for PIPE09 is the one cache-miss expression.
Native summary SHA256: `f5c03d8de03531a3ee9ef21cd322ec3058b08f5f6fa7c8de798862efee3783e6`.
Native export manifest SHA256: `83e658fd0e706e26ee48fd2624b2d74331ba879f359ce4c209eadae99f127da6`.
Bank SHA256: `2e1f4c7007fa02e75ea02d21ede277336266bb90f5d080fe785a76548fcbf583`,
8,064,032 bytes: `INKAMB01` magic + six LE uint32 (1,24000,2,16,288000,7),
then seven enum-order 1,152,000-byte PCM16 stereo interleaved 12-second slots.
Original authorization is the project's own existing bundled source; no
external licenses/resources are required. `RealmAtmosphereBank.cs` pins each
slot SHA. Optional export requires explicit include filter and per-slot seek
verification from mounted PCK; a source file alone is not proof of packing.
