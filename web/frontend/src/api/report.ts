import axios from 'axios'

const api = axios.create({
  baseURL: 'http://localhost:5000/api',
  timeout: 30000,
})

// 渲染请求
export interface RenderRequest {
  templateJson: string
  data: Record<string, Array<Record<string, any>>>
}

// 渲染响应
export interface RenderResponse {
  success: boolean
  error?: string
  pages: PageInfo[]
  totalPages: number
}

export interface PageInfo {
  pageNumber: number
  width: number
  height: number
  elements: RenderedElementInfo[]
}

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

export interface FontInfo {
  family: string
  size: number
  bold: boolean
  italic: boolean
  underline: boolean
  color: string
}

// 批量渲染请求（mail-merge）：同一模板 + 多份完整数据，每份一个独立文档
export interface BatchRenderRequest {
  templateJson: string
  batchData: Array<Record<string, Array<Record<string, any>>>>
}

// 批量渲染响应：documents 每项 = 一份数据的单文档 RenderResponse
export interface BatchRenderResponse {
  success: boolean
  error?: string
  documents: RenderResponse[]
  totalDocuments?: number
}

// 预览报表
export async function previewReport(request: RenderRequest): Promise<RenderResponse> {
  const response = await api.post<RenderResponse>('/render/preview', request)
  return response.data
}

// 批量预览（每份数据一个文档，页码/页眉页脚各自独立）
export async function previewBatchReport(request: BatchRenderRequest): Promise<BatchRenderResponse> {
  const response = await api.post<BatchRenderResponse>('/render/preview-batch', request)
  return response.data
}

// 导出 PDF
export async function exportPdf(request: RenderRequest): Promise<Blob> {
  const response = await api.post('/export/pdf', request, {
    responseType: 'blob',
  })
  return response.data
}

// 导出 Excel
export async function exportExcel(request: RenderRequest): Promise<Blob> {
  const response = await api.post('/export/excel', request, {
    responseType: 'blob',
  })
  return response.data
}

// 批量导出 PDF（多文档顺序拼成一份文件）
export async function exportPdfBatch(request: BatchRenderRequest): Promise<Blob> {
  const response = await api.post('/export/pdf/batch', request, {
    responseType: 'blob',
  })
  return response.data
}

// 批量导出 Excel（每文档一组 sheet）
export async function exportExcelBatch(request: BatchRenderRequest): Promise<Blob> {
  const response = await api.post('/export/excel/batch', request, {
    responseType: 'blob',
  })
  return response.data
}

// 下载文件辅助函数
export function downloadBlob(blob: Blob, filename: string) {
  const url = window.URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = filename
  document.body.appendChild(link)
  link.click()
  document.body.removeChild(link)
  window.URL.revokeObjectURL(url)
}
