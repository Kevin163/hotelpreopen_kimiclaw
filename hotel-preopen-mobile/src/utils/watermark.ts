import type { LocationInfo } from '@/types'

/**
 * 为图片添加水印
 * @param imagePath 原图片路径
 * @param text 水印文本
 * @returns 带水印的图片路径
 */
export const addWatermark = (
  imagePath: string, 
  text: string
): Promise<string> => {
  return new Promise((resolve, reject) => {
    // 获取图片信息
    uni.getImageInfo({
      src: imagePath,
      success: (imageInfo) => {
        const { width, height } = imageInfo
        
        // 创建 canvas 上下文
        const ctx = uni.createCanvasContext('watermarkCanvas')
        
        // 绘制原图
        ctx.drawImage(imagePath, 0, 0, width, height)
        
        // 设置水印样式
        ctx.setFontSize(24)
        ctx.setFillStyle('rgba(255, 255, 255, 0.9)')
        ctx.setStrokeStyle('rgba(0, 0, 0, 0.3)')
        ctx.setLineWidth(2)
        
        // 计算水印位置（右下角）
        const padding = 20
        const lineHeight = 36
        const lines = text.split('\n')
        const maxWidth = Math.max(...lines.map(line => ctx.measureText(line).width))
        const startX = width - maxWidth - padding * 2
        const startY = height - lines.length * lineHeight - padding
        
        // 绘制背景
        ctx.setFillStyle('rgba(0, 0, 0, 0.4)')
        ctx.fillRect(startX - padding, startY - padding, maxWidth + padding * 2, lines.length * lineHeight + padding * 2)
        
        // 绘制文字
        ctx.setFillStyle('rgba(255, 255, 255, 0.95)')
        lines.forEach((line, index) => {
          ctx.fillText(line, startX, startY + index * lineHeight + 24)
        })
        
        // 绘制到 canvas
        ctx.draw(false, () => {
          // 导出图片
          uni.canvasToTempFilePath({
            canvasId: 'watermarkCanvas',
            x: 0,
            y: 0,
            width: width,
            height: height,
            destWidth: width,
            destHeight: height,
            fileType: 'jpg',
            quality: 0.8,
            success: (res) => {
              resolve(res.tempFilePath)
            },
            fail: reject
          })
        })
      },
      fail: reject
    })
  })
}

/**
 * 生成巡检水印文本
 * @param location 位置信息
 * @param serverTime 服务器时间
 * @param operatorId 操作人ID
 * @returns 水印文本
 */
export const generateInspectionWatermark = (
  location: LocationInfo,
  serverTime: string,
  operatorId: string
): string => {
  const date = new Date(serverTime)
  const timeStr = formatDateTime(date)
  const lat = location.latitude.toFixed(6)
  const lng = location.longitude.toFixed(6)
  
  return `时间: ${timeStr}\n位置: ${lat}, ${lng}\n操作人: ${operatorId}`
}

/**
 * 格式化日期时间
 */
const formatDateTime = (date: Date): string => {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  const hour = String(date.getHours()).padStart(2, '0')
  const minute = String(date.getMinutes()).padStart(2, '0')
  const second = String(date.getSeconds()).padStart(2, '0')
  
  return `${year}-${month}-${day} ${hour}:${minute}:${second}`
}

/**
 * 压缩图片
 * @param imagePath 图片路径
 * @param maxWidth 最大宽度
 * @param maxHeight 最大高度
 * @param quality 压缩质量
 * @returns 压缩后的图片路径
 */
export const compressImage = (
  imagePath: string,
  maxWidth: number = 1920,
  maxHeight: number = 1080,
  quality: number = 80
): Promise<string> => {
  return new Promise((resolve, reject) => {
    uni.getImageInfo({
      src: imagePath,
      success: (imageInfo) => {
        let { width, height } = imageInfo
        
        // 计算缩放比例
        if (width > maxWidth || height > maxHeight) {
          const ratio = Math.min(maxWidth / width, maxHeight / height)
          width = Math.floor(width * ratio)
          height = Math.floor(height * ratio)
        }
        
        // 使用 canvas 压缩
        const ctx = uni.createCanvasContext('compressCanvas')
        ctx.drawImage(imagePath, 0, 0, width, height)
        
        ctx.draw(false, () => {
          uni.canvasToTempFilePath({
            canvasId: 'compressCanvas',
            x: 0,
            y: 0,
            width: width,
            height: height,
            destWidth: width,
            destHeight: height,
            fileType: 'jpg',
            quality: quality / 100,
            success: (res) => {
              resolve(res.tempFilePath)
            },
            fail: reject
          })
        })
      },
      fail: reject
    })
  })
}
