// 批量预览（mail-merge）测试 —— renderCore.renderBatch + 批量 API 客户端契约。
//
// 运行：npm test（pretest 会先 npm run build，本文件 import 的是构建产物 dist es 入口，
//       与 test/html-element.test.mjs / tests/cross-consistency/frontend-dump.mjs 同一条加载路径）。
// 契约对齐 .NET：BatchRenderRequest.BatchData（每份 payload 一个独立文档）、
//   ReportRenderer.RenderBatchAsync（文档间不共享行游标/堆叠偏移）。
import { test } from 'node:test'
import assert from 'node:assert/strict'
import { pathToFileURL } from 'node:url'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const distPath = join(dirname(fileURLToPath(import.meta.url)), '..', 'dist', 'report-engine-vue.es.js')
const { renderTemplate, renderBatch, ReportClient } = await import(pathToFileURL(distPath).href)

// detail 按 orders 展开，每行一个 band；title band 恒一个 band
const TEMPLATE = {
  page: { width: 210, height: 297 },
  bands: [
    {
      type: 'title', height: 10,
      elements: [{ type: 'text', text: '抬头', x: 0, y: 0, width: 40, height: 5 }]
    },
    {
      type: 'detail', height: 8, dataSource: 'orders',
      elements: [
        { type: 'text', text: '{{currentRow.name}}', x: 0, y: 0, width: 40, height: 5 },
        { type: 'text', text: '{{currentRow.amt}}', x: 50, y: 0, width: 30, height: 5 }
      ]
    }
  ]
}

const BATCH = [
  { orders: [{ name: 'A1', amt: 10 }, { name: 'A2', amt: 20 }] },
  { orders: [{ name: 'B1', amt: 30 }] },
  { orders: [{ name: 'C1', amt: 40 }, { name: 'C2', amt: 50 }, { name: 'C3', amt: 60 }] }
]

/** 取一个文档所有 band 里的文本，扁平成一维数组 */
function texts(doc) {
  const out = []
  for (const band of doc.bands) for (const el of band.els) if (el.kind === 'text') out.push(el.content)
  return out
}

test('renderBatch: 导出为函数（库公共 API）', () => {
  assert.equal(typeof renderBatch, 'function')
})

test('renderBatch: N 份 payload → N 个文档，docIndex 依次为 0..N-1', () => {
  const docs = renderBatch(TEMPLATE, BATCH)
  assert.equal(docs.length, 3)
  assert.deepEqual(docs.map(d => d.docIndex), [0, 1, 2])
  for (const d of docs) assert.ok(Array.isArray(d.bands), '每个文档都带 bands')
})

test('renderBatch: 每份数据各自展开，互不串数据', () => {
  const docs = renderBatch(TEMPLATE, BATCH)
  // detail 行数 = 各自 orders 行数（+1 个 title band）
  assert.equal(docs[0].bands.length, 1 + 2)
  assert.equal(docs[1].bands.length, 1 + 1)
  assert.equal(docs[2].bands.length, 1 + 3)
  assert.deepEqual(texts(docs[0]), ['抬头', 'A1', '10', 'A2', '20'])
  assert.deepEqual(texts(docs[1]), ['抬头', 'B1', '30'])
  assert.deepEqual(texts(docs[2]), ['抬头', 'C1', '40', 'C2', '50', 'C3', '60'])
})

test('renderBatch: 文档间不共享堆叠偏移 —— 每个文档几何都从 0 起算', () => {
  const docs = renderBatch(TEMPLATE, BATCH)
  // 若把三份数据串成一个流式文档，第 3 份的首 band top 会被前两份推后；
  // 独立文档必须完全一致：title band top = 0，detail 首行 top = 10 * u
  for (const d of docs) {
    assert.equal(d.bands[0].top, 0)
    assert.ok(d.bands[1].top > d.bands[0].top)
  }
  assert.equal(docs[0].bands[1].top, docs[1].bands[1].top)
  assert.equal(docs[0].bands[1].top, docs[2].bands[1].top)
  // 同一文档内 detail 第二行 = 第一行 + band 高度
  assert.equal(docs[0].bands[2].top, docs[0].bands[1].top + docs[0].bands[1].height)
})

test('renderBatch: 单份结果与 renderTemplate 完全一致（不改渲染逻辑，只做循环）', () => {
  const docs = renderBatch(TEMPLATE, BATCH, { zoom: 0.5 })
  const single = renderTemplate(TEMPLATE, BATCH[1], { zoom: 0.5 })
  assert.deepEqual(docs[1].bands, single)
})

test('renderBatch: opts 透传（zoom 影响像素几何、withStyle 关掉无样式）', () => {
  const half = renderBatch(TEMPLATE, [BATCH[0]], { zoom: 0.25, withStyle: true })[0]
  const full = renderBatch(TEMPLATE, [BATCH[0]], { zoom: 0.5, withStyle: true })[0]
  assert.equal(parseFloat(half.bands[1].top) * 2, parseFloat(full.bands[1].top))
  const bare = renderBatch(TEMPLATE, [BATCH[0]], { withStyle: false })[0]
  assert.equal(bare.bands[0].els[0].textStyle, undefined)
  assert.ok(full.bands[0].els[0].textStyle, 'withStyle 默认输出样式')
})

test('renderBatch: 空数组 → 空结果（不发渲染）', () => {
  assert.deepEqual(renderBatch(TEMPLATE, []), [])
})

test('renderBatch: 非数组入参（undefined/null/对象）→ 空结果，不抛异常', () => {
  assert.deepEqual(renderBatch(TEMPLATE, undefined), [])
  assert.deepEqual(renderBatch(TEMPLATE, null), [])
  assert.deepEqual(renderBatch(TEMPLATE, BATCH[0]), [])
})

test('renderBatch: 空 payload / 缺数据源的批次仍产出一个文档（空数据回退单行）', () => {
  const docs = renderBatch(TEMPLATE, [{}, { orders: [] }])
  assert.equal(docs.length, 2)
  for (const d of docs) {
    // detail 无数据时后端/前端一致回退渲染一行空数据 → title + 1 detail band
    assert.equal(d.bands.length, 2)
    assert.deepEqual(texts(d), ['抬头', '', ''])
  }
})

test('renderBatch: 坏模板（bands 缺失）不抛异常，每份一个空文档', () => {
  const docs = renderBatch({}, BATCH)
  assert.equal(docs.length, 3)
  for (const d of docs) assert.deepEqual(d.bands, [])
})

test('ReportClient: 批量端点方法存在（preview-batch / export pdf|excel batch）', () => {
  const c = new ReportClient('/api/reports')
  for (const m of ['previewBatchReport', 'exportPdfBatch', 'exportExcelBatch']) {
    assert.equal(typeof c[m], 'function', m + ' 应挂在 ReportClient 上')
  }
})
