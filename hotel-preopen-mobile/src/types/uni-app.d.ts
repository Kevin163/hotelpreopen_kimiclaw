/// <reference types="@dcloudio/types" />

// Uni-app 类型扩展声明

declare namespace UniApp {
  interface GetLocationSuccess {
    latitude: number
    longitude: number
    speed?: number
    accuracy?: number
    altitude?: number
    verticalAccuracy?: number
    horizontalAccuracy?: number
    address?: UniApp.Address
  }
  
  interface Address {
    country: string
    province: string
    city: string
    district: string
    street: string
    streetNum: string
    poiName: string
    postalCode: string
    cityCode: string
  }
}

// 扩展 Uni 接口
declare interface Uni {
  $u?: any
}

// 网络状态
interface NetworkStatus {
  isConnected: boolean
  networkType: 'wifi' | '2g' | '3g' | '4g' | '5g' | 'unknown' | 'none'
}
