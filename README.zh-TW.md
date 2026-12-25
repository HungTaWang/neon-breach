<div align="center">
  <h1>NEON BREACH</h1>
  <p>以 C#（.NET 10）與 Raylib-cs 打造的原生單機 Cyberpunk 2D 屋頂動作與駭客視窗遊戲，支援打包為他機免安裝即可玩的單檔執行程式。</p>

  <p>
    <a href="https://github.com/HungTaWang/neon-breach/actions/workflows/ci.yml">
      <img src="https://github.com/HungTaWang/neon-breach/actions/workflows/ci.yml/badge.svg" alt="CI" />
    </a>
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/license-MIT-blue.svg" alt="License: MIT" />
    </a>
  </p>

  <p>
    <a href="#快速開始">快速開始</a>
    &middot;
    <a href="README.md">English</a>
  </p>
</div>

## 功能特色

- **純原生桌面視窗程式** — 採用 `Raylib-cs` 原生視窗（`WinExe`、60fps VSync、支援 `F11`／`Alt+Enter` 無邊框全螢幕），完全不依賴瀏覽器。
- **跨電腦免安裝隨身打包** — 可透過 `.NET 10` 自包含單一檔案發佈產出獨立 `NeonBreach.exe` 與 `.zip`，其他 Windows 電腦免裝 .NET Runtime 下載解壓即可雙擊遊玩。
- **彈反子彈與 Breach Time 駭客超載** — 閃現衝刺自帶無敵幀、揮刀彈反無人機雷射，並可進入 `0.20x` 慢動作視角發動 `Short Circuit` 與 `Overload` 霓虹看板 EMP 爆破。
- **分層可測架構** — 將純物理與戰鬥模擬抽離於 `Game.Core`，搭配 `%LOCALAPPDATA%` 版本化存檔與 xUnit 自動化單元測試。

## 快速開始

### 環境需求

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)（僅開發或從原始碼編譯需要；玩家下載發佈 `.zip` 不需預先安裝任何環境）

### 本機執行

```powershell
git clone https://github.com/HungTaWang/neon-breach.git
cd neon-breach
dotnet run --project src/Game.Desktop
```

### 打包給其他電腦遊玩

```powershell
.\scripts\publish-win.cmd
```

執行後會在 `publish/win-x64/NeonBreach.exe` 與 `publish/NeonBreach-win-x64.zip` 產出獨立執行檔包，複製到其他 Windows 10/11（64 位元）電腦即可直接雙擊開啟。

## 操作說明

| 動作 | 按鍵 |
|---|---|
| 移動 / 貼牆滑行 | `A` / `D` 或方向鍵 |
| 跳躍 / 二段跳 / 蹬牆跳 | `Space` / `W` |
| 霓虹衝刺（無敵幀） | `Shift` / `K` |
| 單分子斬 / 彈反雷射 | `J` / 滑鼠左鍵 |
| Breach Time（駭客慢動作） | 按住 `E` / 滑鼠右鍵 |
| 觸發 Quickhack（短路 / 招牌爆破） | `1` / `2` |
| 切換無邊框全螢幕 | `F11` / `Alt+Enter` |
| 重新開始 | `R` |

## 系統架構

```mermaid
flowchart LR
    Desktop["src/Game.Desktop（Raylib-cs 視窗與合成音效）"] --> Core["src/Game.Core（純 60Hz 模擬與存檔）"]
    Tests["tests/Game.Core.Tests（xUnit 測試）"] --> Core
```

```text
neon-breach/
├── NeonBreach.sln
├── Directory.Build.props        共用 .NET 10、Nullable 與編譯零警告設定
├── src/
│   ├── Game.Core/               純邏輯層：物理、彈刀、Breach Time、Quickhack 與存檔
│   └── Game.Desktop/            Raylib-cs 原生視窗、霓虹視差背景與即時 PCM 音效
├── tests/
│   └── Game.Core.Tests/         xUnit 單元測試
├── scripts/
│   ├── check.ps1                統一格式化檢查、建置與測試腳本
│   └── publish-win.ps1          打包免安裝 win-x64 單一執行檔與 .zip
└── .github/workflows/           CI 檢查與 Release 自動打包流程
```

## 技術棧

| 層級 | 技術 |
|---|---|
| 核心與執行環境 | C# 13、.NET 10 |
| 圖形與視窗引擎 | Raylib-cs `8.1.0` |
| 測試與品質工具 | xUnit、`dotnet format`、`TreatWarningsAsErrors` |
| CI / CD | GitHub Actions（`ci.yml`、`release.yml`） |

## 開發指令

| 指令 | 說明 |
|---|---|
| `dotnet format NeonBreach.sln` | 自動格式化 C# 原始碼 |
| `dotnet format NeonBreach.sln --verify-no-changes` | 檢查格式但不修改檔案 |
| `dotnet build NeonBreach.sln -c Release` | 正式編譯（含零警告強制檢查） |
| `dotnet test NeonBreach.sln -c Release` | 執行 xUnit 單元測試 |
| `.\scripts\check.cmd` | 依序執行格式檢查、Release 建置與單元測試 |
| `.\scripts\publish-win.cmd` | 打包跨電腦免安裝的 `win-x64` 執行檔與 `.zip` |

## 發佈方式

推送 `v*` 版本標籤會觸發 `.github/workflows/release.yml`，自動執行測試並產出 `NeonBreach-win-x64.zip` 上傳至 GitHub Releases。

## 授權

採用 [MIT License](LICENSE) 授權。
