import 'uni-app-types'

export {}

declare module 'vue' {
  type Hooks = App.AppInstance & Page.PageInstance
  interface ComponentCustomOptions extends Hooks {}
}

// Uni-app 类型扩展
declare global {
  interface Uni {
    $u?: any
  }
}
