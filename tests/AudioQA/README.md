# Audio QA

The original V2 bank stays immutable as the historical reference. Existing default
`dotnet run -c Release` checks its authored cues; `--movement-bank <old-bank>`
checks the original 280 exact PCM/old SHA and four old movement variants. This
does not write the production sound files.

Run V3 in a separate disposable output directory:

```sh
dotnet run -c Release -- --bake-cinematic /absolute/disposable/ink-v3.dat
dotnet run -c Release -- --cinematic-bank /absolute/disposable/ink-v3.dat
```

The bake rebuilds all 290 production PCM cues deterministically, rereads and
compares each one to the authored exact renderer, rejects old format/duplicate/
corrupt data, maintains peak/RMS/slew/endpoint standards, checks actual
movement/strike/transformation timing contrast and a realistic mixed phrase,
then writes metrics and the OLD/NEW audition reel beside the bank.
Copy only the verified ink-v3.dat to game/audio and explicitly include
audio/ink-v3.dat in non-resource Windows export. V2 is not needed for runtime.
No raw Ogg sources are required; their exact authorized CC0 foley stems and
source provenance are in game/scripts/audio and game/audio/FOLEY-CREDITS.md.
The game synthesizes the same V3 sound design if the bank is absent or invalid;
production must pre-bake. Auditory quality requires actual listening.
