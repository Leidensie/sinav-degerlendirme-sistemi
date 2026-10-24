import { Modal } from '@/components/ui/Modal'
import { Uyari } from '@/components/ui/Uyari'
import { sinavFormatiAdi, sinavTuruAdi } from './etiketler'
import type { SinavFormati, SinavTuru } from './types'

const aciklamalar: Record<SinavFormati, string> = {
  CoktanSecmeli: 'Optik okuyucu dosyası (.txt) ve sınıf listesi yüklenir; cevap anahtarına göre puanlanır.',
  AcikUclu: 'Puanların bulunduğu sınıf listesi (Excel) yüklenir; soru bazlı puanlar da okunabilir.',
}

type Props = {
  tur: SinavTuru | null
  kapat: () => void
  sec: (format: SinavFormati) => void
  yukleniyor?: boolean
  hata?: string | null
}

/** "Yeni Sınav Girişi"nde önce sınav formatı sorulur (GEREKSINIMLER §6). */
export function SinavFormatiModali({ tur, kapat, sec, yukleniyor, hata }: Props) {
  return (
    <Modal acik={tur !== null} kapat={kapat} baslik={tur ? `Yeni ${sinavTuruAdi[tur]} Sınavı` : ''}>
      {hata && (
        <div className="mb-3">
          <Uyari tur="hata">{hata}</Uyari>
        </div>
      )}
      <p className="mb-4 text-sm text-gray-600">Sınav türünü seçin:</p>
      <div className="grid gap-3 sm:grid-cols-2">
        {(['CoktanSecmeli', 'AcikUclu'] as const).map((f) => (
          <button
            key={f}
            type="button"
            disabled={yukleniyor}
            onClick={() => sec(f)}
            className="rounded-lg border-2 border-gray-200 p-4 text-left transition hover:border-vurgu-500 hover:bg-vurgu-50 focus-visible:border-vurgu-500 disabled:opacity-60 focus-visible:outline-none"
          >
            <div className="font-semibold">{sinavFormatiAdi[f]}</div>
            <div className="mt-1 text-xs text-gray-500">{aciklamalar[f]}</div>
          </button>
        ))}
      </div>
    </Modal>
  )
}
