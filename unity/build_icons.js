// 強化珠按鈕的圖示：直接用網頁版 gem() 畫，兩版才會一樣。需要 Playwright。用法：node unity/build_icons.js
// 輸出 Resources/powers.png：512×128，每格 128，依序是空白、分身、導航、迴旋
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
(async () => {
  const src = fs.readFileSync(path.join(__dirname, '../src/index.html'), 'utf8'), L = src.split('\n'), i = L.findIndex(l => l.startsWith('function gem('));
  const pw = L.find(l => l.startsWith('const PW=')), b = await chromium.launch(), p = await b.newPage();
  const url = await p.evaluate(([pw, gem]) => { const c = document.createElement('canvas'); c.width = 512; c.height = 128; new Function('c', pw.split(',PK=')[0] + ';' + gem + ';["clone","navi","drill"].forEach((k,i)=>gem(c,192+i*128,64,58,k,.3))')(c.getContext('2d')); return c.toDataURL(); }, [pw, L.slice(i, i + 5).join('\n')]);
  fs.writeFileSync(path.join(__dirname, 'Assets/Resources/powers.png'), Buffer.from(url.split(',')[1], 'base64')); await b.close();
})();
