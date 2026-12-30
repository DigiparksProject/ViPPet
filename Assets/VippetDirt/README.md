# Vippet dirt layer

Makes the Vippet look dirty when its hygiene is low.

- Hygiene 60 or higher: clean (no extra rendering at all).
- Below 60: the fur gets greyer and faint smudges appear.
- Below 30: clearly visible dirt patches, more on the lower body.
- The look fades smoothly as hygiene changes, so washing fades it back to clean.

## How it works
- `VippetDirtLayer` (on the ViPPet, ViPPetEndGame, ViPPetLeaderBoard and ViPPetRunner prefabs) reads hygiene and,
  when there is dirt to show, adds `mat_VippetDirt` as an extra material on the body renderers of the spawned model.
- `VippetDirtOverlay.shader` multiplies (darkens) what the toon shader drew. The toon shader (`StylizedShaderGraph`)
  and its materials are not changed.
- Only renderers with a material whose name contains "Body" get dirty, so eyes and equipped items stay clean.

## Tuning
- The look (colours, strength, patch size, coverage, more dirt low on the body): `mat_VippetDirt`.
- The thresholds (60 / 30), Start Dirtiness (how visible it is right below 60), fade speed and a **Preview Hygiene** slider for testing in Play mode: the
  `VippetDirtLayer` component on the prefabs.

## Removing it
1. Remove the `VippetDirtLayer` component from the four prefabs above (in `Prefabs/Systems`).
2. Delete this `VippetDirt` folder.
Nothing else references it.
