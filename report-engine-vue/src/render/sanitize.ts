// 自定义 HTML 元素（type:'html'）的前端支撑：XSS 净化 + HTML→纯文本提取规范 v1。
//
// 定位：前端是 html 元素的主渲染端 —— 表达式替换后经 sanitizeHtml 净化、v-html 渲染
// （保留白名单内的样式/标签）；extractHtmlText 按"提取规范 v1"算纯文本，
// 用于三端一致性 dump、文本摘要、无障碍 title。
//
// 与 .NET ReportEngine.Core/Rendering/HtmlTextExtractor.cs / Java HtmlTextExtractor 对齐，
// extractHtmlText 必须逐字节一致（顺序固定，任何一端改动须三端同步）。

// ============================================================
// HTML → 纯文本提取规范 v1（顺序固定）
//   0. 输入空 → ""
//   1. 删 script/style 整块（含内容），大小写不敏感、跨行
//   2. 删其余所有标签 <[^>]*>（替换为空串，不插空格：<b>a</b><i>b</i>→"ab"，a<br>b→"ab"）
//   3. 按序字面替换实体（&amp; 必须放最后，避免二次解码）：
//      &nbsp;→空格  &lt;→<  &gt;→>  &quot;→"  &#39;→'  &amp;→&
//   4. 连续 ASCII 空白 [ \t\r\n\f]+ 折叠为单个空格（不能用 \s —— JS 的 \s 含
//      unicode 空白 \u00a0/\u3000 等，会与 .NET/Java 产生端间差异），再 trim。
// ============================================================
export function extractHtmlText(html: string | null | undefined): string {
  if (!html) return ''
  // 1. script/style 整块删除（\1 反向引用保证开闭标签同名；[\s\S]*? 跨行非贪婪）
  let s = html.replace(/<(script|style)[^>]*>[\s\S]*?<\/\1\s*>/gi, '')
  // 2. 其余标签一律删除，不插空格
  s = s.replace(/<[^>]*>/g, '')
  // 3. 字面实体替换（顺序固定，&amp; 放最后）。split/join 等价于 .NET String.Replace 的字面替换语义。
  s = s.split('&nbsp;').join(' ')
  s = s.split('&lt;').join('<')
  s = s.split('&gt;').join('>')
  s = s.split('&quot;').join('"')
  s = s.split('&#39;').join("'")
  s = s.split('&amp;').join('&')
  // 4. 仅 ASCII 空白折叠 + trim（保留 NBSP 等 unicode 空白原样，与后端一致）
  s = s.replace(/[ \t\r\n\f]+/g, ' ')
  return s.trim()
}

// ============================================================
// sanitizeHtml —— 无第三方依赖的白名单净化
//
// 策略：
//   * 白名单标签外的普通未知标签：拆掉标签本身、保留子内容（unwrap），
//     与提取规范"删标签留文本"的语义一致，避免误杀纯排版标签；
//   * DROP_WITH_CONTENT 标签整体丢弃（连内容）：
//     - script/style：脚本与样式注入面，内容无渲染意义；
//     - iframe/object/embed：外部内容嵌入面；
//     - link/meta/noscript/template/svg/math：文档级/向量面，片段渲染中不应出现。
//   * on* 事件属性一律删除；
//   * style 值含 expression( / javascript: / behavior:（大小写不敏感）整体丢弃该 style；
//   * img.src 仅允许 http: / https: / data:image；a.href 仅允许 http: / https: / mailto: / #（锚点），
//     其余（javascript:、vbscript:、data:text/html 等）丢弃该属性、保留元素；
//   * 文本节点重新转义 & < >，阻断 `&lt;script&gt;` 类实体二次解码注入。
//
// 实现环境：
//   * 浏览器：用 DOMParser 解析（对畸形 HTML 的纠错行为与 v-html 渲染时一致）；
//   * Node（无 DOMParser，跑一致性 dump / node --test）：退化为正则 tokenizer，
//     假设标签为良好-formed 的 `<tag attrs>` 形式 —— 报表模板中的 html 片段由设计器
//     产出，均满足；两实现共享同一套标签/属性白名单规则。
// ============================================================

const ALLOWED_TAGS = new Set([
  'p', 'div', 'span', 'b', 'strong', 'i', 'em', 'u', 's', 'sub', 'sup', 'br', 'hr',
  'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'ul', 'ol', 'li',
  'table', 'thead', 'tbody', 'tfoot', 'tr', 'td', 'th',
  'img', 'a', 'font', 'small', 'big', 'pre', 'code'
])

// 连内容一起丢弃的标签（理由见上方策略注释）
const DROP_WITH_CONTENT = new Set(['script', 'style', 'iframe', 'object', 'embed', 'link', 'meta', 'noscript', 'template', 'svg', 'math'])

const VOID_TAGS = new Set(['br', 'hr', 'img'])

// 各标签额外允许的专有属性（style 全局允许，on* 全局禁止）
const TAG_ATTRS: Record<string, Set<string>> = {
  font: new Set(['color', 'size', 'font']),
  img: new Set(['src', 'alt', 'width', 'height']),
  a: new Set(['href', 'target'])
}

const STYLE_BLACKLIST = /(expression\s*\(|javascript:|behavior\s*:)/i
const URL_SAFE = /^(https?:|mailto:|#)/i
const IMG_SRC_SAFE = /^(https?:|data:image)/i

function escapeText(s: string): string {
  return s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
}

function escapeAttr(s: string): string {
  return s.replace(/&/g, '&amp;').replace(/"/g, '&quot;')
}

/** 判断一个属性名（小写）在该标签下是否允许 */
function isAttrAllowed(tag: string, name: string): boolean {
  if (name.startsWith('on')) return false // 所有 on* 事件属性
  if (name === 'style') return true // 值另做黑名单检查
  if (name.startsWith('data-')) return true // 纯数据属性无执行面
  return TAG_ATTRS[tag]?.has(name) === true
}

function sanitizeAttrValue(tag: string, name: string, value: string): string | null {
  if (name === 'style' && STYLE_BLACKLIST.test(value)) return null
  if (tag === 'img' && name === 'src' && !IMG_SRC_SAFE.test(value.trim())) return null
  if (tag === 'a' && name === 'href' && !URL_SAFE.test(value.trim())) return null
  return value
}

// ---------- DOMParser 实现（浏览器环境） ----------
function sanitizeWithDomParser(html: string): string {
  const doc = new DOMParser().parseFromString('<body>' + html + '</body>', 'text/html')
  const out: string[] = []
  const walk = (node: Node) => {
    for (const child of Array.from(node.childNodes)) {
      if (child.nodeType === 3) { // TEXT_NODE
        out.push(escapeText(child.nodeValue || ''))
      } else if (child.nodeType === 1) { // ELEMENT_NODE
        const tag = (child as Element).tagName.toLowerCase()
        if (DROP_WITH_CONTENT.has(tag)) continue
        if (!ALLOWED_TAGS.has(tag)) { walk(child); continue } // 未知标签 unwrap
        const parts: string[] = []
        for (const attr of Array.from((child as Element).attributes)) {
          const name = attr.name.toLowerCase()
          if (!isAttrAllowed(tag, name)) continue
          const val = sanitizeAttrValue(tag, name, attr.value)
          if (val !== null) parts.push(name + '="' + escapeAttr(val) + '"')
        }
        const attrs = parts.length ? ' ' + parts.join(' ') : ''
        if (VOID_TAGS.has(tag)) out.push('<' + tag + attrs + '>')
        else {
          out.push('<' + tag + attrs + '>')
          walk(child)
          out.push('</' + tag + '>')
        }
      }
    }
  }
  walk(doc.body)
  return out.join('')
}

// ---------- 正则 tokenizer 实现（Node 环境兜底） ----------
// 标签形态假设：`<tag attr="v" attr2='v' attr3=bare>` / `</tag>` / 自闭合 `<tag/>`。
const TOKEN_RE = /<!--[\s\S]*?-->|<\/([a-zA-Z][\w:-]*)\s*>|<([a-zA-Z][\w:-]*)((?:"[^"]*"|'[^']*'|[^>])*?)\/?\s*>/g
const ATTR_RE = /([a-zA-Z][\w:-]*)(?:\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'=<>`]+)))?/g

function sanitizeWithRegex(html: string): string {
  const out: string[] = []
  const stack: string[] = [] // 已打开的白名单标签；未知标签 unwrap 不入栈
  let last = 0
  let m: RegExpExecArray | null
  while ((m = TOKEN_RE.exec(html)) !== null) {
    const text = html.slice(last, m.index)
    if (text) out.push(escapeText(text))
    last = m.index + m[0].length
    if (m[0].startsWith('<!--')) continue // 注释丢弃
    if (m[1]) {
      // 闭标签：弹出栈中同名标签（忽略错配闭标签）
      const tag = m[1].toLowerCase()
      const idx = stack.lastIndexOf(tag)
      if (idx >= 0) {
        for (let i = stack.length - 1; i > idx; i--) {
          if (ALLOWED_TAGS.has(stack[i]) && !VOID_TAGS.has(stack[i])) out.push('</' + stack[i] + '>')
        }
        stack.length = idx
        out.push('</' + tag + '>')
      }
      continue
    }
    const tag = m[2].toLowerCase()
    const selfClose = m[0].endsWith('/>')
    if (DROP_WITH_CONTENT.has(tag)) {
      // 跳过到同名闭标签之间的全部内容
      const closeRe = new RegExp('</' + tag + '\\s*>', 'i')
      const rest = html.slice(last)
      const cm = closeRe.exec(rest)
      last += cm ? cm.index + cm[0].length : rest.length
      TOKEN_RE.lastIndex = last
      continue
    }
    if (!ALLOWED_TAGS.has(tag)) continue // 未知标签：只删标签本身，文本走后续 text 分支保留
    const attrs: string[] = []
    let am: RegExpExecArray | null
    ATTR_RE.lastIndex = 0
    while ((am = ATTR_RE.exec(m[3])) !== null) {
      const name = am[1].toLowerCase()
      const value = am[2] ?? am[3] ?? am[4] ?? ''
      if (!isAttrAllowed(tag, name)) continue
      const val = sanitizeAttrValue(tag, name, value)
      if (val !== null) attrs.push(name + '="' + escapeAttr(val) + '"')
    }
    const head = '<' + tag + (attrs.length ? ' ' + attrs.join(' ') : '') + '>'
    out.push(head)
    if (!selfClose && !VOID_TAGS.has(tag)) stack.push(tag)
  }
  const tail = html.slice(last)
  if (tail) out.push(escapeText(tail))
  for (let i = stack.length - 1; i >= 0; i--) out.push('</' + stack[i] + '>')
  return out.join('')
}

/** 白名单净化 HTML 片段（浏览器走 DOMParser，Node 走正则兜底，规则同一套） */
export function sanitizeHtml(html: string | null | undefined): string {
  if (!html) return ''
  if (typeof DOMParser !== 'undefined') {
    try {
      return sanitizeWithDomParser(html)
    } catch { /* 极端环境下 DOMParser 抛错，落到正则兜底 */ }
  }
  return sanitizeWithRegex(html)
}
