# BioChemBitCodec · Unity 2D URP Sample & Recorder Guide

本範例同時支援 **Unity 2D URP（Universal Render Pipeline）** 與 **Built-in Render Pipeline**（Unity 2021.3 LTS ～ Unity 6）。

## 1. 一鍵建立 2D 曼陀羅場景（最推薦）
安裝 UPM 套件後，在 Unity 頂部選單依序點選：
1. **`BioChemBitCodec → 1. Setup 2D Mandala Scene (URP & Built-in)`**
   自動建立正交攝影機、銅版蝕刻材質、滿版曼陀羅畫布，並掛載 `CodonMandalaController` 與 `MandalaRecorderHook`。
2. **`BioChemBitCodec → 3. Generate Built-in 8 Levels + 4 Aquatic FASTA Assets`**
   在 `Assets/BioChemBitCodec/` 自動產出 8 個可編輯的 `SigilCircuitLevelAsset` 與 4 個水生生物 `FastaSequenceAsset`（`ScriptableObject`）。
3. 選取 `BioChemBitCodec_MandalaCanvas`，在 Inspector 切換 `Playback Mode` 並拖入任一 Asset，按 **Play** 即可觀看！

## 2. 匯入網頁節點編輯器產出的 JSON
在網頁原型（`preview/index.html` 或 GitHub Pages）按下 **「⬇ 匯出 Unity JSON」** 後：
- 在 Unity 點選 **`BioChemBitCodec → 2. Import Circuit JSON as ScriptableObject...`** 選取該 `.json`，即可轉為原生 `.asset` 並在 Inspector 直接按 **「▶ Run Verification Test」** 驗證或微調。

## 3. 搭配 Unity Recorder 輸出 60fps MP4 動畫影片
1. 於 Package Manager 安裝官方套件 **`com.unity.recorder`**。
2. 開啟 **Window → General → Recorder → Recorder Window**，新增 **Movie**（MP4 / H.264，60 FPS，1080×1080）。
3. 在 `BioChemBitCodec_MandalaCanvas` 的 `MandalaRecorderHook` 設定 `captureFps = 60` 與 `deterministicCapture = true`，按下 **START RECORDING** 即可輸出零掉幀的 DNA 基因演化曼陀羅動畫。
