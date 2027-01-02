# 夜市彈珠王：給 Claude 的工作摘要

單檔 HTML／canvas 彈珠檯遊戲，PWA 放在 GitHub Pages，線上榜用 Firestore REST，統計用 GA4。
玩家與開發者使用繁體中文，請用繁體中文回覆。架構細節看 `README.md`，決策與歷程看 `docs/HISTORY.md`，需要時才讀。

## 省 token 規則

- `src/index.html` 約 264 KB，**不要整份讀**。有些行超過 1,000 字，`const DIC=` 那行約 50 KB、`const LOGO=` 約 25 KB：grep 一定加 `| cut -c1-300`，並排除這兩行。
- 程式有中文註解當路標，先 `grep -n "^// " src/index.html | cut -c1-90` 找位置，再用 `sed -n` 讀那幾行。
- 根目錄的 `index.html`、`sw.js`、`manifest.webmanifest` 是產生檔，不要讀，也不要手改。
- 修改用 python 腳本做「唯一字串取代」（`assert t.count(a)==1`），比重寫整段省。刪除整段時先比對 diff，避免多刪。
- 測試只跑相關項目；只在畫面有改時看截圖，合併成一張看。

## 每次修改的流程

1. 改 `src/index.html`；有新文字就加進 `src/lang.txt`。
2. 改版次：`src/index.html` 的 `id="ver"` 和 README「目前版次」。小修 V1.x.y，新功能 V1.x。
3. `python3 build.py`
4. `tests/run.sh 名稱…`（只印失敗；不加名稱是全部，約 90 秒，每次最多 6 項以免逾時）
5. commit 並推送到 `main`（不開 PR），用 `gh api repos/wkol1126/marble-table/commits/<sha>/check-runs` 確認 `deploy` 成功。
6. 開發者另有一份 claude.ai artifact「夜市彈珠王」，內容就是 `src/index.html`，請一起更新（用 list_artifacts 找）。

| 測試 | 範圍 | 測試 | 範圍 |
|---|---|---|---|
| ceremony | 名人堂動畫、週榜、換週、舊規則 | lang | 五種語言的版面、缺翻譯 |
| podium | 本週前三名頒獎台 | start | Start!、語言記憶 |
| board | 排行榜視窗、上傳、離線 | pwa | 安裝、離線重開 |
| avatar | 頭像選擇與顯示 | result | 結算後自動進下一發 |
| unlock | 頭像解鎖 | fail、retry | 沒射進盤面、立刻重射 |
| tutorial | 新手引導 | music | 背景音樂開關、音量、換局 |

`tests/hook.py` 會在遊戲裡加測試入口，例如 `END(分數)` 直接結束一局、`HOF()`、`POD()`、`STT()`、`G()`。

## 程式慣例

- 文字一律寫繁中並包 `TR('…')` 或 TR`…${v}`；`src/lang.txt` 每行是 `繁中 | English | 日本語 | 한국어`，簡體由 `build.py` 的字表轉換（缺字要補字表）。
- 狀態 `st`：`ready` → `fly` → `result` → `ready`／`over`。玩家資料在 `mem`（localStorage `marble-table`）。
- 頭像和獎品編號已存在線上紀錄，只能往後加，不能改順序。
- 上方標題是 SVG 招牌，由 `src/logo.py` 產生（改名稱或樣式後重跑，再 `build.py`）。
- 聲音分兩個開關：`sound`（音效和結束的獎品音樂，`mem.sound`）、`tune`（背景音樂，`mem.music`）。背景音樂由 `bgm()` 即時演奏，沒有音檔；音量是 `BVOL`。
- 尊重 `prefers-reduced-motion`（`calm.matches`）；最窄支援 320 px。
- 不傳送玩家名字給 GA；規則檔 `firestore.rules` 改了要請開發者自己貼到 Firebase 主控台。

## 目前的規則（開發者決定，沒有要求不要改）

- 5 顆彈珠起跳。亮燈每 2／4／8／16 槽：得 200／400／800／1,600 分、彈珠 +1／+2／+2／+3；移動燈號全部加倍。
- 獎品門檻：小汽車 2,000、玩偶 5,000、機器人 9,000、煙火 15,000、傳說 25,000。難度階段分界是 0／2,000／5,000／9,000／15,000。
- 同級四款機率：前四級 50／30／15／5%，煙火和傳說 30／30／30／10%。
- 寶盒：迴旋 50%、分身 35%、導航 15%（導航最稀有）。吃角子老虎機大獎 8 顆。
- 撞特殊釘不加分。沒有發射次數上限。
- 名人堂：歷來前十名，不重置，進榜只播名人堂動畫。每週榜：台灣時間週一 00:00 換週，前三名（且沒進名人堂）上香檳頒獎台。本機破紀錄不頒獎。
- 頭像：一開始只有彈珠；每破一次本機紀錄隨機解鎖一款夜市角色；獎品頭像靠收藏解鎖。
- 結算後自動進下一發（沒中 1.2 秒、命中 1.5 秒）；沒射進盤面時不顯示訊息，可以立刻重射。

## Unity 重製（`unity` 分支）

- 說明在 `unity/README.md`、`blender/README.md`。網頁版的修改一律在 `main`，3D 版在 `unity`，不要把 `unity` 合併進 `main`（除非開發者要求）。
- 規則以網頁版為準：`src/index.html` 的物理或抽籤有改，要同步 `unity/Assets/Scripts/Core`，再跑 `unity/tests/run.sh` 確認逐位元相同。
- Unity 的文字包 `T("…")`，翻譯共用 `src/lang.txt`，專用的放 `unity/lang.txt`，改完跑 `python3 unity/build_lang.py`。
- 雲端環境沒有 Unity 編輯器，只能編譯檢查（`unity/tests/compile.sh`），畫面要請開發者在電腦上確認。Blender 可以在雲端跑。
