# Blender 模型

`build_models.py` 會產生 `marble_table.blend`，以及給 Unity 的 `marble_table.fbx`、`materials.json`、`board.png`。用 Blender 4.0 測試過。

    blender -b -P blender/build_models.py
    blender -b -P blender/build_models.py -- --render 預覽.png --res 840 1120 --samples 120
    blender -b -P blender/build_models.py -- --prizes 獎品總覽.png
    blender -b -P blender/build_models.py -- --avatars
    blender -b -P blender/build_models.py -- --help-icons
    blender -b -P blender/build_models.py -- --ceremony 頒獎台與名人堂.png

24 款獎品、禮物盒和展示櫃在 `prizes.py`，頒獎台、小賽車手、獎盃和名人堂在 `ceremony.py`，老虎機在 `slot.py`，寶盒在 `chest.py`，夜市角色頭像在 `avatars.py`（`--avatars` 會重算圖示 `avatars.png`），都由 `build_models.py` 一起執行。

招牌用文泉驛正黑轉成外框，字型路徑在腳本開頭的 `FONT`；Windows 或 Mac 請改成電腦上的中文字型。

想在 Blender 裡手動修模型：改 `marble_table.blend` 後自行匯出 FBX，物件名稱、材質名稱和 `mk0`、`mkx`、`mky`、`mkz` 要保留。之後重跑腳本會蓋掉手動修改。
