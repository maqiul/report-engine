<template>
  <div class="report-editor">
    <div class="editor-toolbar">
      <div class="tgroup" aria-label="文件">
        <button class="tbtn" @click="newTemplate" title="新建模板">📄 新建</button>
        <button class="tbtn" @click="triggerOpen" title="打开 .rptx">📂 打开</button>
        <button class="tbtn" @click="saveTemplate" title="保存为 .rptx">💾 保存</button>
        <button class="tbtn" @click="toggleRecent" title="最近文件">🕘 最近</button>
        <input ref="fileInput" type="file" accept=".rptx,.json,application/json" class="hidden-file" @change="onFilePicked" />
      </div>
      <div class="tgroup" aria-label="模式">
        <button class="tab" :class="{ active: mode === 'code' }" @click="mode = 'code'">代码</button>
        <button class="tab" :class="{ active: mode === 'visual' }" @click="mode = 'visual'">可视化</button>
        <button class="tab" :class="{ active: mode === 'preview' }" @click="mode = 'preview'">预览</button>
      </div>
      <div class="tgroup" aria-label="编辑">
        <button class="tbtn" :disabled="histIdx <= 0" @click="undo" title="撤销 (Ctrl+Z)">↶ 撤销</button>
        <button class="tbtn" :disabled="histIdx >= history.length - 1" @click="redo" title="重做 (Ctrl+Y)">↷ 重做</button>
        <button class="tbtn" :disabled="!currentElement" @click="handleCopy" title="复制 (Ctrl+C)">⧉ 复制</button>
        <button class="tbtn" :disabled="!copied" @click="handlePaste" title="粘贴 (Ctrl+V)">📋 粘贴</button>
        <button class="tbtn" :disabled="!currentElement" @click="handleCut" title="剪切 (Ctrl+X)">✂ 剪切</button>
      </div>
      <div class="tgroup" aria-label="对齐">
        <button class="tbtn" :disabled="!currentElement" @click="alignLeft" title="左对齐">⇤</button>
        <button class="tbtn" :disabled="!currentElement" @click="alignHCenter" title="水平居中">⇹</button>
        <button class="tbtn" :disabled="!currentElement" @click="alignRight" title="右对齐">⇥</button>
        <button class="tbtn" :disabled="!currentElement" @click="alignTop" title="顶对齐">⤒</button>
        <button class="tbtn" :disabled="!currentElement" @click="alignVCenter" title="垂直居中">⇕</button>
        <button class="tbtn" :disabled="!currentElement" @click="alignBottom" title="底对齐">⤓</button>
      </div>
      <div class="tgroup" aria-label="组合与锁定">
        <button class="tbtn" :disabled="selection.length < 2" @click="groupSelection" title="组合 (Ctrl+G)">⛓ 组合</button>
        <button class="tbtn" :disabled="!hasGroup" @click="ungroupSelection" title="取消组合">⛓ 取消</button>
        <button class="tbtn" :disabled="!currentElement" @click="toggleLock" title="锁定/解锁 (Ctrl+L)">🔒 锁定</button>
        <button class="tbtn" :class="{ on: formatPainterActive }" @click="toggleFormatPainter" title="格式刷 (Ctrl+Shift+C)">🖌 格式刷</button>
      </div>
      <div class="tgroup" aria-label="视图">
        <button class="tbtn" @click="zoomOut" title="缩小">🔍−</button>
        <span class="zoom-lbl">{{ Math.round(zoom * 100) }}%</span>
        <button class="tbtn" @click="zoomIn" title="放大">🔍+</button>
        <button class="tbtn" @click="zoomFit" title="适合">⤢</button>
        <button class="tbtn" :class="{ on: showGrid }" @click="showGrid = !showGrid" title="网格开关">▦ 网格</button>
        <button class="tbtn" @click="clearSelection" title="页面设置（纸张 / 方向 / 边距）">📐 页面</button>
      </div>
    </div>

    <!-- 最近文件面板 -->
    <div v-if="recentOpen" class="recent-panel">
      <div class="recent-head">
        <span>最近文件</span>
        <button class="tbtn mini" @click="clearRecent" title="清空">清空</button>
        <button class="tbtn mini" @click="recentOpen = false">×</button>
      </div>
      <div v-if="!recent.length" class="recent-empty">暂无记录</div>
      <button v-for="(r, i) in recent" :key="i" class="recent-item" @click="loadRecent(r)">
        <span class="rn">{{ r.name }}</span>
        <span class="rt">{{ formatTime(r.at) }}</span>
      </button>
    </div>

    <!-- 代码模式 -->
    <div v-show="mode === 'code'" class="pane code-pane">
      <textarea class="code-editor" v-model="templateJsonText" spellcheck="false" @change="commit"></textarea>
    </div>

    <!-- 可视化模式 -->
    <div v-show="mode === 'visual'" class="pane visual-pane">
      <div class="visual-left">
        <Toolbox @add="handleAddElement" @addBand="handleAddBand" />
        <BandTree
          :bands="templateObj.bands || []"
          :selectedBandIndex="selectedBandIdx"
          @select="(i: number) => (selectedBandIdx = i)"
          @moveUp="handleMoveBand($event, -1)"
          @moveDown="handleMoveBand($event, 1)"
          @duplicate="handleDuplicateBand"
          @remove="handleRemoveBand"
        />
      </div>
      <div class="visual-center">
        <TemplateEditor
          :template="templateObj"
          :selectedBandIndex="selectedBandIdx"
          :selectedElementIndex="selectedElementIdx"
          :zoom="zoom"
          :data="data"
          :show-grid="showGrid"
          :format-painter-active="formatPainterActive"
          @formatPaint="onFormatPaint"
          @selectBand="(i: number) => (selectedBandIdx = i)"
          @selectElement="(bi: number, ei: number) => { selectedBandIdx = bi; selectedElementIdx = ei }"
          @selectionChange="onSelectionChange"
          @canvasClick="clearSelection"
          @update="commit"
        />
      </div>
      <div class="visual-right">
        <PropertyPanel
          v-if="currentElement"
          :element="currentElement"
          :dataSources="templateObj.dataSources || []"
          :data="data"
          @delete="handleDeleteCurrent"
          @update="commit"
        />
        <PagePanel v-else :template="templateObj" @update="commit" />
      </div>
    </div>

    <!-- 预览模式（纯前端，无后端）：可就地编辑预览数据，顶层数组 = 批量预览（mail-merge） -->
    <div v-show="mode === 'preview'" class="pane preview-pane">
      <aside class="pv-side">
        <div class="pv-title">
          预览数据
          <span v-if="previewBatches" class="pv-badge">批量 {{ previewBatches.length }} 份</span>
        </div>
        <textarea
          class="pv-data-input"
          v-model="previewDataText"
          spellcheck="false"
          placeholder='单份：{ "orders": [ ... ] }&#10;批量：[ { "orders": [ ... ] }, ... ]'
        ></textarea>
        <div v-if="previewDataError" class="pv-err">{{ previewDataError }}</div>
        <div v-else class="pv-hint">顶层是数组即进入批量模式（每份数据渲染为一个独立文档）；对象为单份。留空使用外部传入的 data。</div>
      </aside>
      <PreviewCanvas
        class="pv-canvas"
        :template="templateObj"
        :data="previewData"
        :batches="previewBatches"
        :scale="1"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, watch, computed, onMounted, onBeforeUnmount } from 'vue'
import '../styles/tokens.css'
import PreviewCanvas from './editor/PreviewCanvas.vue'
import Toolbox from './editor/Toolbox.vue'
import BandTree from './editor/BandTree.vue'
import PropertyPanel from './editor/PropertyPanel.vue'
import PagePanel from './editor/PagePanel.vue'
import TemplateEditor from './editor/TemplateEditor.vue'
import { findTypeDef, type ElementKind } from './editor/elementTypes'

interface TemplateObj {
  version: string
  page?: any
  dataSources?: any[]
  bands: any[]
}

const props = defineProps<{
  modelValue: string
  data?: Record<string, any[]>
}>()

const emit = defineEmits<{ 'update:modelValue': [value: string] }>()

const mode = ref<'code' | 'visual' | 'preview'>('visual')
const templateJsonText = ref(props.modelValue || defaultTemplate())
const data = computed(() => props.data ?? {})

// ===== 预览 tab 的数据来源（支持批量：顶层数组 = 多份 payload） =====
// 文本框为空 → 沿用外部 props.data（可能是对象，也可能是数组，来自使用方 JSON.parse）
// 文本框非法 JSON → 温和提示并回退到外部 data（不污染模板/保存链路）
const previewDataText = ref('')
const previewSource = computed<any>(() => {
  const t = previewDataText.value.trim()
  if (!t) return props.data ?? {}
  try { return JSON.parse(t) } catch { return null }
})
const previewDataError = computed(() => {
  const t = previewDataText.value.trim()
  if (!t) return ''
  try {
    JSON.parse(t)
    return ''
  } catch (e: any) {
    return '预览数据 JSON 解析失败：' + (e?.message || '格式不正确') + '（已回退到外部 data）'
  }
})
// 顶层是数组 → 批量模式；否则单份模式。外部传入的 data 是数组时同样进入批量模式。
const previewBatches = computed<Record<string, any[]>[] | undefined>(() =>
  Array.isArray(previewSource.value) ? previewSource.value : undefined)
const previewData = computed<Record<string, any[]>>(() =>
  previewSource.value && !Array.isArray(previewSource.value) ? previewSource.value : {})
const zoom = ref(1)
const showGrid = ref(true)

const templateObj = computed<TemplateObj>(() => {
  try { return JSON.parse(templateJsonText.value) }
  catch { return { version: '1.0', bands: [] } }
})

function defaultTemplate(): string {
  return JSON.stringify({
    version: '1.0',
    page: { width: 210, height: 297, unit: 'mm', margin: { top: 10, bottom: 10, left: 10, right: 10 } },
    dataSources: [],
    bands: []
  }, null, 2)
}

// ====== undo / redo 历史栈 ======
const history = ref<string[]>([])
const histIdx = ref(-1)

function commit() {
  // 把对 templateObj 的引用式修改序列化回文本（PropertyPanel/TemplateEditor 直接改对象引用）
  templateJsonText.value = JSON.stringify(templateObj.value, null, 2)
  emit('update:modelValue', templateJsonText.value)
  pushHistory()
}

function pushHistory() {
  // 截断 redo 分支后压入当前快照
  history.value = history.value.slice(0, histIdx.value + 1)
  history.value.push(templateJsonText.value)
  if (history.value.length > 100) history.value.shift()
  histIdx.value = history.value.length - 1
}

function undo() {
  if (histIdx.value > 0) {
    histIdx.value--
    templateJsonText.value = history.value[histIdx.value]
    emit('update:modelValue', templateJsonText.value)
  }
}

function redo() {
  if (histIdx.value < history.value.length - 1) {
    histIdx.value++
    templateJsonText.value = history.value[histIdx.value]
    emit('update:modelValue', templateJsonText.value)
  }
}

function onKey(e: KeyboardEvent) {
  if (!(e.ctrlKey || e.metaKey)) return
  const tag = (e.target as HTMLElement)?.tagName
  if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return
  const k = e.key.toLowerCase()
  if (k === 'z' && !e.shiftKey) { e.preventDefault(); undo() }
  else if (k === 'y' || (k === 'z' && e.shiftKey)) { e.preventDefault(); redo() }
  else if (k === 'c') { e.preventDefault(); handleCopy() }
  else if (k === 'v') { e.preventDefault(); handlePaste() }
  else if (k === 'x') { e.preventDefault(); handleCut() }
  else if (k === 'g' && !e.shiftKey) { e.preventDefault(); groupSelection() }
  else if (k === 'l') { e.preventDefault(); toggleLock() }
  else if (k === 'c' && e.shiftKey) { e.preventDefault(); toggleFormatPainter() }
}

onMounted(() => { pushHistory(); window.addEventListener('keydown', onKey) })
onBeforeUnmount(() => window.removeEventListener('keydown', onKey))

watch(() => props.modelValue, (val) => {
  if (val !== templateJsonText.value) templateJsonText.value = val
})

const selectedBandIdx = ref(0)
const selectedElementIdx = ref(-1)
// 多选集合：[bandIndex, elementIndex][]
const selection = ref<Array<[number, number]>>([])

function onSelectionChange(keys: Array<[number, number]>) {
  selection.value = keys
}

// 取消元素选中 → 右侧回到页面设置
function clearSelection() {
  selectedElementIdx.value = -1
  selection.value = []
}

const currentElement = computed(() =>
  templateObj.value.bands?.[selectedBandIdx.value]?.elements?.[selectedElementIdx.value] ?? null)

// ====== Toolbox：插入元素（工厂造默认属性，type 对齐后端） ======
function handleAddElement(kind: ElementKind) {
  const def = findTypeDef(kind)
  if (!def) return
  const t = JSON.parse(JSON.stringify(templateObj.value))
  if (!t.bands[selectedBandIdx.value]) {
    t.bands[selectedBandIdx.value] = { type: 'detail', height: 10, elements: [] }
  }
  if (!t.bands[selectedBandIdx.value].elements) t.bands[selectedBandIdx.value].elements = []
  t.bands[selectedBandIdx.value].elements.push(def.create())
  selectedElementIdx.value = t.bands[selectedBandIdx.value].elements.length - 1
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

function handleAddBand(type: string) {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  t.bands.push({ type, height: type === 'detail' ? 10 : 15, elements: [] })
  selectedBandIdx.value = t.bands.length - 1
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

// ====== BandTree ======
function handleMoveBand(idx: number, delta: number) {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  const j = idx + delta
  if (j < 0 || j >= t.bands.length) return
  ;[t.bands[idx], t.bands[j]] = [t.bands[j], t.bands[idx]]
  selectedBandIdx.value = j
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

function handleDuplicateBand(idx: number) {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  t.bands.splice(idx + 1, 0, JSON.parse(JSON.stringify(t.bands[idx])))
  selectedBandIdx.value = idx + 1
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

function handleRemoveBand(idx: number) {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  t.bands.splice(idx, 1)
  if (selectedBandIdx.value >= t.bands.length) selectedBandIdx.value = Math.max(0, t.bands.length - 1)
  selectedElementIdx.value = -1
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

function handleDeleteCurrent() {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  const keys = selection.value.length ? selection.value : ([[selectedBandIdx.value, selectedElementIdx.value]] as Array<[number, number]>)
  // 按 band 分组倒序删除，避免索引错位
  const byBand = new Map<number, number[]>()
  for (const [b, i] of keys) {
    if (!byBand.has(b)) byBand.set(b, [])
    byBand.get(b)!.push(i)
  }
  for (const [b, idxs] of byBand) {
    const els = t.bands?.[b]?.elements
    if (!els) continue
    for (const i of idxs.sort((x, y) => y - x)) {
      if (i >= 0 && i < els.length) els.splice(i, 1)
    }
  }
  selectedElementIdx.value = -1
  selection.value = []
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

// ====== 模板文件管理（纯前端：File 读 / Blob 下载） ======
const fileInput = ref<HTMLInputElement | null>(null)
const recentOpen = ref(false)
interface RecentItem { name: string; json: string; at: number }
const recent = ref<RecentItem[]>([])
const RECENT_KEY = 'report-engine.recent'

function loadRecentStore() {
  try {
    const raw = localStorage.getItem(RECENT_KEY)
    if (raw) recent.value = JSON.parse(raw)
  } catch { recent.value = [] }
}
function saveRecentStore() {
  try { localStorage.setItem(RECENT_KEY, JSON.stringify(recent.value.slice(0, 10))) } catch { /* ignore */ }
}
function pushRecent(name: string, json: string) {
  recent.value = recent.value.filter(r => r.name !== name)
  recent.value.unshift({ name, json, at: Date.now() })
  if (recent.value.length > 10) recent.value = recent.value.slice(0, 10)
  saveRecentStore()
}
function toggleRecent() {
  if (!recentOpen.value) loadRecentStore()
  recentOpen.value = !recentOpen.value
}
function clearRecent() {
  recent.value = []
  saveRecentStore()
}
function loadRecent(r: RecentItem) {
  templateJsonText.value = r.json
  recentOpen.value = false
  emit('update:modelValue', r.json)
}
function formatTime(at: number): string {
  const d = new Date(at)
  const p = (n: number) => String(n).padStart(2, '0')
  return `${p(d.getMonth() + 1)}-${p(d.getDate())} ${p(d.getHours())}:${p(d.getMinutes())}`
}

function newTemplate() {
  templateJsonText.value = defaultTemplate()
  selectedBandIdx.value = 0
  selectedElementIdx.value = -1
  selection.value = []
  history.value = []
  histIdx.value = -1
  pushHistory()
  emit('update:modelValue', templateJsonText.value)
}

function triggerOpen() {
  fileInput.value?.click()
}

function onFilePicked(e: Event) {
  const input = e.target as HTMLInputElement
  const f = input.files?.[0]
  if (!f) return
  const reader = new FileReader()
  reader.onload = () => {
    const text = String(reader.result || '')
    try {
      JSON.parse(text) // 校验合法性
      templateJsonText.value = text
      emit('update:modelValue', text)
      pushHistory()
      pushRecent(f.name, text)
    } catch {
      window.alert('文件不是合法的模板 JSON')
    }
  }
  reader.readAsText(f)
  input.value = ''
}

function saveTemplate() {
  const name = 'template-' + new Date().toISOString().slice(0, 10) + '.rptx'
  const blob = new Blob([templateJsonText.value], { type: 'application/json' })
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = name
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  URL.revokeObjectURL(url)
  pushRecent(name, templateJsonText.value)
}

// ====== 复制 / 粘贴 / 剪切 ======
const copied = ref<any>(null)
function handleCopy() {
  if (!currentElement.value) return
  copied.value = JSON.parse(JSON.stringify(currentElement.value))
}
function handlePaste() {
  if (!copied.value) return
  const t = JSON.parse(JSON.stringify(templateObj.value))
  if (!t.bands[selectedBandIdx.value]) t.bands[selectedBandIdx.value] = { type: 'detail', height: 10, elements: [] }
  if (!t.bands[selectedBandIdx.value].elements) t.bands[selectedBandIdx.value].elements = []
  const el = JSON.parse(JSON.stringify(copied.value))
  el.x = Number(el.x || 0) + 5
  el.y = Number(el.y || 0) + 3
  t.bands[selectedBandIdx.value].elements.push(el)
  selectedElementIdx.value = t.bands[selectedBandIdx.value].elements.length - 1
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}
function handleCut() { handleCopy(); handleDeleteCurrent() }

// ====== 画布缩放 ======
function zoomIn() { zoom.value = Math.min(3, Math.round((zoom.value + 0.25) * 100) / 100) }
function zoomOut() { zoom.value = Math.max(0.5, Math.round((zoom.value - 0.25) * 100) / 100) }
function zoomFit() { zoom.value = 1 }

// ====== 对齐（单选时对齐到页面宽/带区高；多选时按整体包围盒对齐） ======
function mutateSelected(fn: (el: any, pageW: number, bandH: number, box: { minX: number; minY: number; maxX: number; maxY: number; w: number; h: number }) => void) {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  const keys = selection.value.length ? selection.value : ([[selectedBandIdx.value, selectedElementIdx.value]] as Array<[number, number]>)
  const targets = keys.map(([b, i]) => ({ b, i, el: t.bands?.[b]?.elements?.[i] })).filter(x => x.el)
  if (!targets.length) return
  const pageW = Number(t.page?.width || 210)
  const minX = Math.min(...targets.map(x => Number(x.el.x || 0)))
  const minY = Math.min(...targets.map(x => Number(x.el.y || 0)))
  const maxX = Math.max(...targets.map(x => Number(x.el.x || 0) + Number(x.el.width || 0)))
  const maxY = Math.max(...targets.map(x => Number(x.el.y || 0) + Number(x.el.height || 0)))
  const box = { minX, minY, maxX, maxY, w: maxX - minX, h: maxY - minY }
  for (const x of targets) fn(x.el, pageW, Number(t.bands?.[x.b]?.height || 0), box)
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}
const alignLeft = () => mutateSelected((el, _w, _h, box) => { el.x = box.minX })
const alignHCenter = () => mutateSelected((el, w, _h, box) => { el.x = box.minX + (w - box.w) / 2 })
const alignRight = () => mutateSelected((el, w, _h, box) => { el.x = w - box.w })
const alignTop = () => mutateSelected((el, _w, _h, box) => { el.y = box.minY })
const alignVCenter = () => mutateSelected((el, _w, h, box) => { el.y = box.minY + (h - box.h) / 2 })
const alignBottom = () => mutateSelected((el, _w, h, box) => { el.y = h - box.h })

// ====== 组合 / 取消组合（用 Core 模板的 groupId 字段） ======
function groupSelection() {
  if (selection.value.length < 2) return
  const gid = 'g' + Date.now().toString(36) + Math.random().toString(36).slice(2, 6)
  const t = JSON.parse(JSON.stringify(templateObj.value))
  for (const [b, i] of selection.value) {
    const el = t.bands?.[b]?.elements?.[i]
    if (el) el.groupId = gid
  }
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

function ungroupSelection() {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  for (const [b, i] of selection.value) {
    const el = t.bands?.[b]?.elements?.[i]
    if (el) delete el.groupId
  }
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

const hasGroup = computed(() => {
  if (!currentElement.value) return false
  return !!currentElement.value.groupId
})

// ====== 锁定 / 解锁 ======
function toggleLock() {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  const keys = selection.value.length ? selection.value : ([[selectedBandIdx.value, selectedElementIdx.value]] as Array<[number, number]>)
  // 全部锁定 → 全部解锁；否则全部锁定
  const els = keys.map(([b, i]) => t.bands?.[b]?.elements?.[i]).filter(Boolean)
  if (!els.length) return
  const allLocked = els.every(e => e.locked)
  for (const e of els) e.locked = !allLocked
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}

// ====== 格式刷 ======
const formatPainterActive = ref(false)
const formatPainterSource = ref<any>(null)

function toggleFormatPainter() {
  formatPainterActive.value = !formatPainterActive.value
  formatPainterSource.value = null
}

function onFormatPaint(bi: number, ei: number) {
  const t = JSON.parse(JSON.stringify(templateObj.value))
  const el = t.bands?.[bi]?.elements?.[ei]
  if (!el) return
  if (!formatPainterSource.value) {
    // 第一次点击：捕获样式源
    formatPainterSource.value = JSON.parse(JSON.stringify(el))
    return
  }
  // 第二次及以后：把源样式套到目标
  const src = formatPainterSource.value
  const STYLE_KEYS = ['font', 'alignment', 'backgroundColor', 'border', 'borderColor', 'lineWidth', 'lineColor', 'fillColor', 'borderRadius']
  for (const k of STYLE_KEYS) {
    if (src[k] !== undefined) el[k] = JSON.parse(JSON.stringify(src[k]))
  }
  templateJsonText.value = JSON.stringify(t, null, 2)
  commit()
}
</script>

<style scoped>
.report-editor { display: flex; flex-direction: column; height: 100%; position: relative; font-family: 'Microsoft YaHei', 'PingFang SC', system-ui, sans-serif; }
.editor-toolbar { display: flex; flex-wrap: wrap; gap: 6px; padding: 8px 12px; background: #1e1e1e; border-bottom: 1px solid #2d2d2d; align-items: center; }
.tab { background: transparent; border: none; color: #969696; padding: 6px 14px; cursor: pointer; font-size: 13px; border-radius: 3px; white-space: nowrap; flex: 0 0 auto; }
.tab:hover { background: #2d2d2d; color: #cccccc; }
.tab.active { background: #0e639c; color: #fff; }
.tgroup { display: flex; align-items: center; gap: 2px; padding: 2px; border: 1px solid #2d2d2d; border-radius: 4px; background: #252526; flex: 0 0 auto; }
.zoom-lbl { color: #cccccc; font-size: 12px; min-width: 42px; text-align: center; white-space: nowrap; flex: 0 0 auto; }
.tbtn { background: #2d2d2d; border: 1px solid #3c3c3c; color: #cccccc; padding: 4px 10px; font-size: 12px; border-radius: 3px; cursor: pointer; white-space: nowrap; flex: 0 0 auto; }
.tbtn:hover:not(:disabled) { background: #3c3c3c; }
.tbtn:disabled { opacity: 0.4; cursor: not-allowed; }
.tbtn.on { background: #0e639c; color: #fff; border-color: #0e639c; }
.tbtn.mini { padding: 1px 6px; font-size: 11px; }
.hidden-file { display: none; }

.recent-panel {
  position: absolute;
  top: 40px;
  left: 12px;
  z-index: 50;
  min-width: 260px;
  background: #252526;
  border: 1px solid #3c3c3c;
  border-radius: 4px;
  box-shadow: 0 6px 18px rgba(0, 0, 0, 0.4);
  padding: 6px;
}
.recent-head {
  display: flex; align-items: center; gap: 6px;
  color: #ccc; font-size: 12px; padding: 2px 4px 6px;
  border-bottom: 1px solid #3c3c3c; margin-bottom: 4px;
}
.recent-head span { flex: 1; }
.recent-empty { color: #777; font-size: 12px; padding: 10px 6px; }
.recent-item {
  display: flex; width: 100%; gap: 8px; align-items: center;
  background: transparent; border: none; cursor: pointer;
  color: #ddd; font-size: 12px; padding: 5px 6px; border-radius: 3px; text-align: left;
}
.recent-item:hover { background: #0e639c; color: #fff; }
.rn { flex: 1; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.rt { color: #888; font-size: 11px; }
.recent-item:hover .rt { color: #ddd; }
.pane { flex: 1; overflow: hidden; }
.code-pane { padding: 12px; background: #1e1e1e; }
.code-editor { width: 100%; height: 100%; background: #1e1e1e; color: #d4d4d4; border: 1px solid #2d2d2d; font-family: 'Cascadia Code', 'Consolas', monospace; font-size: 13px; padding: 12px; resize: none; outline: none; box-sizing: border-box; }
.visual-pane { display: grid; grid-template-columns: 220px 1fr 300px; background: var(--panel-bg); }
.visual-left { background: var(--panel-bg); border-right: 1px solid var(--border); overflow-y: auto; }
.visual-center { background: #1e1e1e; overflow: auto; }
.visual-right { background: var(--panel-bg); border-left: 1px solid var(--border); overflow-y: auto; }
.preview-pane { background: #fff; display: flex; }
.pv-side { width: 300px; flex-shrink: 0; background: var(--panel-bg); border-right: 1px solid var(--border); padding: 10px; display: flex; flex-direction: column; gap: 8px; }
.pv-title { color: var(--fg); font-size: 12px; display: flex; align-items: center; gap: 6px; }
.pv-badge { background: var(--accent); color: #fff; font-size: 11px; padding: 1px 6px; border-radius: 8px; }
.pv-data-input { flex: 1; min-height: 120px; background: #fff; color: var(--fg); border: 1px solid var(--border-strong); border-radius: 3px; font-family: var(--mono); font-size: 12px; padding: 8px; resize: none; outline: none; box-sizing: border-box; }
.pv-data-input:focus { border-color: var(--accent); }
.pv-err { color: var(--danger); font-size: 11px; line-height: 1.5; }
.pv-hint { color: var(--fg-muted); font-size: 11px; line-height: 1.5; }
.pv-canvas { flex: 1; min-width: 0; }
</style>
