import { useState } from 'react'
import { Link } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { Modal } from '@/components/ui/Modal'
import { Spinner } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { sinavFormatiAdi } from '@/features/dersler/etiketler'
import { raporAdi, raporYolu, useGonderilenRaporlar, useRevizyonIste, type GonderilenRapor } from './api'

const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })

/**
 * Bölüme gönderilmiş raporlar (GEREKSINIMLER-v2 §4). Bölüm başkanı kendi bölümünün raporlarını görür ve revizyon ister;
 * Dekanlık tüm fakülteninkileri görür. Yalnız "Gönderildi" durumundakiler listelenir.
 */
export function GonderilenRaporlarSayfasi({ kapsam }: { kapsam: 'bolum' | 'fakulte' }) {
  const raporlar = useGonderilenRaporlar(kapsam)
  const bilgi = useBilgiKutusu(kapsam === 'bolum' ? 'bolumRaporlar' : 'dekanlikRaporlar')
  const [revizyon, setRevizyon] = useState<GonderilenRapor | null>(null)

  return (
    <div className="space-y-6">
      <div>
        <div className="flex items-center gap-3">
          <h1 className="text-xl font-semibold">Gönderilen Raporlar</h1>
          <BilgiDugmesi bilgi={bilgi} />
        </div>
        <p className="text-sm text-gray-500">
          {kapsam === 'bolum' ? 'Öğretim elemanlarının bölümünüze gönderdiği raporlar' : 'Bölüm başkanlıklarına gönderilmiş tüm raporlar'}
        </p>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Card dolgusuz>
        {raporlar.isPending ? (
          <div className="flex justify-center py-8 text-vurgu-500">
            <Spinner />
          </div>
        ) : raporlar.isError ? (
          <div className="p-4">
            <Uyari tur="hata">{raporlar.error.message}</Uyari>
          </div>
        ) : raporlar.data.length === 0 ? (
          <p className="p-8 text-center text-sm text-gray-500">Gönderilmiş rapor yok.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full text-sm">
              <thead className="bg-gray-50 text-left text-xs font-medium text-gray-500 uppercase">
                <tr>
                  <th className="px-3 py-2">Ders</th>
                  <th className="px-3 py-2">Rapor</th>
                  <th className="px-3 py-2">Gönderen</th>
                  <th className="px-3 py-2">Gönderim</th>
                  <th className="px-3 py-2" />
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {raporlar.data.map((r) => (
                  <tr key={r.id}>
                    <td className="px-3 py-2">
                      <div className="font-medium">
                        {r.dersKodu} – {r.dersAdi}
                      </div>
                      <div className="text-xs text-gray-500">{r.donem}</div>
                    </td>
                    <td className="px-3 py-2">
                      {raporAdi(r)}
                      {r.format && <div className="text-xs text-gray-500">{sinavFormatiAdi[r.format]}</div>}
                    </td>
                    <td className="px-3 py-2">{r.gonderenAdi}</td>
                    <td className="px-3 py-2 whitespace-nowrap text-gray-600">{tarihBicimi.format(new Date(r.gonderimTarihi))}</td>
                    <td className="px-3 py-2 text-right whitespace-nowrap">
                      <Link to={raporYolu(r)} className="mr-2 text-vurgu-600 hover:underline">
                        Görüntüle
                      </Link>
                      {kapsam === 'bolum' && (
                        <Button boyut="kucuk" varyant="ikincil" onClick={() => setRevizyon(r)}>
                          Revizyon İste
                        </Button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
      {revizyon && <RevizyonModali rapor={revizyon} kapat={() => setRevizyon(null)} />}
    </div>
  )
}

function RevizyonModali({ rapor, kapat }: { rapor: GonderilenRapor; kapat: () => void }) {
  const [aciklama, setAciklama] = useState('')
  const iste = useRevizyonIste()
  const toast = useToast()
  const gonder = () =>
    iste.mutate(
      { raporId: rapor.id, aciklama },
      {
        onSuccess: () => {
          toast('Revizyon isteği öğretim elemanına iletildi')
          kapat()
        },
      },
    )

  return (
    <Modal
      acik
      kapat={kapat}
      baslik="Revizyon İste"
      altlik={
        <>
          <Button varyant="ikincil" onClick={kapat}>
            Vazgeç
          </Button>
          <Button yukleniyor={iste.isPending} disabled={aciklama.trim().length === 0} onClick={gonder}>
            Revizyon İste
          </Button>
        </>
      }
    >
      <div className="space-y-3 text-sm">
        <p>
          {rapor.dersKodu} {raporAdi(rapor)} öğretim elemanına geri gönderilecek. Düzeltilmesini istediğiniz noktaları yazın.
        </p>
        {iste.isError && <Uyari tur="hata">{iste.error.message}</Uyari>}
        <textarea
          value={aciklama}
          onChange={(e) => setAciklama(e.target.value)}
          maxLength={1000}
          rows={4}
          aria-label="Revizyon açıklaması"
          className="w-full rounded-md border border-gray-300 px-3 py-2 shadow-xs outline-none focus:border-vurgu-500 focus:ring-2 focus:ring-vurgu-100"
        />
      </div>
    </Modal>
  )
}
