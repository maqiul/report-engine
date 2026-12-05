// 自定义 HTML 元素（type:'html'）测试 —— 净化 + 提取规范 v1 + renderCore 端到端。
//
// 运行：npm test（pretest 会先 npm run build，本文件 import 的是构建产物 dist es 入口，
//       与 tests/cross-consistency/frontend-dump.mjs 同一条加载路径）。
// Node 环境无 DOMParser → sanitizeHtml 走正则兜底路径（规则与浏览器 DOMParser 路径同一套白名单）。
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { pathToFileURL } from 'node:url'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const distPath = join(dirname(fileURLToPath(import.meta.url)), '..', 'dist', 'report-engine-vue.es.js')
const { sanitizeHtml, extractHtmlText, renderTemplate, toSummary, ELEMENT_TYPES } =
  await import(pathToFileURL(distPath).href)

// ============ sanitizeHtml ============
test('sanitize: script 标签连内容整体删除', () => {
  const out = sanitizeHtml('<p>ok</p><script>alert(1)</script>')
  assert.ok(!out.includes('script'), out)
  assert.ok(!out.includes('alert'), out)
  assert.ok(out.includes('<p>ok</p>'), out)
})

test('sanitize: style 标签连内容整体删除（含大写/跨行）', () => {
  const out = sanitizeHtml('<div>a</div><STYLE>\nbody{background:url(javascript:1)}\n</style>b')
  assert.ok(!out.toLowerCase().includes('style'), out)
  assert.ok(!out.includes('body{'), out)
})

test('sanitize: on* 事件属性全部删除，style 正常保留', () => {
  const out = sanitizeHtml('<div onclick="x()" onMouseOver=\'y()\' onerror="z" style="color:red">a</div>')
  assert.ok(!/on[a-z]/i.test(out), out)
  assert.ok(out.includes('style="color:red"'), out)
  assert.equal(out, '<div style="color:red">a</div>')
})

test('sanitize: a.href 仅允许 http/https/mailto/#，javascript: 丢弃属性保留元素', () => {
  assert.equal(sanitizeHtml('<a href="javascript:alert(1)">x</a>'), '<a>x</a>')
  assert.equal(sanitizeHtml('<a href="https://a.b/c?d=1" target="_blank">x</a>'), '<a href="https://a.b/c?d=1" target="_blank">x</a>')
  assert.equal(sanitizeHtml('<a href="mailto:a@b.c">x</a>'), '<a href="mailto:a@b.c">x</a>')
  assert.equal(sanitizeHtml('<a href="#sec">x</a>'), '<a href="#sec">x</a>')
})

test('sanitize: style 值含 expression(/javascript:/behavior: 丢弃该 style', () => {
  assert.equal(sanitizeHtml('<div style="width:expression(alert(1))">a</div>'), '<div>a</div>')
  assert.equal(sanitizeHtml('<div style="BACKGROUND:JAVASCRIPT:alert(1)">a</div>'), '<div>a</div>')
  assert.equal(sanitizeHtml('<div style="behavior:url(x.htc)">a</div>'), '<div>a</div>')
  assert.equal(sanitizeHtml('<div style="color:blue;font-weight:bold">a</div>'), '<div style="color:blue;font-weight:bold">a</div>')
})

test('sanitize: img.src 白名单（http/https/data:image 允许，其余丢弃）', () => {
  assert.ok(sanitizeHtml('<img src="https://a.b/x.png" alt="A" width="10" height="20">').includes('src="https://a.b/x.png"'))
  assert.ok(sanitizeHtml('<img src="data:image/png;base64,AAAA">').includes('src="data:image/png;base64,AAAA"'))
  assert.equal(sanitizeHtml('<img src="javascript:alert(1)" alt="A">'), '<img alt="A">')
  assert.equal(sanitizeHtml('<img src="data:text/html,<h1>">'), '<img>')
  assert.equal(sanitizeHtml('<img onerror="alert(1)" src="/local.png">'), '<img>')
})

test('sanitize: 白名单正常标签与属性保留', () => {
  const src = '<table><thead><tr><th>h</th></tr></thead><tbody><tr><td><b>粗</b><font color="red" size="3">f</font></td></tr></tbody></table><hr><br><pre><code>x</code></pre>'
  const out = sanitizeHtml(src)
  for (const frag of ['<table>', '<thead>', '<th>h</th>', '<b>粗</b>', '<font color="red" size="3">f</font>', '<hr>', '<br>', '<pre><code>x</code></pre>']) {
    assert.ok(out.includes(frag), frag + ' missing in ' + out)
  }
})

test('sanitize: iframe/object/embed/link/meta 连内容删除；未知标签 unwrap 保留内容', () => {
  assert.equal(sanitizeHtml('<iframe>http://evil</iframe>ok'), 'ok')
  assert.equal(sanitizeHtml('<marquee>hi</marquee>'), 'hi')
})

test('sanitize: 文本中的裸尖括号重新转义，不产生可执行标签', () => {
  assert.equal(sanitizeHtml('a < b > c'), 'a &lt; b &gt; c')
})

test('sanitize: 空输入返回空串', () => {
  assert.equal(sanitizeHtml(''), '')
  assert.equal(sanitizeHtml(null), '')
  assert.equal(sanitizeHtml(undefined), '')
})

// ============ extractHtmlText（提取规范 v1） ============
test('extract: 空/null → 空串', () => {
  assert.equal(extractHtmlText(''), '')
  assert.equal(extractHtmlText(null), '')
  assert.equal(extractHtmlText(undefined), '')
})

test('extract: 相邻标签不插空格 <b>a</b><i>b</i> → ab', () => {
  assert.equal(extractHtmlText('<b>a</b><i>b</i>'), 'ab')
})

test('extract: br 不转换行 a<br>b → ab', () => {
  assert.equal(extractHtmlText('a<br>b'), 'ab')
  assert.equal(extractHtmlText('a<br />b'), 'ab')
})

test('extract: script/style 整块删除（跨行、大小写混排）', () => {
  assert.equal(extractHtmlText('<script>\nvar x = "<b>";\n</SCRIPT>after'), 'after')
  assert.equal(extractHtmlText('<style type="text/css">\na{color:red}\n</style>text'), 'text')
  assert.equal(extractHtmlText('<ScRiPt>x</script><STYLE>y</STYLE>z'), 'z')
})

test('extract: 六个实体按序解码，&amp; 最后（&amp;lt; 只解码一层）', () => {
  assert.equal(extractHtmlText('A&nbsp;B&lt;x&gt;&quot;q&quot;&#39;s&#39;&amp;'), 'A B<x>"q"\'s\'&')
  assert.equal(extractHtmlText('&amp;lt;'), '&lt;')
})

test('extract: 仅 ASCII 空白折叠 + trim，unicode 空白原样保留', () => {
  assert.equal(extractHtmlText('  a \t\r\n\f  b  '), 'a b')
  assert.equal(extractHtmlText('a b'), 'a b')
})

test('extract: 无标签纯文本原样（折叠后）', () => {
  assert.equal(extractHtmlText('No: SO-001'), 'No: SO-001')
})

// ============ renderCore html 分支端到端 ============
const TEMPLATE = {
  bands: [
    {
      type: 'detail', height: 8, dataSource: 'orders',
      elements: [
        { type: 'html', html: '<b>No:</b> {{currentRow.id}}', x: 0, y: 6, width: 60, height: 2, rotation: 15 }
      ]
    }
  ]
}
const DATA = { orders: [{ id: 'SO-001' }, { id: 'SO-002' }, { id: 'SO-003' }] }

test('renderCore: html 元素 → kind/html/sanitizedHtml/content 四件套', () => {
  const bands = renderTemplate(TEMPLATE, DATA, { zoom: 0.5 })
  assert.equal(bands.length, 3)
  const el = bands[0].els[0]
  assert.equal(el.kind, 'html')
  assert.equal(el.html, '<b>No:</b> SO-001')
  assert.equal(el.sanitizedHtml, '<b>No:</b> SO-001')
  assert.equal(el.content, 'No: SO-001')
  assert.equal(el.box.rotation, 15)
  assert.equal(el.box.transform, 'rotate(15deg)')
})

test('renderCore: html 的 {{expr}} 走与 text 相同管线（含系统变量）', () => {
  const tpl = {
    bands: [{
      type: 'reportHeader', height: 10,
      elements: [{ type: 'html', html: '<span>{{PageNumber}}</span>', x: 0, y: 0, width: 30, height: 5 }]
    }]
  }
  const el = renderTemplate(tpl, {}, { zoom: 0.5 })[0].els[0]
  assert.equal(el.html, '<span>1</span>')
  assert.equal(el.content, '1')
})

test('renderCore: html 内嵌恶意片段 → sanitizedHtml 净化、content 仍提取文本', () => {
  const tpl = {
    bands: [{
      type: 'title', height: 10,
      elements: [{ type: 'html', html: '<div onclick="steal()"><img src="x" onerror="alert(1)"><a href="javascript:1">go</a></div>', x: 0, y: 0, width: 30, height: 5 }]
    }]
  }
  const el = renderTemplate(tpl, {}, { zoom: 0.5 })[0].els[0]
  assert.ok(!el.sanitizedHtml.includes('onclick'), el.sanitizedHtml)
  assert.ok(!el.sanitizedHtml.includes('onerror'), el.sanitizedHtml)
  assert.ok(!el.sanitizedHtml.includes('javascript:'), el.sanitizedHtml)
  assert.equal(el.content, 'go')
})

test('renderCore: toSummary 输出 html 条目（type=html，size=0，align=空，rotation 保留）', () => {
  const s = toSummary(TEMPLATE, DATA, 'frontend', 0.5)
  const htmls = s.elements.filter(e => e.type === 'html')
  assert.equal(htmls.length, 3)
  for (const h of htmls) {
    assert.equal(h.size, 0)
    assert.equal(h.align, '')
    assert.equal(h.rotation, 15)
  }
  assert.ok(htmls.some(h => h.text === 'No: SO-001'))
  assert.ok(htmls.some(h => h.text === 'No: SO-002'))
  assert.ok(htmls.some(h => h.text === 'No: SO-003'))
})

test('renderCore: 未知类型 fallback 行为不变（kind=类型名，无 html 字段）', () => {
  const tpl = {
    bands: [{ type: 'title', height: 10, elements: [{ type: 'widget', x: 0, y: 0, width: 10, height: 5 }] }]
  }
  const el = renderTemplate(tpl, {}, { zoom: 0.5 })[0].els[0]
  assert.equal(el.kind, 'widget')
  assert.equal(el.html, undefined)
  assert.equal(el.sanitizedHtml, undefined)
})

test('elementTypes: html 类型注册 + 工厂默认值', () => {
  const def = ELEMENT_TYPES.find(t => t.kind === 'html')
  assert.ok(def)
  assert.equal(def.label, 'HTML')
  assert.equal(def.group, 'text')
  const el = def.create()
  assert.equal(el.type, 'html')
  assert.equal(el.html, '<div><b>HTML</b> 内容</div>')
  assert.equal(el.width, 60)
  assert.equal(el.height, 10)
})
