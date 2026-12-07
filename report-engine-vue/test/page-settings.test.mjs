// 页面设置纯函数测试 —— 纸张预设 / 方向 / 边距（对齐 Core PageInfo + Margin 默认值）。
//
// 运行：npm test（pretest 会先 npm run build，本文件 import 的是构建产物 dist es 入口，
//       与 test/html-element.test.mjs / test/batch-preview.test.mjs 同一条加载路径）。
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { pathToFileURL } from 'node:url'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const distPath = join(dirname(fileURLToPath(import.meta.url)), '..', 'dist', 'report-engine-vue.es.js')
const {
  PAPER_PRESETS, CUSTOM_PAPER, DEFAULT_MARGIN,
  ensurePage, detectPaperPreset, applyPaperPreset, currentOrientation, setOrientation
} = await import(pathToFileURL(distPath).href)

// ============ ensurePage ============
test('ensurePage: 空模板补出页面与默认边距（对齐 Core 默认值）', () => {
  const t = {}
  const page = ensurePage(t)
  assert.equal(page.width, 210)
  assert.equal(page.height, 297)
  assert.deepEqual(page.margin, DEFAULT_MARGIN)
  assert.equal(t.page, page)
})

test('ensurePage: 幂等且不覆盖已有值', () => {
  const t = { page: { width: 100, height: 150, margin: { top: 5, bottom: 6, left: 7, right: 8 } } }
  const first = ensurePage(t)
  const second = ensurePage(t)
  assert.equal(first, second)
  assert.equal(t.page.width, 100)
  assert.deepEqual(t.page.margin, { top: 5, bottom: 6, left: 7, right: 8 })
})

test('ensurePage: 非法数字回落默认值，margin 缺项单独补齐', () => {
  const t = { page: { width: 'abc', height: 297, margin: { top: 3 } } }
  const page = ensurePage(t)
  assert.equal(page.width, 210)
  assert.equal(page.margin.top, 3)
  assert.equal(page.margin.bottom, DEFAULT_MARGIN.bottom)
  assert.equal(page.margin.left, DEFAULT_MARGIN.left)
  assert.equal(page.margin.right, DEFAULT_MARGIN.right)
})

// ============ 方向 ============
test('currentOrientation: 按几何判定，忽略可能过期的 orientation 字段', () => {
  assert.equal(currentOrientation({ width: 210, height: 297, orientation: 'landscape' }), 'portrait')
  assert.equal(currentOrientation({ width: 297, height: 210, orientation: 'portrait' }), 'landscape')
})

test('setOrientation: 纵向→横向交换宽高并写 orientation', () => {
  const page = { width: 210, height: 297 }
  setOrientation(page, 'landscape')
  assert.equal(page.width, 297)
  assert.equal(page.height, 210)
  assert.equal(page.orientation, 'landscape')
})

test('setOrientation: 已是目标方向时不交换宽高', () => {
  const page = { width: 210, height: 297 }
  setOrientation(page, 'portrait')
  assert.equal(page.width, 210)
  assert.equal(page.height, 297)
  assert.equal(page.orientation, 'portrait')
})

test('setOrientation: 不动边距', () => {
  const page = { width: 210, height: 297, margin: { top: 1, bottom: 2, left: 3, right: 4 } }
  setOrientation(page, 'landscape')
  assert.deepEqual(page.margin, { top: 1, bottom: 2, left: 3, right: 4 })
})

// ============ 纸张预设 ============
test('detectPaperPreset: 纵向/横向都能匹配到同一预设', () => {
  assert.equal(detectPaperPreset({ width: 210, height: 297 }), 'A4')
  assert.equal(detectPaperPreset({ width: 297, height: 210 }), 'A4')
  assert.equal(detectPaperPreset({ width: 216, height: 279 }), 'Letter')
})

test('detectPaperPreset: 非预设尺寸返回 custom', () => {
  assert.equal(detectPaperPreset({ width: 100, height: 200 }), CUSTOM_PAPER)
})

test('applyPaperPreset: 保持当前方向', () => {
  const portrait = { width: 100, height: 200 }
  applyPaperPreset(portrait, 'A5')
  assert.equal(portrait.width, 148)
  assert.equal(portrait.height, 210)

  const landscape = { width: 200, height: 100 }
  applyPaperPreset(landscape, 'A5')
  assert.equal(landscape.width, 210)
  assert.equal(landscape.height, 148)
  assert.equal(landscape.orientation, 'landscape')
})

test('applyPaperPreset: custom / 未知 key 不改尺寸', () => {
  const page = { width: 100, height: 200 }
  applyPaperPreset(page, CUSTOM_PAPER)
  applyPaperPreset(page, 'NOPE')
  assert.equal(page.width, 100)
  assert.equal(page.height, 200)
})

test('applyPaperPreset: 全部预设往返一致（套用后 detect 仍命中自己）', () => {
  for (const p of PAPER_PRESETS) {
    const page = { width: 1, height: 2 }
    applyPaperPreset(page, p.key)
    assert.equal(detectPaperPreset(page), p.key)
  }
})
