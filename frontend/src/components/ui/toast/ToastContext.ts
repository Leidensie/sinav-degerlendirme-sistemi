import { createContext } from 'react'

export type ToastTuru = 'basari' | 'hata' | 'bilgi'

export type ToastGoster = (mesaj: string, tur?: ToastTuru) => void

export const ToastContext = createContext<ToastGoster | null>(null)
