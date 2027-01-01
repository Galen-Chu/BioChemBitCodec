# 🧬 BioChemBitCodec

<p align="center">
  <strong>English</strong> | <a href="./README.zh-TW.md">繁體中文</a>
</p>

> **6-bit Isomorphic Engine bridging DNA/RNA Codons, I Ching 64 Hexagrams, Human Design Rave Mandala, Sigil Circuits, and Generative Kaleidoscope Mandalas** — built in Pure C# (`netstandard2.1`, zero `UnityEngine` dependency) for Unity UPM & standalone `.NET`.

🌐 **Live Interactive Web Workbench (GitHub Pages):**
- English: https://galen-chu.github.io/BioChemBitCodec/?lang=en
- 繁體中文: https://galen-chu.github.io/BioChemBitCodec/?lang=zh-Hant

---

## ✨ Core Mathematical Isomorphism

$$4^3 \text{ DNA/RNA Codons} \;\cong\; 2^6 \text{ I Ching 64 Hexagrams} \;\cong\; 64 \text{ Rave Mandala Gates}$$

### Model A — `BiochemBitCodec` (Default · Purine × Keto 6-bit Encoding)
Each nucleotide encodes two orthogonal molecular axes (mapping cleanly to the Four Images / 四象):

| Base | 2-bit `(Purine, Keto)` | Four Images (四象) | Bitwise `NOT` (Complement) |
|---|---|---|---|
| **G** (Guanine) | `11` | Greater Yang (太陽) | ↔ **C** (`00`) |
| **A** (Adenine) | `10` | Lesser Yang (少陽) | ↔ **U/T** (`01`) |
| **U/T** (Uracil/Thymine) | `01` | Lesser Yin (少陰) | ↔ **A** (`10`) |
| **C** (Cytosine) | `00` | Greater Yin (太陰) | ↔ **G** (`11`) |

Stacking bases 1→2→3 from bottom (`Line 1`, bit 0) to top (`Line 6`, bit 5) guarantees:
1. **`Cuo / 錯卦 (6-bit NOT)` == Exact Watson–Crick Complement** across all 64/64 codons (`AUG #25 Innocence ↔ UAC #46 Pushing Upward`).
2. **`Flip Line 6 (bit 5)` == Exact 3rd-Position Wobble Transition (`A↔G`, `C↔U`)** — **30 of 32** pairs preserve amino-acid / stop identity (only `AUA↔AUG` and `UGA↔UGG` flip start/stop!).
3. **Canonical landmarks align naturally**: `GGG` = `#1 The Creative` (Gly), `CCC` = `#2 The Receptive` (Pro), `AUG` = `#25 Innocence` (Start Met).

### Model B — `RaveMandalaCodec` (Human Design Geometry)
- Full 64-gate Rave Mandala wheel starting at `302°` (`2° Aquarius`, Gate 41 = Start Codon `AUG`), `5.625°` per gate.
- Complete 36 Channels & 9 BodyGraph Centers (`RaveMandala.ActiveChannels` / `DefinedCenters`).

---

## 🧩 Features

- **Pure C# Core (`Runtime/`)**: Zero external NuGet or `UnityEngine` dependencies (`netstandard2.1`, IL2CPP-safe). Includes bilingual (`NameEn`/`NameZh`, `PromptEn`/`PromptZh`) metadata for all 64 King Wen Hexagrams, 8 progressive Sigil Circuit trials, and 4 curated aquatic biology gene presets.
- **Visual Node Editor & Portable JSON (`Runtime/Serialization/`)**: Reflection-free `MinimalJson` + `CircuitJsonSerializer` (`schemaVersion: "1.0"`) shared identically between the Web Node Editor and Unity.
- **DNA / FASTA Sequence Loom (`Runtime/Bio/`)**: Parses single- or multi-record FASTA / raw DNA/RNA sequences (Reading Frame `+1/+2/+3`, Auto-ORF from `AUG` to STOP, one record at a time), tracks sliding-window Human Design channel ignition & GC%, and exports Unity shader animation keyframe JSON (`ToAnimationJson()`).
- **Unity 2D URP & Built-in Integration (`Unity/`, `Editor/`, `Samples~/`)**:
  - Native `ScriptableObject` assets (`SigilCircuitLevelAsset`, `FastaSequenceAsset`)
  - 1-click Editor menu (`Setup 2D Mandala Scene`, `Import Circuit JSON as ScriptableObject`, `Generate Built-in 8 Levels + 4 Aquatic FASTA Assets`)
  - **Playable puzzles** (`PuzzleGameController`): all eight levels inside Unity with a gate palette, drag-and-wire board, undo, hints, sounds, saved progress and EN / 繁中 text
  - `MandalaStrokeRenderer` draws each node or codon at its real gate angle and each completed channel as a beam
  - Custom Inspector verification & JSON export, `KaleidoscopeMandala.shader` (URP 2D & Built-in), and `MandalaRecorderHook` for deterministic 60fps MP4 capture with **Unity Recorder**.

---

## 📁 Repository Structure

```text
BioChemBitCodec/
├── package.json                               # Unity Package Manager (UPM) manifest
├── Runtime/                                   # Pure C# (netstandard2.1, zero UnityEngine dependency)
│   ├── Core/                                  # Nucleotide, Codon, GeneticCode, HexagramTable (EN/ZH), Codecs, RaveMandala
│   ├── Circuits/                              # BitOperators, CircuitGraph simulator, 8 QA-verified PuzzleLevels (EN/ZH)
│   ├── Mandala/                               # MandalaFieldEmitter (polar fold geometry emitter)
│   ├── Serialization/                         # MinimalJson (IL2CPP-safe) & CircuitJsonSerializer (JSON schema 1.0)
│   └── Bio/                                   # FastaParser, AquaticGenePresets (EN/ZH) & FastaMandalaLoom
├── Unity/                                     # Unity 2D URP & Built-in integration layer
│   ├── ScriptableObjects/                     # SigilCircuitLevelAsset & FastaSequenceAsset
│   ├── Scripts/CodonMandalaController.cs      # Plays puzzles, ScriptableObjects, Web JSON, or FASTA timelines
│   ├── Scripts/PuzzleGameController.cs        # Playable eight-level puzzle game (UI Toolkit)
│   ├── Scripts/MandalaStrokeRenderer.cs       # Arcs and channel beams at real wheel angles
│   ├── Scripts/MandalaRecorderHook.cs         # Fixed-FPS Unity Recorder stepping hook
│   └── Resources/BioChemBitCodec/KaleidoscopeMandala.shader # 2D polar-fold copperplate etching shader
├── Editor/                                    # Unity Editor menu (1-click scene setup, JSON importer, Inspector QA)
├── Samples~/Mandala2DSample/                  # Importable UPM Sample (bilingual HUD bootstrap, Level 8 JSON, GFP FASTA)
├── Tests~/                                    # xUnit tests, web page check, Unity API compile check
└── preview/index.html                         # Bilingual Copperplate Mandala + Node Editor + DNA/FASTA Loom
```

---

## 🚀 Quick Start

### 1. Run Pure C# Unit Tests (`.NET SDK`)
```bash
dotnet test Tests~/BioChemBitCodec.Tests.csproj --configuration Release
```
CI also runs these, neither needs Unity:
```bash
node Tests~/check-web.mjs    # uses the web page in headless Chrome
dotnet build Tests~/UnityCompile/BioChemBitCodec.Editor.csproj    # compiles Unity/ and Editor/ against the Unity API
```

### 2. Install in Unity via Package Manager (UPM)
Requires **Unity 6 (6000.0)** or newer. Tested on 6000.5.

1. Open Unity **Window → Package Manager → `+` → Add package from git URL...**
2. Paste:
   ```text
   https://github.com/Galen-Chu/BioChemBitCodec.git
   ```
   Add `#v0.4.0` to the end to stay on that version.
3. From Unity's top menu bar, click:
   - **`BioChemBitCodec → 1. Setup 2D Mandala Scene (URP & Built-in)`**
   - **`BioChemBitCodec → 3. Generate Built-in 8 Levels + 4 Aquatic FASTA Assets`**
   - **`BioChemBitCodec → 4. Setup Playable Puzzle Scene`** to play the eight levels
   *(Or import **Mandala 2D Sample** from the Package Manager Samples tab.)*
4. Press **Play** — or pair `MandalaRecorderHook` with **Unity Recorder** for fixed 60fps MP4 rendering.

#### Playing the puzzles
Run menu **4** and press **Play**, or add `PuzzleGameController` to an empty GameObject. Add a gate from the palette, click a right port and then a left port to connect them, and click a connected left port to unplug it. Solving a level opens the next one.

#### Playing your own levels
1. Draw the **solution** in the web node editor, set the victory conditions and a description, tick the gates to offer, and export the JSON.
2. Import it in Unity with menu **2**, select the new asset and press **Add to Puzzle Scene** in its Inspector.
3. Press **Play**. Custom levels follow the eight built-in ones and are always open. The player sees only the inputs and outputs and has to rebuild the circuit.

Turn off `Show Built In Levels` on `PuzzleGameController` to play only your own. Levels that cannot be solved are rejected with the reason; gates that start active cannot be used in a level.

#### WebGL font
WebGL has no system fonts: assign a font with Chinese glyphs to `Ui Font` there, otherwise the WebGL build is English only.

### 3. Try the Interactive Web Workbench
Launch https://galen-chu.github.io/BioChemBitCodec/?lang=en (or open `preview/index.html` locally) and switch between **English** and **繁體中文** anytime from the top bar.

## 📝 License
MIT © 2026 Galen Chu
