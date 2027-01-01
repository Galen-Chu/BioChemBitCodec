# 🧬 BioChemBitCodec

<p align="center">
  <a href="./README.md">English</a> | <strong>繁體中文</strong>
</p>

> **連結 DNA/RNA 64 密碼子、易經六十四卦、人類圖 Rave Mandala、符陣邏輯電路與萬花筒曼陀羅織機的 6-bit 嚴格同構引擎** —— 以純 C#（`netstandard2.1`、零 `UnityEngine` 相依）打造，支援 Unity UPM 套件匯入與獨立 `.NET` 測試。

🌐 **線上互動工作台（GitHub Pages）：**
- 繁體中文：https://galen-chu.github.io/BioChemBitCodec/?lang=zh-Hant
- English：https://galen-chu.github.io/BioChemBitCodec/?lang=en

---

## ✨ 統一數學同構核心

$$4^3 \text{ DNA/RNA 密碼子} \;\cong\; 2^6 \text{ 易經六十四卦} \;\cong\; 64 \text{ 人類圖閘門}$$

### 模型 A — `BiochemBitCodec`（預設・Purine × Keto 6-bit 生化同構）
每個鹼基以兩個正交的分子化學軸編碼為 2-bit，自然對應易經四象：

| 鹼基 | 2-bit `(嘌呤 Purine, 酮基 Keto)` | 易經四象 | 位元反相 `NOT`（互補配對） |
|---|---|---|---|
| **G**（鳥糞嘌呤） | `11` | 太陽 | ↔ **C** (`00`) |
| **A**（腺嘌呤） | `10` | 少陽 | ↔ **U/T** (`01`) |
| **U/T**（尿嘧啶／胸腺嘧啶） | `01` | 少陰 | ↔ **A** (`10`) |
| **C**（胞嘧啶） | `00` | 太陰 | ↔ **G** (`11`) |

將第 1→2→3 鹼基由下（初爻 `bit 0`）至上（上爻 `bit 5`）堆疊成六爻卦象，可推導出三條精確的數學與生化定律：
1. **錯卦（6-bit `NOT`）= DNA 嚴格 Watson–Crick 互補鏈**：全 64 密碼子 100% 成立（如起始碼 `AUG` #25 天雷無妄 ↔ `UAC` #46 地風升）。
2. **上爻動（翻轉 `bit 5`）= 第 3 鹼基 Wobble 轉換（`A↔G`、`C↔U`）**：32 對中有 **30 對** 維持同義胺基酸或終止碼，僅 `AUA(Ile)↔AUG(Met)` 與 `UGA(STOP)↔UGG(Trp)` 翻轉起止身分。
3. **經典地標自然對齊**：`GGG` = `#1 乾為天`（Gly）、`CCC` = `#2 坤為地`（Pro）、`AUG` = `#25 天雷無妄`（起始碼 Met）。

### 模型 B — `RaveMandalaCodec`（人類圖輪盤對齊）
- 完整 64 閘門輪盤自 `302°`（水瓶座 2°，41 號閘門 = 起始碼 `AUG`）起算，每閘門 `5.625°`。
- 完整 36 條通道與 9 大能量中心通電偵測（`RaveMandala.ActiveChannels` / `DefinedCenters`）。

---

## 🧩 主要功能模組

- **純 C# 核心引擎（`Runtime/`）**：零外部 NuGet 與 `UnityEngine` 相依（`netstandard2.1`、IL2CPP 安全），全 64 卦、12 道符陣試煉與 4 組水生生物基因範本皆內建 **中／英雙語欄位**。
- **拖拉節點編輯器與 Unity JSON 序列化（`Runtime/Serialization/`）**：零 Reflection 的 `MinimalJson` 與 `CircuitJsonSerializer`（`schemaVersion: "1.0"`），網頁端設計的關卡 JSON 可無損匯入 Unity 執行。
- **DNA / FASTA 基因序列織布機（`Runtime/Bio/`）**：解析單條／多條 FASTA 與純鹼基序列（支援 `+1/+2/+3` 讀碼框、Auto-ORF 自 `AUG` 讀到終止碼、多條序列可擇一播放、滑動視窗通道點火與 GC% 統計），內建維多利亞水母 GFP、斑馬魚 COI、小丑魚 RH1 等水生基因範本，並可匯出 Unity Shader 動畫關鍵幀 JSON（`ToAnimationJson()`）。
- **Unity 2D URP / Built-in 整合（`Unity/`、`Editor/`、`Samples~/`）**：
  - 原生 `ScriptableObject` 關卡與基因資產（`SigilCircuitLevelAsset`、`FastaSequenceAsset`）
  - Unity 頂部選單一鍵建置 2D 曼陀羅場景、匯入網頁 JSON 轉 `.asset`、一鍵產出全套內建資產
  - **可遊玩的解謎**（`PuzzleGameController`）：在 Unity 內玩 12 個關卡，含符陣閘選單、拖曳接線、復原、提示、音效、進度保存與中英切換
  - `MandalaStrokeRenderer` 將每個節點或密碼子畫在真實的閘門角度上，並以光束畫出點亮的通道
  - 自訂 Inspector 通關測試按鈕、支援 URP 2D 與 Built-in 的銅版蝕刻萬花筒 Shader（`KaleidoscopeMandala.shader`），以及搭配 **Unity Recorder** 固定 60fps 錄製 MP4 的 `MandalaRecorderHook`。

---

## 🚀 快速開始

### 1. 執行純 C# 單元測試（`.NET SDK`）
```bash
dotnet test Tests~/BioChemBitCodec.Tests.csproj --configuration Release
```
CI 另外執行以下兩項，都不需要安裝 Unity：
```bash
node Tests~/check-web.mjs    # 在無頭 Chrome 操作網頁
dotnet build Tests~/UnityCompile/BioChemBitCodec.Editor.csproj    # 對照 Unity API 編譯 Unity/ 與 Editor/
```

### 2. 在 Unity 透過 Package Manager（UPM）安裝
需要 **Unity 6（6000.0）** 以上，實測版本為 6000.5。

1. 開啟 Unity **Window → Package Manager → `+` → Add package from git URL...**
2. 貼入：
   ```text
   https://github.com/Galen-Chu/BioChemBitCodec.git
   ```
   在網址結尾加上 `#v0.5.0` 可固定在該版本。
3. 點選 Unity 頂部選單：
   - **`BioChemBitCodec → 1. Setup 2D Mandala Scene (URP & Built-in)`**
   - **`BioChemBitCodec → 3. Generate Built-in 12 Levels + 4 Aquatic FASTA Assets`**
   - **`BioChemBitCodec → 4. Setup Playable Puzzle Scene`**（遊玩關卡）
   （或在 Package Manager 的 **Samples** 分頁點選 Import 匯入 **Mandala 2D Sample**）
4. 按下 **Play** 即可運作；搭配 **Unity Recorder** 與 `MandalaRecorderHook` 可輸出無掉幀 60fps MP4 動畫。

#### 遊玩解謎關卡
執行選單 **4** 後按 **Play**，或把 `PuzzleGameController` 掛到空物件上。從選單加入符陣閘，先點右側的埠、再點左側的埠即可接線；點選已接線的左側埠可拔除。過關後會開啟下一關。

#### 遊玩自己設計的關卡
1. 在網頁的節點編輯器畫出**解法**，填入過關條件與說明，勾選要提供給玩家的符陣閘，再匯出 JSON。
2. 在 Unity 執行選單 **2** 匯入，選取產生的資產，按 Inspector 的 **Add to Puzzle Scene**。
3. 按 **Play**，自訂關卡排在內建關卡之後，不必先過關就能開啟。玩家只會看到輸入與輸出，要自己重建電路。

只想玩自訂關卡時，關閉 `PuzzleGameController` 的 `Show Built In Levels`。無法解開的關卡會被拒絕並說明原因；初始啟動的閘不能用在關卡裡。

#### WebGL 字型
WebGL 沒有系統字型，請在 `Ui Font` 指定含中文字的字型；未指定時，WebGL 版只顯示英文。

### 3. 直接開啟線上互動工作台
開啟 https://galen-chu.github.io/BioChemBitCodec/?lang=zh-Hant（或本地開啟 `preview/index.html`），右上角可隨時即時切換 **繁體中文 / English**。

## 📝 授權條款
MIT © 2026 Galen Chu
