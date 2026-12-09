import { Card } from '@/components/ui/Card'
import { useYapayZekaDurumu } from './api'

/**
 * Analiz raporundaki "Yapay Zeka Yorumu" kartı (GEREKSINIMLER §12). Servis yapılandırılana kadar "Yakında" rozetiyle yer tutucu;
 * servis gelince yorum üretme burada açılır. Yazdırırken gizlenir.
 */
export function YapayZekaKarti() {
  const durum = useYapayZekaDurumu()
  const hazir = durum.data?.yapilandirildi === true

  return (
    <Card className="space-y-2 border-dashed print:hidden">
      <div className="flex items-center gap-2">
        <svg aria-hidden viewBox="0 0 24 24" className="h-5 w-5 text-violet-500" fill="currentColor">
          <path d="M12 2l1.8 5.4L19 9l-5.2 1.6L12 16l-1.8-5.4L5 9l5.2-1.6L12 2zm6 12l.9 2.6L21.5 17l-2.6.9L18 20.5l-.9-2.6L14.5 17l2.6-.9L18 14z" />
        </svg>
        <h2 className="text-base font-semibold">Yapay Zeka Yorumu</h2>
        {!hazir && <span className="rounded-full bg-violet-100 px-2 py-0.5 text-xs font-medium text-violet-800">Yakında</span>}
      </div>
      <p className="text-sm text-gray-600">
        Sınav sonuçlarının, soru ve öğrenme çıktısı başarılarının yapay zeka ile kısa bir değerlendirmesi ve iyileştirme önerileri bu kartta
        yer alacak.
      </p>
      {durum.data && !hazir && <p className="text-xs text-gray-500">{durum.data.mesaj}</p>}
    </Card>
  )
}
