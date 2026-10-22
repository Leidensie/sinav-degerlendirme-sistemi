import { Card } from '@/components/ui/Card'
import { useSaglikDurumu } from '@/features/sistem/api'

export function BaslangicSayfasi() {
  const saglik = useSaglikDurumu()

  const durum = saglik.isPending
    ? { metin: 'Kontrol ediliyor...', renk: 'bg-gray-300' }
    : saglik.isSuccess && saglik.data === 'Healthy'
      ? { metin: 'API ve veritabanı çalışıyor', renk: 'bg-green-500' }
      : { metin: 'API veya veritabanına ulaşılamıyor', renk: 'bg-red-500' }

  return (
    <Card>
      <h1 className="text-lg font-semibold">Hoş geldiniz</h1>
      <p className="mt-1 text-sm text-gray-600">Proje iskeleti hazır. Giriş ekranı Aşama 1'de eklenecek.</p>
      <div className="mt-4 flex items-center gap-2 text-sm">
        <span className={`h-2.5 w-2.5 rounded-full ${durum.renk}`} />
        {durum.metin}
      </div>
    </Card>
  )
}
