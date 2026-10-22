import { useContext } from 'react'
import { OturumContext, type Oturum } from './OturumContext'

export function useOturum(): Oturum {
  const oturum = useContext(OturumContext)
  if (!oturum) throw new Error('useOturum, OturumProvider içinde kullanılmalı')
  return oturum
}
