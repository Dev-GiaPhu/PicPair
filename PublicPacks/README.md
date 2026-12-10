# Expansion packs / Gói mở rộng

The game reads `catalog.json` from this folder. Each entry lists a pack and its `manifestUrl`.

## Pack manifest

A pack manifest is named `pack.json` and contains:

- `id`, `nameEn`, `nameVi`, `version`, `descriptionEn`, and `descriptionVi`.
- `imageFiles`: 2–60 PNG/JPG image paths relative to `pack.json`.
- `previewImage`: optional image path, also relative to `pack.json`, used as the pack card preview. Choose one of the paths in `imageFiles`; if omitted, the first image is shown.
- `audio`: optional `match`, `mismatch`, and `select` WAV paths. Omitted effects keep the game's default sounds.

Add one catalog entry with matching IDs and the raw GitHub URL of `pack.json`. Preview images are selected in the manifest, so the catalog stays focused on names, descriptions, version, and manifest URL.
