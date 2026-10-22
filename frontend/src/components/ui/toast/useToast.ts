import { useContext } from 'react'
import { ToastContext, type ToastGoster } from './ToastContext'

/** Sağ üstte kısa bildirim gösterir: toast('Dosya yüklendi'). */
export function useToast(): ToastGoster {
  const goster = useContext(ToastContext)
  if (!goster) throw new Error('useToast, ToastProvider içinde kullanılmalı')
  return goster
}
