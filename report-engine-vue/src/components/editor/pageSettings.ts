// 页面设置（纸张 / 方向 / 边距）纯函数 —— web 设计器与 Core PageInfo 的单一事实源。
// 字段名用 camelCase（TemplateParser 用 CamelCasePropertyNamesContractResolver）。
// 只覆盖三端渲染器真正生效的字段：width / height / margin。
// 多联打印(multiUp)、背景色/背景图/水印在 Core/PDF/Excel/Java/前端渲染器里都还没实现，
// 因此不在这里暴露，避免面板里出现"改了没反应"的设置。

export interface PaperPreset {
  key: string
  label: string
  width: number
  height: number
}

export const PAPER_PRESETS: PaperPreset[] = [
  { key: 'A4', label: 'A4 (210×297)', width: 210, height: 297 },
  { key: 'A5', label: 'A5 (148×210)', width: 148, height: 210 },
  { key: 'B5', label: 'B5 (176×250)', width: 176, height: 250 },
  { key: 'Letter', label: 'Letter (216×279)', width: 216, height: 279 },
  { key: 'Legal', label: 'Legal (216×356)', width: 216, height: 356 }
]

export const CUSTOM_PAPER = 'custom'

/** 与 Core Margin 默认值一致。 */
export const DEFAULT_MARGIN = { top: 10, bottom: 10, left: 10, right: 10 }

export type Orientation = 'portrait' | 'landscape'

function num(v: unknown, fallback: number): number {
  const n = Number(v)
  return Number.isFinite(n) ? n : fallback
}

/** 幂等：保证 template.page / page.margin 存在且为数字；已有值不动。返回 page 对象。 */
export function ensurePage(template: any): any {
  if (!template.page) template.page = {}
  const page = template.page
  page.width = num(page.width, 210)
  page.height = num(page.height, 297)
  if (!page.margin) page.margin = {}
  for (const k of ['top', 'bottom', 'left', 'right'] as const) {
    page.margin[k] = num(page.margin[k], DEFAULT_MARGIN[k])
  }
  return page
}

/** 方向按几何判定（width > height 为横向），不信任可能过期的 page.orientation。 */
export function currentOrientation(page: any): Orientation {
  return num(page?.width, 210) > num(page?.height, 297) ? 'landscape' : 'portrait'
}

/** 匹配预设时忽略方向（横向 A4 仍是 A4）；匹配不上返回 'custom'。 */
export function detectPaperPreset(page: any): string {
  const w = num(page?.width, 210)
  const h = num(page?.height, 297)
  for (const p of PAPER_PRESETS) {
    if ((w === p.width && h === p.height) || (w === p.height && h === p.width)) return p.key
  }
  return CUSTOM_PAPER
}

/** 套用纸张预设，保持当前方向；'custom' 不做任何事。 */
export function applyPaperPreset(page: any, key: string): void {
  const preset = PAPER_PRESETS.find(p => p.key === key)
  if (!preset) return
  const landscape = currentOrientation(page) === 'landscape'
  page.width = landscape ? preset.height : preset.width
  page.height = landscape ? preset.width : preset.height
  page.orientation = landscape ? 'landscape' : 'portrait'
}

/** 切换方向：需要时交换宽高，并同步 page.orientation（渲染器只看宽高）。 */
export function setOrientation(page: any, orientation: Orientation): void {
  const w = num(page?.width, 210)
  const h = num(page?.height, 297)
  const isLandscape = w > h
  if (orientation === 'landscape' && !isLandscape) { page.width = h; page.height = w }
  else if (orientation === 'portrait' && isLandscape) { page.width = h; page.height = w }
  page.orientation = orientation
}
