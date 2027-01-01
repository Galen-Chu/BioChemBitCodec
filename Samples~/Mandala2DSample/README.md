# BioChemBitCodec · Unity 2D URP Sample & Recorder Guide

> Supports both **Unity 2D URP (Universal Render Pipeline)** and **Built-in Render Pipeline** (Unity 6 / 6000.0 or newer; tested on 6000.5).  
> 本範例同時支援 **Unity 2D URP** 與 **Built-in Render Pipeline**（Unity 6／6000.0 以上；實測版本為 6000.5）。

---

## English Quick Start

1. **One-Click 2D Scene Setup**: After installing via UPM, open Unity's top menu bar:
   - `BioChemBitCodec → 1. Setup 2D Mandala Scene (URP & Built-in)` — creates an orthographic camera, copperplate etching material, full-screen Mandala quad, `CodonMandalaController`, and `MandalaRecorderHook`.
   - `BioChemBitCodec → 3. Generate Built-in 8 Levels + 4 Aquatic FASTA Assets` — generates editable `SigilCircuitLevelAsset` and `FastaSequenceAsset` ScriptableObjects under `Assets/BioChemBitCodec/`.
2. **Import Web Node Editor JSON**: Export `.json` from the live web workbench (`https://galen-chu.github.io/BioChemBitCodec/?lang=en`), then run `BioChemBitCodec → 2. Import Circuit JSON as ScriptableObject...`.
3. **Runtime Bilingual Sample**: Drop `MandalaSampleBootstrap` onto an empty GameObject in any blank scene and press **Play** (includes a live **EN / 繁中** button).
4. **60fps MP4 Export (Unity Recorder)**: Install `com.unity.recorder`, open **Window → General → Recorder → Recorder Window**, add a **Movie** (MP4 / H.264, 60 FPS, 1080×1080), enable **Enable Capture Framerate On Start** on `MandalaRecorderHook`, and click **START RECORDING**.

---

## 繁體中文快速指南

1. **一鍵建立 2D 曼陀羅場景**：透過 UPM 安裝套件後，在 Unity 頂部選單依序點選：
   - `BioChemBitCodec → 1. Setup 2D Mandala Scene (URP & Built-in)`（自動建立正交攝影機、銅版蝕刻材質、滿版畫布與控制器）
   - `BioChemBitCodec → 3. Generate Built-in 8 Levels + 4 Aquatic FASTA Assets`（在 `Assets/BioChemBitCodec/` 產出 8 關與 4 組水生基因 `ScriptableObject`）
2. **匯入網頁節點編輯器 JSON**：在線上工作台（`https://galen-chu.github.io/BioChemBitCodec/?lang=zh-Hant`）按下「⬇ 匯出 Unity JSON」後，於 Unity 執行 `BioChemBitCodec → 2. Import Circuit JSON as ScriptableObject...` 即可轉成原生 `.asset` 並於 Inspector 按「▶ Run Verification Test」驗證。
3. **執行期雙語範例**：將 `MandalaSampleBootstrap` 掛到空白場景中的空物件並按 **Play**，畫面左上角支援即時切換 **繁中 / EN**。
4. **搭配 Unity Recorder 輸出 60fps MP4**：安裝官方 `com.unity.recorder` 套件，新增 Movie（MP4 / H.264，60 FPS，1080×1080），於 `MandalaRecorderHook` 勾選 **Enable Capture Framerate On Start**，按下 **START RECORDING** 即可輸出零掉幀 DNA 基因曼陀羅動畫。
