# 静态资源目录

## 图标资源

需要在 `tabbar` 目录下放置以下图标文件：

- `home.png` / `home-active.png` - 工作台图标
- `inspection.png` / `inspection-active.png` - 巡检图标
- `task.png` / `task-active.png` - 任务图标
- `material.png` / `material-active.png` - 物资图标

## 其他资源

- `logo.png` - 应用 Logo (放置在 src/static/ 根目录)
- `avatar.png` - 默认头像
- `empty.png` - 空状态插图
- `location.png` - 地图标记图标
- `qrcode.png` - 二维码占位图

## 图标字体

项目中使用了 iconfont 图标，需要在 App.vue 中引入图标字体：

```css
@font-face {
  font-family: 'iconfont';
  src: url('//at.alicdn.com/t/font_xxxxxx.woff2') format('woff2');
}

.iconfont {
  font-family: "iconfont" !important;
  font-style: normal;
  -webkit-font-smoothing: antialiased;
  -moz-osx-font-smoothing: grayscale;
}
```
