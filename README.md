# 🧬 BioChemBitCodec

> **6-bit Isomorphic Engine bridging DNA/RNA Codons, I Ching 64 Hexagrams, Human Design Rave Mandala, Sigil Circuits, and Generative Kaleidoscope Mandalas** — built in Pure C# (`netstandard2.1`) for Unity UPM & standalone `.NET`.

---

## ✨ Core Mathematical Isomorphism · 統一數學核心

$$4^3 \text{ DNA/RNA Codons} \;\cong\; 2^6 \text{ I Ching 64 Hexagrams} \;\cong\; 64 \text{ Rave Mandala Gates}$$

### Model A — `BiochemBitCodec` (Default · Purine × Keto 6-bit Isomorphism)
Each nucleotide encodes two orthogonal molecular axes (對應易經四象):

| Base | 2-bit `(Purine, Keto)` | 易經四象 | Bitwise `NOT` (Complement) |
|---|---|---|---|
| **G** (Guanine) | `11` | 太陽 | ↔ **C** (`00`) |
| **A** (Adenine) | `10` | 少陽 | ↔ **U/T** (`01`) |
| **U/T** (Uracil/Thymine) | `01` | 少陰 | ↔ **A** (`10`) |
| **C** (Cytosine) | `00` | 太陰 | ↔ **G** (`11`) |

Stacking bases 1→2→3 from bottom (`初爻`, bit 0) to top (`上爻`, bit 5) guarantees:
1. **`錯卦 (6-bit NOT)` == exact Watson-Crick Complement** across all 64/64 codons (`AUG #25 天雷無妄 ↔ UAC #46 地風升`).
2. **`上爻動 (Flip bit 5)` == 3rd-position Wobble Transition (`A↔G`, `C↔U`)** — **30 of 32** pairs are synonymous mutations (the hexagram & Mandala shift while the translated amino acid stays identical; only `AUA↔AUG` and `UGA↔UGG` flip start/stop!).
3. **Classic landmarks align naturally**: `GGG` = `#1 乾為天` (Gly), `CCC` = `#2 坤為地` (Pro), `AUG` = `#25 天雷無妄` (Start Met).

### Model B — `RaveMandalaCodec` (Human Design Alignment)
- Full 64-gate Rave Mandala wheel starting at `302°` (`2° Aquarius`, Gate 41 = Start Codon `AUG`), `5.625°` per gate.
- Complete 36 Channels & 9 BodyGraph Centers (`RaveMandala.ActiveChannels` / `DefinedCenters`) aligned with `TASK-Schedule`.

---

## 📁 Repository Structure

```text
BioChemBitCodec/
├── package.json                               # Unity Package Manager (UPM) manifest
├── Runtime/                                   # Pure C# (netstandard2.1, zero UnityEngine dependency)
│   ├── BioChemBitCodec.asmdef
│   ├── BioChemBitCodec.csproj
│   ├── Core/                                  # Nucleotide, Codon, GeneticCode, HexagramTable, Codecs, RaveMandala
│   ├── Circuits/                              # BitOperators, CircuitGraph simulator, 8 QA-verified PuzzleLevels
│   └── Mandala/                               # MandalaFieldEmitter (polar fold geometry emitter)
├── Unity/                                     # Unity 2D URP / Built-in integration layer
│   ├── BioChemBitCodec.Unity.asmdef
│   ├── Scripts/CodonMandalaController.cs      # MonoBehaviour driving simulation → shader uniforms
│   ├── Scripts/MandalaRecorderHook.cs         # Fixed-FPS Unity Recorder stepping hook
│   └── Shaders/KaleidoscopeMandala.shader     # 2D polar-fold copperplate etching shader
├── Tests/                                     # xUnit test suite (`dotnet test`)
└── preview/index.html                         # Self-contained Copperplate Mandala + Sigil Circuit web prototype
```

---

## 🚀 Quick Start

### 1. Run Pure C# Tests (`.NET SDK`)
```bash
dotnet test Tests/BioChemBitCodec.Tests.csproj
```

### 2. Install in Unity via Package Manager (UPM)
1. Open Unity **Window → Package Manager → `+` → Add package from git URL...**
2. Paste:
   ```text
   https://github.com/Galen-Chu/BioChemBitCodec.git
   ```
3. Attach `CodonMandalaController` to a GameObject, assign a Material using `BioChemBitCodec/KaleidoscopeMandala`, and press Play (or pair with `MandalaRecorderHook` + **Unity Recorder** for fixed 60fps MP4 output).

### 3. Try the Interactive Web Prototype
Open `preview/index.html` directly in any browser to test 6-bit Sigil Circuits, live codon/hexagram/amino-acid translation, Human Design channel ignition, and real-time Copperplate Kaleidoscope Mandala weaving.

## 📝 License
MIT © 2026 Galen Chu
