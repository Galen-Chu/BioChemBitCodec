# Changelog

Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.5.0] - 2027-01-01

### Added
- Four more built-in puzzles, in Unity and on the web page. They use the Square (NAND) and Sextile (XNOR) gates, which the web node editor can now add directly.
- Puzzle game: **Undo**, **Hint**, sounds, a check mark on solved levels and **Clear progress**.
- `PuzzleSession.Undo` and `PuzzleSession.GetHint`. Following the hints always solves the level.

## [0.4.0] - 2027-01-01

### Added
- Custom levels can be played in Unity: add level assets to `PuzzleGameController` with the **Add to Puzzle Scene** button in their Inspector, or call `AddLevel` at runtime. Levels that cannot be solved are rejected with the reason.
- `PuzzleLevel.FromDocument` makes a playable level from any circuit document.
- Circuit JSON: optional `palette`, the gates offered to the player besides those of the solution.
- Web node editor: level description and the gates offered to the player.
- FASTA texts with several records: choose which one to weave, in C# (`recordIndex`), on Unity components and assets, and in the web loom.
- Web node editor: target codon and target amino acid as victory conditions.
- CI compiles the Unity and Editor code against the Unity 6 API and uses the web page in headless Chrome.

### Changed
- Auto-ORF ends at the first in-frame STOP. It used to read on to the end of the sequence.
- `CircuitJsonSerializer.FromJson` and the web import reject circuits that cannot run, such as a wire to a missing node, and name the problem.
- The web loom computes GC% over the whole sequence, like the C# loom.
- The minimum version is now Unity 6 (6000.0). Unity 2021.3 was listed before but never tested.

### Fixed
- The web node editor keeps the codon and amino acid conditions, the output node, the description and the fold symmetry of an imported circuit when exporting it again.
- Menu **2. Import Circuit JSON** shows a dialog when a file cannot be imported.
- `MandalaRecorderHook` no longer clears the capture rate after its configured duration. Longer Unity Recorder videos changed speed from that point on.
- The puzzle UI is English in WebGL builds without a `Ui Font`, instead of showing empty labels.
- The line button of a Flip line gate was empty in WebGL builds without a `Ui Font`.
- WebGL builds no longer log that `MeshCollider` does not exist, and the package compiles in projects without the physics module.
- The output node of a puzzle is no longer cut off in windows that are not 16:9.

## [0.3.0] - 2027-01-01

### Added
- NCBI genetic code selection (Table 1 / Table 2) for the FASTA loom in C#, Unity and the web workbench. Zebrafish COI uses Table 2.
- `.meta` files, so the package can be installed by git URL.
- Victory rules on the eight built-in puzzles when they are exported or generated as assets.
- CI checks for warnings, the web script, manifests and sample data.

- `PuzzleGameController` and the menu item **4. Setup Playable Puzzle Scene**: the eight levels can be played in Unity.
- `PuzzleSession`, a UI-independent model of one puzzle attempt, with a gate palette and gate limit per level.
- `MandalaStrokeRenderer` draws circuit and FASTA strokes at their gate angles.
- `CodonMandalaController.LoadSimulation` shows a circuit simulated elsewhere.
- Web node editor: auto-layout, clear canvas and a dashed preview while wiring.
- Web codon table: Model A / Model B switch, shared with the loom.

### Changed
- Ambiguous bases (N, R, Y, ...) keep their place in `FastaRecord.RnaSequence` as `N`. Codons containing them are skipped and counted in `AmbiguousCodonCount`. `SkippedCharacters` now counts only characters that are not nucleotide codes.
- `CodonMandalaController` animates a runtime copy of its material during Play. Read `ActiveMaterial` for the animated values.
- The package declares the built-in UI Toolkit and IMGUI modules it uses as dependencies.
- The xUnit project moved to `Tests~`.

### Fixed
- The web node editor exports the codec of the circuit itself instead of the codec selected in the loom.
- Circuits containing the Zong gate can be exchanged between the web editor and Unity.
- Content loaded in `Awake` is no longer replaced when `CodonMandalaController` starts.
- `MandalaRecorderHook` stops at its configured duration.
- The mandala shader is always included in player builds, so the 2D sample no longer fails at startup.

## [0.2.0] - 2026-12-31

- Node editor, FASTA loom, Unity ScriptableObjects, 2D sample, bilingual text and the codon table.
