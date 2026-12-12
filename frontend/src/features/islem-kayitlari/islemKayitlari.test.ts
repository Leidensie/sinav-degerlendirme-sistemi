import { describe, expect, it } from 'vitest'
import { BOS_SUZGEC, sorguMetni } from './api'

describe('işlem kayıtları sorgusu', () => {
  it('yalnız dolu filtreler sorguya yazılır', () => {
    expect(sorguMetni('Bolum', BOS_SUZGEC)).toBe('kapsam=Bolum')
    expect(sorguMetni('Fakulte', { ...BOS_SUZGEC, baslangic: '2026-12-01', tur: 'Giris' })).toBe('kapsam=Fakulte&baslangic=2026-12-01&tur=Giris')
  })
})
