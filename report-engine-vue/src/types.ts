/** ReportEngine 公共类型定义 */

/** 字体信息 */
export interface FontInfo {
  family: string
  size: number
  bold: boolean
  italic: boolean
  underline: boolean
  color: string
}

/** 渲染后的元素 */
export interface RenderedElementInfo {
  type: string
  x: number
  y: number
  width: number
  height: number
  text?: string
  font?: FontInfo
  alignment?: string
  backgroundColor?: string
  borderColor?: string
  borderWidth?: number
}

/** 单页信息 */
export interface PageInfo {
  pageNumber: number
  width: number
  height: number
  elements: RenderedElementInfo[]
}

/** 渲染请求 */
export interface RenderRequest {
  templateJson: string
  data: Record<string, Array<Record<string, any>>>
}

/** 渲染响应 */
export interface RenderResponse {
  success: boolean
  error?: string
  pages: PageInfo[]
  totalPages: number
}

/** 批量渲染请求（mail-merge）：同一模板 + 多份完整数据，每份 payload 渲染为一个独立文档 */
export interface BatchRenderRequest {
  templateJson: string
  batchData: Array<Record<string, Array<Record<string, any>>>>
}

/** 批量渲染响应：documents 每项 = 该份数据的单文档渲染结果（页码/页眉页脚各自独立） */
export interface BatchRenderResponse {
  success: boolean
  error?: string
  documents: RenderResponse[]
  totalDocuments?: number
}

/** ReportEngine Vue 插件配置 */
export interface ReportEngineVueOptions {
  /** 后端 API 地址（starter 自动暴露），默认 '/api/reports' */
  apiBase?: string
  /** 主题 */
  theme?: 'light' | 'dark'
  /** 默认字体 */
  defaultFont?: string
}