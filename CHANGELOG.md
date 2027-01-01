# Changelog

Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow [Semantic Versioning](https://semver.org/).

## [0.3.0] - 2027-01-01

### Added
- NCBI genetic code selection (Table 1 / Table 2) for the FASTA loom in C#, Unity and the web workbench. Zebrafish COI uses Table 2.
- `.meta` files, so the package can be installed by git URL.
- Victory rules on the eight built-in puzzles when they are exported or generated as assets.
- CI checks for warnings, the web script, manifests and sample data.

### Changed
- Ambiguous bases (N, R, Y, ...) keep their place in `FastaRecord.RnaSequence` as `N`. Codons containing them are skipped and counted in `AmbiguousCodonCount`. `SkippedCharacters` now counts only characters that are not nucleotide codes.
- `CodonMandalaController` animates a runtime copy of its material during Play. Read `ActiveMaterial` for the animated values.
- The xUnit project moved to `Tests~`.

### Fixed
- Circuits containing the Zong gate can be exchanged between the web editor and Unity.
- Content loaded in `Awake` is no longer replaced when `CodonMandalaController` starts.
- `MandalaRecorderHook` stops at its configured duration.
- The mandala shader is always included in player builds, so the 2D sample no longer fails at startup.

## [0.2.0] - 2026-12-31

- Node editor, FASTA loom, Unity ScriptableObjects, 2D sample, bilingual text and the codon table.
