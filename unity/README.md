# 夜市彈珠王：Unity 版（重製中）

網頁版的 3D 重製，在 `unity` 分支開發。網頁版留在 `main`，照常運作，兩邊互不影響。

## 怎麼開

1. 安裝 Unity Hub 和 **Unity 6.3 LTS**（6000.3.x，Personal 授權免費）。
2. 取得 `unity` 分支，在 Unity Hub 選 Add → 這個 `unity` 資料夾。版本號不完全相同時，選你安裝的 6000.3 版即可。
3. 第一次開啟會自動建立 `Assets/Scenes/Main.unity`。按 **Play** 就能玩。
4. 輸出：選單「夜市彈珠王 → 測試版」或「正式版」，檔案在 `Builds/`。Android 要先在 Hub 加裝 Android Build Support（含 OpenJDK、SDK & NDK）。
   - **測試版**：分數不上傳（`MARBLE_TEST`），左上角顯示流暢度和機型，設定裡可以直接試老虎機、寶盒和頒獎台；可以和正式版同時安裝。
   - **正式版**：會上傳分數到線上排行榜。

操作：按住空白鍵或黃色按鈕蓄力，放開發射。

第一次開啟後，Unity 會替每個檔案產生 `.meta`，請一起提交。

## 架構

| 位置 | 內容 |
|---|---|
| `Assets/Scripts/Core` | 物理、每回抽籤、計分規則、收藏抽獎、聲音合成。純 C#，不依賴 Unity，可單獨測試 |
| `Assets/Scripts/Game` | 畫面、操作、音效播放。`GameMain` 會自動啟動，不需要在場景裡擺東西 |
| `Assets/Resources` | Blender 產生的模型、材質表、木紋貼圖，以及 shader（內建渲染管線） |
| `../blender/` | `build_models.py` 建立檯子與零件、`prizes.py` 建立 24 款獎品與展示櫃。改完重跑就會更新 FBX |

彈珠不用 Unity 內建物理：發射時由 `Sim.Launch` 一次算完，再照時間播放。這樣難度和機率與網頁版完全相同，也可以測試。

## 測試（不需要 Unity）

- `unity/tests/run.sh`：和網頁版的原始程式比對，抽籤、每顆彈珠的路徑和落點要逐位元相同；另外自動玩 60 局，並檢查收藏櫃的機率與存讀檔、排行榜的換週與離線補送。需要 Node 和 .NET 8 SDK。
- `unity/tests/compile.sh`：對著 Unity 2022.3 的參考組件編譯，抓語法和 API 錯誤。

## 文字與翻譯

程式裡的文字一律寫繁中並包 `T("…")`。翻譯先找 `../src/lang.txt`（和網頁版共用），沒有才加在 `lang.txt`。改完執行 `python3 unity/build_lang.py` 產生 `Assets/Resources/lang.txt`；缺翻譯會列出來並失敗，`tests/run.sh` 也會檢查。

## 線上排行榜

和網頁版共用同一個 Firestore 專案與 `firestore.rules`，兩邊的分數排在同一份榜上；在 Unity 編輯器裡試玩只會讀榜，**分數不上傳**（`Ranks.ReadOnly`）；測試版也不上傳，只有正式版會。邏輯在 `Core/Ranks.cs`（不依賴 Unity，用假伺服器測試），連線與畫面在 `Game/GameRank.cs`，3D 舞台在 `Game/Stage.cs`。頭像編號也和網頁版相同（`Core/Avatars.cs`、`Game/GameAvatar.cs`），圖示是 `Resources/avatars.png`。強化珠按鈕的圖示 `Resources/powers.png` 由 `node unity/build_icons.js` 從網頁版的畫法產生。

預覽典禮不必真的上榜：按 Play 後，用選單「夜市彈珠王 → 預覽」播放頒獎台或名人堂。

商店截圖：選單「夜市彈珠王 → 拍 3 張商店截圖」，約一分鐘，存到 `Builds/Screenshots`（1080×1920）。

## 進度

已完成：物理、五種特殊釘、蟲洞、黑洞、幸運蟲洞、飛靶與保護罩、老虎機、寶盒與三種特殊珠、移動燈號、五個等級、計分、背景音樂與音效、本機最高分、24 款 3D 獎品與開禮物盒動畫、3D 收藏櫃（點選放大、拖曳旋轉）、集滿一級解鎖彈珠外觀、三步驟新手引導、五種語言（自動偵測，設定裡可切換，立體招牌也會換）、線上排行榜（本週、名人堂、本機）、頒獎台和名人堂動畫、33 款頭像（8 款夜市角色靠破紀錄解鎖、24 款靠收藏解鎖）、關掉後接著玩、離開遊戲（設定、結算畫面、Esc 或 Android 返回鍵）。

網頁版的功能都已移植。
