import type { App } from 'vue'
import type { ReportEngineVueOptions } from './types'
import { ReportClient } from './api/report'
import ReportViewer from './components/ReportViewer.vue'
import ReportEditor from './components/ReportEditor.vue'

/**
 * 全局配置（app.use 时设置）
 */
let globalConfig: Required<ReportEngineVueOptions> = {
  apiBase: '/api/reports',
  theme: 'light',
  defaultFont: 'Microsoft YaHei',
}

let globalClient: ReportClient | null = null

/** 内部 API：获取/创建全局 client */
export function getClient(): ReportClient {
  if (!globalClient) {
    globalClient = new ReportClient(globalConfig.apiBase)
  }
  return globalClient
}

/** 重置 client（测试用） */
export function resetClient(): void {
  globalClient = null
}

/** Vue Plugin install */
export function install(app: App, options: ReportEngineVueOptions = {}): void {
  globalConfig = {
    apiBase: options.apiBase ?? '/api/reports',
    theme: options.theme ?? 'light',
    defaultFont: options.defaultFont ?? 'Microsoft YaHei',
  }
  globalClient = new ReportClient(globalConfig.apiBase)

  // 全局注入：组件可以直接 inject('reportClient') / inject('reportConfig')
  app.provide('reportClient', globalClient)
  app.provide('reportConfig', globalConfig)

  // 全局注册组件
  app.component('ReportViewer', ReportViewer)
  app.component('ReportEditor', ReportEditor)
}

/** 默认导出（app.use 友好） */
export default { install }

/** 命名导出 */
export { ReportViewer, ReportEditor }
export { ReportClient, downloadBlob } from './api/report'

// ===== 设计器子组件导出 =====
// 供使用方（如 web/frontend）直接复用，避免在业务项目里再拷贝一份造成重复维护
export {
  Toolbox,
  PropertyPanel,
  TemplateEditor,
  PreviewCanvas,
  BandTree,
  PagePanel,
  PAPER_PRESETS,
  CUSTOM_PAPER,
  DEFAULT_MARGIN,
  ensurePage,
  detectPaperPreset,
  applyPaperPreset,
  currentOrientation,
  setOrientation,
  ELEMENT_TYPES,
  findTypeDef,
  textBoxType,
  SUMMARY_FUNCTIONS,
  SYSTEM_VARIABLES,
  BARCODE_FORMATS,
  CHART_TYPES,
  IMAGE_SIZING,
  SHAPE_TYPES,
  LINE_DIRECTIONS,
  FORMATS
} from './editor'

export type { ElementKind, ElementTypeDef, PaperPreset, Orientation } from './editor'

// ===== 纯前端渲染核心（可独立用于一致性校验/服务端渲染）=====
// renderBatch：批量预览（mail-merge）——同一模板 + 多份完整数据 → 每份一个独立文档
export {
  renderTemplate,
  renderBatch,
  toSummary,
  evalExpression,
  evalSummary,
  buildChartConfig,
  MM_TO_PX
} from './render/renderCore'

// HTML 元素支撑：白名单净化 + 提取规范 v1（与 .NET/Java HtmlTextExtractor 对齐）
export { sanitizeHtml, extractHtmlText } from './render/sanitize'

export type {
  RenderedItem,
  RenderedBand,
  RenderedBox,
  RenderedDoc,
  RenderTextStyle,
  RenderOptions
} from './render/renderCore'
export type {
  RenderRequest,
  RenderResponse,
  BatchRenderRequest,
  BatchRenderResponse,
  PageInfo,
  RenderedElementInfo,
  FontInfo,
  ReportEngineVueOptions,
} from './types'