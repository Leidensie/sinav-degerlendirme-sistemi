import { Card } from '@/components/ui/Card'
import { useOturum } from '@/features/auth/useOturum'

export function DersPanosuSayfasi() {
  const { kullanici } = useOturum()
  return (
    <div className="space-y-4">
      <h1 className="text-xl font-semibold">Derslerim</h1>
      <Card>
        <p className="text-sm text-gray-600">
          Hoş geldiniz{kullanici ? `, ${kullanici.adSoyad}` : ''}. Ders panosu (akademik yıl seçici, ders kartları, yeni ders
          ekleme) bir sonraki aşamada eklenecek.
        </p>
      </Card>
    </div>
  )
}
