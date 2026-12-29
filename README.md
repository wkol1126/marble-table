# 夜市彈珠王

發射彈珠，打進亮燈的槽，贏得獎品。可以安裝到手機主畫面，離線也能玩。

目前版次：V1.2.6（2026-12-29）

線上遊玩：https://wkol1126.github.io/marble-table/

## 安裝到手機

- iPhone：用 Safari 開啟網址，按「分享」→「加入主畫面」。
- Android：用 Chrome 開啟網址，按右上選單 →「安裝應用程式」。

## 文件

- `CLAUDE.md`：給 Claude Code 的精簡摘要，每次對話自動載入。
- `docs/HISTORY.md`：開發歷程、決策原因和踩過的坑。

## 版次

版次顯示在「說明」最下方，改 `src/index.html` 的 `id="ver"` 和這份 README，再加上同名的 git 標籤（例如 `v1.0`）。`build.py` 印出的版本是離線快取用的識別碼，和版次無關。

## 修改遊戲

1. 修改 `src/index.html`（遊戲本體）。
2. 執行 `python3 build.py`，會重新產生根目錄的 `index.html`、`manifest.webmanifest` 和 `sw.js`。
3. 執行 `tests/run.sh` 測試（需要 Playwright，只印失敗的項目）。
4. 提交並推送，手機上的版本之後開啟時會自動更新。

## 多語言

依瀏覽器的偏好語言自動選繁中、簡中、英文、日文、韓文，其他語言顯示英文，玩家也可以在「說明」裡手動選。翻譯在 `src/lang.txt`，改完執行 `python3 build.py`。程式裡的文字一律寫繁中，用 `TR('…')` 或 TR`…${值}` 包起來，再到翻譯表加一行。

## 標題招牌

遊戲上方的標題是 SVG 圖片，五種語言各一張，由 `src/logo.py` 產生（文字已轉成外框）。改樣式或名稱後執行 `python3 src/logo.py && python3 build.py`。

## 連結預覽圖

傳連結時顯示的圖片是 `og-king.jpg`，原稿在 `src/og.html`（1200×630）。改圖後請換新檔名，並同步修改 `build.py` 裡的 `og:image`，否則聊天軟體可能一直顯示舊圖。

## 線上排行榜

分數存在 Firebase 的 Firestore，由 `online.json` 啟用：

```json
{"projectId": "你的專案 ID"}
```

沒有這個檔案時，遊戲只用裝置上的排行榜。資料庫規則在 `firestore.rules`，要貼到 Firebase 主控台的 Firestore Database →「規則」並發布。要刪除不當的名字或假分數，在主控台的 `scores` 集合裡刪除那一筆即可。

### 名人堂和每週榜

- 名人堂：集合 `scores`，歷來最高分前十名，不重置。
- 每週榜：集合 `weeks/週次/scores`，每週一 00:00（台灣時間）換到下一個週次，等於重置，不需要排程。週次是 `floor((毫秒時間 + 288000000) / 604800000)`，以伺服器時間為準。舊的週次不影響遊戲，想節省空間時可在主控台手動刪除。
- `firestore.rules` 更新到含 `weeks` 的版本後，每週榜才會出現；更新前遊戲只顯示名人堂。

## 頭像

頭像由程式畫出，排行榜只存編號（欄位 `a`）：0 是經典彈珠，1–8 是夜市角色（打破本機紀錄時隨機解鎖一款），9–32 是獎品（收藏櫃拿到就解鎖，9 + 等級 × 4 + 款式）。編號已經存在線上紀錄裡，只能往後加，不能改順序。`firestore.rules` 要更新到含 `a` 的版本，線上才會記錄頭像；更新前分數仍會照常上傳。

## 流量統計

`online.json` 的 `gaId` 是 Google Analytics 的評估 ID，只在正式網址計算，不傳送玩家名字。拿掉 `gaId` 再執行 `python3 build.py` 就會停用。自訂事件：`tutorial_complete`、`tutorial_skip`、`game_start`、`game_end`。
