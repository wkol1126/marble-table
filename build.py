#!/usr/bin/env python3
"""由 src/index.html 產生根目錄的手機主畫面版。改遊戲後重跑這支即可，版本號會自動更新。"""
import hashlib, json, pathlib, re
root = out = pathlib.Path(__file__).parent
t = (root / 'src/index.html').read_text()
def r(a, b):
    global t
    assert t.count(a) == 1, (t.count(a), a); t = t.replace(a, b)
# 離線可用：改用手機內建中文字型；移除只給 claude.ai 用的描述
t, n = re.subn(r'<link rel="stylesheet" href="https://fonts[^>]*>\n', '', t); assert n == 1
t = re.sub(r'<meta name="claude:search"[^>]*>\n', '', t)
r('content="width=device-width">', '''content="width=device-width,initial-scale=1,viewport-fit=cover">
<meta name="theme-color" content="#07494d"><meta name="mobile-web-app-capable" content="yes"><meta name="apple-mobile-web-app-capable" content="yes">
<meta name="apple-mobile-web-app-title" content="夜市彈珠王"><meta name="apple-mobile-web-app-status-bar-style" content="black-translucent">
<meta name="description" content="發射彈珠，打進亮燈的槽，贏得獎品。">
<meta property="og:type" content="website"><meta property="og:url" content="https://wkol1126.github.io/marble-table/"><meta property="og:site_name" content="夜市彈珠王"><meta property="og:title" content="夜市彈珠王"><meta property="og:description" content="發射彈珠，打進亮燈的槽，贏得獎品。點開就能玩，免下載。"><meta property="og:locale" content="zh_TW">
<meta property="og:image" content="https://wkol1126.github.io/marble-table/og-king.jpg"><meta property="og:image:width" content="1200"><meta property="og:image:height" content="630"><meta property="og:image:alt" content="夜市彈珠王標誌"><meta name="twitter:card" content="summary_large_image">
<link rel="manifest" href="manifest.webmanifest"><link rel="icon" href="icon-192.png"><link rel="apple-touch-icon" href="icon-180.png">''')
r('</style>', '''/* 手機 App：避開瀏海與底部橫條，關掉選字、長按選單與下拉重新整理 */
main{padding-top:max(10px,calc(env(safe-area-inset-top) + 6px));padding-bottom:max(16px,env(safe-area-inset-bottom));padding-left:max(16px,2.5vw,env(safe-area-inset-left));padding-right:max(16px,2.5vw,env(safe-area-inset-right))}
html{overscroll-behavior-y:none;-webkit-text-size-adjust:100%}body{-webkit-user-select:none;user-select:none;-webkit-touch-callout:none;-webkit-tap-highlight-color:transparent}button{touch-action:manipulation}
</style>''')
# 進行到一半的遊戲：離開時存檔，下次開啟接著玩
r('<script>\n{\n', '''<script>
{let f=null,data=null;const K='marble-table-run';try{data=JSON.parse(localStorage.getItem(K)||'null')}catch{}
const save=()=>{if(f)try{const s=f();localStorage.setItem(K,JSON.stringify(s.over?null:s))}catch{}};
window.claude={hot:{data,snapshot:g=>{f=g}}};document.addEventListener('visibilitychange',()=>{if(document.hidden)save()});addEventListener('pagehide',save)}
if('serviceWorker'in navigator)addEventListener('load',()=>navigator.serviceWorker.register('sw.js').catch(()=>{}));
</script>
<script>
{
''')
# 線上排行榜：online.json 有 projectId 才會啟用
cfg = root / 'online.json'
if cfg.exists() and json.loads(cfg.read_text()).get('projectId'):
    r('<script>\n{let f=null', '<script>\nself.BOARD=' + json.dumps(json.loads(cfg.read_text())) + ';\n{let f=null')
# 流量統計（Google Analytics）：online.json 有 gaId 才會啟用，而且只在正式網址計算；不送玩家名字，關閉廣告功能
ga = json.loads(cfg.read_text()).get('gaId') if cfg.exists() else None
if ga:
    assert re.fullmatch(r'G-[A-Z0-9]+', ga), ga
    r('</head>', '''<script>
if(location.hostname==='wkol1126.github.io'){self.dataLayer=[];self.gtag=function(){dataLayer.push(arguments)};gtag('js',new Date());
gtag('config','%s',{allow_google_signals:false,allow_ad_personalization_signals:false,app_mode:matchMedia('(display-mode:standalone)').matches||navigator.standalone?'installed':'browser'});
self.track=(n,p)=>gtag('event',n,p||{});const s=document.createElement('script');s.async=true;s.src='https://www.googletagmanager.com/gtag/js?id=%s';document.head.append(s)}
</script></head>''' % (ga, ga))
    r('<div id="kinds"></div>', '<div id="kinds"></div><h3>隱私</h3><ul><li>線上版用 Google Analytics（含 cookie）統計遊玩次數、分數和來源，不會把你輸入的名字傳給 Google。</li></ul>')
(out / 'index.html').write_text(t)
(out / 'manifest.webmanifest').write_text(json.dumps({'id': './', 'name': '夜市彈珠王', 'short_name': '夜市彈珠王', 'description': '發射彈珠，打進亮燈的槽，贏得獎品。', 'lang': 'zh-Hant', 'start_url': './', 'scope': './', 'display': 'standalone', 'orientation': 'portrait', 'background_color': '#07494d', 'theme_color': '#07494d', 'categories': ['games'],
  'icons': [{'src': f'icon-{s}.png', 'sizes': f'{s}x{s}', 'type': 'image/png', 'purpose': p} for s, p in ((192, 'any'), (512, 'any'), (512, 'maskable'))]}, ensure_ascii=False, indent=1))
files = ['./', 'manifest.webmanifest', 'icon-180.png', 'icon-192.png', 'icon-512.png']
h = hashlib.sha256(b''.join((out / f).read_bytes() for f in ['index.html'] + files[1:])).hexdigest()[:10]
(out / 'sw.js').write_text(f'''// 離線快取。檔案有更新時 V 會改變，手機下次開啟就換成新版
const P='marble-table-',V=P+'{h}',FILES={json.dumps(files)};
self.addEventListener('install',e=>e.waitUntil(caches.open(V).then(c=>c.addAll(FILES.map(f=>new Request(f,{{cache:'reload'}})))).then(()=>self.skipWaiting())));
self.addEventListener('activate',e=>e.waitUntil(caches.keys().then(k=>Promise.all(k.filter(x=>x.startsWith(P)&&x!==V).map(x=>caches.delete(x)))).then(()=>self.clients.claim())));
self.addEventListener('fetch',e=>{{const u=new URL(e.request.url);if(e.request.method!=='GET'||u.origin!==location.origin)return;
 e.respondWith(caches.open(V).then(async c=>(e.request.mode==='navigate'?await c.match('./'):await c.match(e.request,{{ignoreSearch:true}}))||fetch(e.request)))}});
''')
print('版本', h)
