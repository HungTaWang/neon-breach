# neon-breach — Workspace 指南

> 繼承根目錄 `../AGENTS.md` 與 `../.agents/rules/` 的共用規範；本檔案只補充本專案特有的結構、指令與限制。

## 1. 專案概覽

- **目的**：C# (.NET 10) + Raylib-cs 原生單機 Cyberpunk 橫向動作與 Quickhack 遊戲視窗程式
- **技術棧**：C# 13 (.NET 10)、`Raylib-cs 8.1.0`、xUnit
- **發佈形式**：透過 `dotnet publish --self-contained` 產出免安裝單一 Windows `.exe`／`.zip`（亦可在 GitHub Releases 自動釋出）

## 2. 專案結構與職責

- `src/Game.Core/`：純邏輯領域層（物理、戰鬥狀態機、Parry、Breach Time、Quickhack 與本機存檔），零 GPU／視窗依賴
- `src/Game.Desktop/`：Raylib-cs 原生視窗進入點、視差霓虹繪製、程式合成 PCM 音效與輸入映射
- `tests/Game.Core.Tests/`：xUnit 核心模擬與存檔單元測試
- `scripts/check.ps1`、`scripts/publish-win.ps1`：統一驗證檢查與免安裝跨電腦 `.zip` 打包腳本

## 3. 常用與驗證指令

本專案為 C# / .NET 10 解決方案；完成修改後必須確認統一檢查腳本通過：

```powershell
# 執行 format:check + Release build (-warnaserror) + xUnit tests
.\scripts\check.cmd

# 自動格式化程式碼
dotnet format NeonBreach.sln

# 打包其他 Windows 電腦免安裝即可玩的單檔 .exe 與 .zip
.\scripts\publish-win.cmd
```

## 4. 注意事項與禁止改動

- `Game.Core` 不可直接參照 `Raylib-cs`，確保核心玩法可於無頭測試環境與 CI 穩定驗證。
- `Directory.Build.props` 已開啟 `Nullable` 與 `TreatWarningsAsErrors`，請勿為了過關而關閉警告檢查。
- 玩家存檔寫在 `%LOCALAPPDATA%\NeonBreach\save.json`，不要寫入遊戲執行目錄內。
