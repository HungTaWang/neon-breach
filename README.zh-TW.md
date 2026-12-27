<div align="center">
  <h1>NEON BREACH</h1>
  <p>以 C#（.NET 10）與 Raylib-cs 打造的 Cyberpunk 2D 屋頂動作與駭客視窗遊戲，採用邏輯與渲染完全解耦的 60 Hz 模擬核心、自訂 GLSL 330 着色器、即時記憶體 PCM 合成音效，並支援免安裝單檔發佈。</p>

  <p>
    <a href="https://github.com/HungTaWang/neon-breach/actions/workflows/ci.yml">
      <img src="https://github.com/HungTaWang/neon-breach/actions/workflows/ci.yml/badge.svg" alt="CI" />
    </a>
    <a href="https://github.com/HungTaWang/neon-breach/releases/latest">
      <img src="https://img.shields.io/github/v/release/HungTaWang/neon-breach" alt="Latest Release" />
    </a>
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/license-MIT-blue.svg" alt="License: MIT" />
    </a>
  </p>

  <p>
    <a href="#安裝與快速開始">安裝說明</a>
    &middot;
    <a href="#軟體工程設計亮點">工程架構亮點</a>
    &middot;
    <a href="https://github.com/HungTaWang/neon-breach/releases/latest">下載 v0.1.0</a>
    &middot;
    <a href="README.md">English</a>
  </p>
</div>

![NEON BREACH 標題封面與操作導覽](docs/screenshot-title.png)

![NEON BREACH 實戰戰鬥畫面](docs/screenshot-gameplay.png)


## 遊戲特點與軟體工程亮點

### 核心玩法設計
- **高節奏武士刀戰鬥與彈反** — 在三層 Z 字型垂直立體高樓關卡迎戰遠程企業步兵（Trooper）、空中砲艇（Gunship）與近戰刀客（Blader）；可揮刀格擋彈反子彈或與近戰攻擊拚刀，消耗 `2 RAM` 發動無敵居合衝刺斬，或在 `0 RAM` 時長壓維持觸發 `Neural Heat`（扣血換取攻速與攻擊力超頻）。
- **Breach Time 戰術慢動作系統** — 按住 `L` 或滑鼠右鍵將世界時間放慢為 `0.20x`，產生彩色沙德威斯坦殘影，並以黃色戰術框標示玩家周圍 `340 px` 內的敵軍單位與未反彈敵方子彈，搭配 `[1] Short Circuit` 與 `[2] Overload` Quickhack。

### 軟體工程設計亮點

1. **無頭模擬層與渲染層徹底解耦（`Game.Core` / `Game.Desktop`）**
   - `Game.Core` 完全不參考 `Raylib-cs` 或任何視窗／GPU API。物理、AABB 碰撞、土狼時間（`0.10 s`）、跳躍預輸入緩衝（`0.12 s`）、打擊頓幀（`0.055 s`）、敵軍 AI 與動畫狀態機皆以固定 `60 Hz` 步長（`GameConfig.FixedDeltaTime = 1f / 60f`）確定性推進。
   - 因為模擬與畫面分離，`tests/Game.Core.Tests` 的 **18 項 xUnit 單元測試**可在無顯示卡的 CI 環境直接高速驗證核心玩法。

2. **事件驅動的領域與視聽分離架構**
   - `GameWorld.Step()` 每個邏輯幀只輸出型別化的 `GameEventType` 領域事件（例如 `Slash`、`Parry`、`IaijutsuDash`、`NeuralHeatSurge`、`EnemyFired`、`QuickhackOverload`），由 `VfxRenderer` 與 `SynthAudio` 訂閱消費，避免物理狀態與特效／音效狀態互相污染。

3. **離屏 HDR 合成與自訂 GLSL 330 Shader 管線**
   - 場景先繪製進離屏 `RenderTexture2D`（依序疊加遠景大都會視差層、建築立面變體、屋頂物件、裁切後的垂直翻轉積水倒影、殘影、角色與依世界燈區染色的雨絲），最後通過三支 Fragment Shader 合成：
     - `bloom.fs`：雙環門檻發光 Bloom、邊緣色散（Chromatic Aberration）、Breach Time 掃描線與 Neural Heat 像素抖動模糊故障特效。
     - `afterimage.fs`：殘影切片溶解着色器。
     - `slash.fs`：非對稱 UV 月牙刀光帶與邊緣數位溶解效果。

4. **零外部音檔的即時記憶體 PCM 音效合成（`SynthAudio`）**
   - 不依賴外部 `.wav` 或 `.ogg` 素材檔案，啟動時在記憶體直接合成 44.1 kHz 循環 Darksynth 配樂與 14 種多層電子合成音效，透過 `GCHandle` 釘選記憶體並以 `Raylib.LoadMusicStreamFromMemory` 載入，同時依 Breach Time／Neural Heat 動態調整音高與音量。

5. **內嵌資源打包與系統層工程細節**
   - 所有 14 張貼圖與 3 支 `.fs` Shader 皆以 `<EmbeddedResource>` 編譯進組件，執行期透過 `Assembly.GetManifestResourceStream` 讀取，使 `NeonBreach.exe` 能完整單檔攜帶，不依賴外部 `Assets/` 資料夾。
   - `WindowsInputGuard` 於啟動視窗前呼叫 Win32 `imm32.dll`（`ImmDisableIME`、`ImmAssociateContext`）與 `user32.dll`（`ActivateKeyboardLayout`），防止中文／注音輸入法攔截遊戲移動與攻擊按鍵。
   - `SaveStore` 將版本化 JSON 存檔寫入 `%LOCALAPPDATA%\NeonBreach\save.json`，並處理 `JsonException`／`IOException` 毀損容錯，保持遊戲主程式目錄乾淨唯讀安全。

6. **嚴格品質閘門與自動化 CI / Release**
   - `Directory.Build.props` 全方案啟用 .NET 10、`Nullable=enable`、`AnalysisLevel=latest` 與 `TreatWarningsAsErrors=true`（零警告強制失敗）。
   - 專案內含獨立 `.editorconfig` 與 `.gitattributes`，確保本機與 GitHub Actions `windows-latest` 的 `dotnet format --verify-no-changes` 檢查完全一致。

## 安裝與快速開始

### 方式一：Windows 玩家免安裝直接遊玩（推薦）

適用於任何 Windows 10 / 11（64 位元）電腦，**不需要安裝 .NET**：

1. 前往 [GitHub Releases 最新版本（v0.1.0）](https://github.com/HungTaWang/neon-breach/releases/latest) 下載 **`NeonBreach-win-x64.zip`**。
2. 將 `.zip` 壓縮檔**完整解壓縮**到任意資料夾（例如 `C:\Games\NeonBreach\`）。
3. 雙擊資料夾內的 **`NeonBreach.exe`** 即可開始遊戲。
4. **若 Windows Defender SmartScreen 出現藍底提示「Windows 已保護您的電腦」**：
   - 因獨立專案尚未購買商業程式碼簽章憑證，初次執行可能會跳出安全提醒。
   - 請點選 **「其他資訊」** → **「仍要執行」** 即可正常遊玩。
5. **存檔位置與移除方式**：
   - 遊戲紀錄存放於 `%LOCALAPPDATA%\NeonBreach\save.json`。
   - 若要移除遊戲，直接刪除解壓縮後的遊戲資料夾即可（可選擇性一併刪除 `%LOCALAPPDATA%\NeonBreach\`）。

### 方式二：開發者從原始碼編譯與打包

#### 環境需求

- [Git](https://git-scm.com/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

#### 本機編譯與執行

```powershell
git clone https://github.com/HungTaWang/neon-breach.git
cd neon-breach
dotnet run --project src/Game.Desktop
```

#### 自行打包單檔可攜版

```powershell
.\scripts\publish-win.cmd
```

腳本會先執行 `scripts/check.ps1` 確認格式、編譯與測試全數通過，再將自包含單檔執行檔輸出至 `publish/win-x64/NeonBreach.exe`，並封裝為 `publish/NeonBreach-win-x64.zip`。

## 操作說明

| 動作 | 按鍵 |
|---|---|
| 移動 / 貼牆滑行 | `A` / `D` 或方向鍵 |
| 跳躍 / 二段跳 / 蹬牆跳 | `Space` / `W` / `↑` |
| 霓虹衝刺（消耗 `2 RAM` 發動居合斬） | `Shift` / `K` |
| 武士刀斬擊 / 彈反子彈與近戰拚刀 | `J` / 滑鼠左鍵 |
| Breach Time（`0.20x` 慢動作；`0 RAM` 觸發 Neural Heat） | 按住 `L` / 滑鼠右鍵 |
| Quickhack：短路敵人（`2 RAM`） / EMP 超載（`3 RAM`） | `1` / `2` |
| 切換無邊框全螢幕 | `F11` / `Alt+Enter` |
| 暫停 / 重新開始關卡 | `P` / `R` |

## 系統架構

```mermaid
flowchart LR
    Desktop["src/Game.Desktop\n（Raylib-cs、GLSL 330 Shader、SynthAudio、Win32 輸入法防護）"] -->|"固定 60Hz Step(dt, InputState)\n讀取狀態與 GameEventType"| Core["src/Game.Core\n（GameWorld、物理、敵軍 AI、SaveStore）"]
    Tests["tests/Game.Core.Tests\n（18 項 xUnit 測試）"] -->|"無頭模擬驗證"| Core
```

```text
neon-breach/
├── NeonBreach.sln
├── Directory.Build.props        共用 .NET 10、版本號 (0.1.0)、Nullable 與零警告設定
├── .editorconfig                與 CI 同步的格式化規則
├── docs/                        README 實戰與封面截圖
├── src/
│   ├── Game.Core/               純邏輯層：物理、彈刀、Breach Time、Quickhack 與存檔
│   └── Game.Desktop/            Raylib-cs 原生視窗、分層建築渲染、GLSL Shader 與合成音效
├── tests/
│   └── Game.Core.Tests/         無頭 xUnit 單元測試
├── scripts/
│   ├── check.ps1 / check.cmd    統一格式檢查、Release 建置與測試腳本
│   └── publish-win.ps1 / .cmd   打包免安裝 win-x64 單一執行檔與 .zip
└── .github/workflows/           CI 檢查（ci.yml）與標籤觸發自動發版（release.yml）
```

## 技術棧

| 層級 | 技術 |
|---|---|
| 程式語言與執行環境 | C# 13、.NET 10（`net10.0`） |
| 圖形、視窗與音效 | `Raylib-cs` `8.1.0`、OpenGL GLSL 330 Shader、44.1 kHz 即時 PCM 合成 |
| 測試與品質控管 | `xunit` `2.9.3`、`xunit.runner.visualstudio` `4.0.2`、`Microsoft.NET.Test.Sdk` `18.13.0`、`coverlet.collector` `10.1.1`、`dotnet format`、`TreatWarningsAsErrors` |
| CI / CD 與自動化 | GitHub Actions（`ci.yml`、`release.yml`）、Dependabot、Lefthook + Commitlint |

## 開發指令

所有檢查皆統一在 `scripts/check.ps1` 下：

| 指令 | 說明 |
|---|---|
| `dotnet format NeonBreach.sln` | 依 `.editorconfig` 自動格式化 C# 原始碼 |
| `dotnet format NeonBreach.sln --verify-no-changes` | 檢查格式但不修改檔案 |
| `dotnet build NeonBreach.sln -c Release` | 正式編譯（含零警告強制檢查） |
| `dotnet test NeonBreach.sln -c Release` | 執行 18 項 xUnit 模擬單元測試 |
| `.\scripts\check.cmd` | 依序執行格式檢查、Release 建置與單元測試 |
| `.\scripts\publish-win.cmd` | 執行 `check.cmd` 並產出單檔 `win-x64` 執行檔與 `.zip` |

## 發佈方式

推送符合 `v*` 規則的版本標籤（例如 `v0.1.0`）會觸發 `.github/workflows/release.yml`，自動執行測試、打包獨立單檔 `NeonBreach-win-x64.zip`，並直接附加至 GitHub Releases 頁面。

## 授權

採用 [MIT License](LICENSE) 授權。
