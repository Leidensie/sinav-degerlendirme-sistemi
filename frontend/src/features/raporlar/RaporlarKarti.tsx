import { useState } from 'react'
import { Link } from 'react-router'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import type { DersDetay } from '@/features/dersler/types'
import { raporAdi, raporDurumuAdi, raporYolu, useDersRaporlari, useRaporGonder, type RaporDurumu, type RaporDurumuBilgisi } from './api'

const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })

const ROZET: Record<RaporDurumu, string> = {
  Taslak: 'bg-gray-100 text-gray-700',
  Gonderildi: 'bg-green-100 text-green-800',
  RevizyonIstendi: 'bg-amber-100 text-amber-800',
}

export function RaporDurumuRozeti({ durum }: { durum: RaporDurumu }) {
  return <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${ROZET[durum]}`}>{raporDurumuAdi[durum]}</span>
}

/**
 * Raporların bölüm başkanlığına gönderilmesi (GEREKSINIMLER-v2 §4). Yalnız eğitmen gönderir; yardımcı durumu görür.
 * Gönderilmiş raporun dayandığı sınav değişirse rapor kendiliğinden Taslak'a döner.
 */
export function RaporlarKarti({ ders }: { ders: DersDetay }) {
  const raporlar = useDersRaporlari(ders.id)
  const gonder = useRaporGonder(ders.id)
  const toast = useToast()
  const [secili, setSecili] = useState<RaporDurumuBilgisi | null>(null)
  const [gecmisAcik, setGecmisAcik] = useState<string | null>(null)
  const egitmen = ders.rolum === 'Egitmen' && ders.donemDurumu !== 'Arsiv'

  return (
    <Card>
      <h2 className="text-lg font-semibold">Raporlar</h2>
      <p className="mt-1 text-sm text-gray-500">
        Tamamlanan sınavın analizi ve dönem değerlendirmesi bölüm başkanlığına gönderilir. Gönderdikten sonra sınavda değişiklik
        yapılırsa rapor taslağa döner ve yeniden gönderilmesi gerekir.
        {ders.rolum === 'Yardimci' && ' Raporu yalnız dersin öğretim elemanı gönderebilir.'}
      </p>
      <div className="mt-4 text-sm">
        {raporlar.isError && <Uyari tur="hata">{raporlar.error.message}</Uyari>}
        {raporlar.data && (
          <ul className="divide-y divide-gray-100 rounded-md border border-gray-200">
            {raporlar.data.map((r) => {
              const anahtar = `${r.tur}-${r.sinavTuru ?? ''}`
              return (
                <li key={anahtar} className="space-y-2 px-3 py-2">
                  <div className="flex flex-wrap items-center gap-3">
                    <Link to={raporYolu({ ...r, dersId: ders.id })} className="font-medium hover:underline">
                      {raporAdi(r)}
                    </Link>
                    <RaporDurumuRozeti durum={r.durum} />
                    {r.durum === 'Gonderildi' && r.gonderimTarihi && (
                      <span className="text-xs text-gray-500">{tarihBicimi.format(new Date(r.gonderimTarihi))}</span>
                    )}
                    <span className="ml-auto flex items-center gap-2">
                      {r.gecmis.length > 0 && (
                        <Button boyut="kucuk" varyant="hayalet" onClick={() => setGecmisAcik((a) => (a === anahtar ? null : anahtar))}>
                          {gecmisAcik === anahtar ? 'Geçmişi gizle' : 'Geçmiş'}
                        </Button>
                      )}
                      {egitmen && r.durum !== 'Gonderildi' && (
                        <Button
                          boyut="kucuk"
                          disabled={r.gonderilemezNedeni !== null}
                          title={r.gonderilemezNedeni ?? undefined}
                          onClick={() => setSecili(r)}
                        >
                          Bölüme Gönder
                        </Button>
                      )}
                    </span>
                  </div>
                  {r.revizyonAciklamasi && r.durum !== 'Gonderildi' && (
                    <Uyari tur="uyari">
                      <span className="font-medium">Revizyon istendi:</span> {r.revizyonAciklamasi}
                    </Uyari>
                  )}
                  {egitmen && r.durum !== 'Gonderildi' && r.gonderilemezNedeni && <p className="text-xs text-gray-500">{r.gonderilemezNedeni}</p>}
                  {gecmisAcik === anahtar && (
                    <ol className="space-y-1 border-l-2 border-gray-200 pl-3 text-xs text-gray-600">
                      {r.gecmis.map((g, i) => (
                        <li key={i}>
                          {tarihBicimi.format(new Date(g.tarih))} · {g.kullaniciAdi} · <strong>{raporDurumuAdi[g.durum]}</strong>
                          {g.aciklama && ` – ${g.aciklama}`}
                        </li>
                      ))}
                    </ol>
                  )}
                </li>
              )
            })}
          </ul>
        )}
      </div>
      <OnayModali
        acik={secili !== null}
        baslik="Raporu Gönder"
        onayMetni="Gönder"
        tehlikeli={false}
        yukleniyor={gonder.isPending}
        hata={gonder.isError ? gonder.error.message : null}
        kapat={() => {
          gonder.reset()
          setSecili(null)
        }}
        onayla={() =>
          secili &&
          gonder.mutate(
            { tur: secili.tur, sinavTuru: secili.sinavTuru },
            {
              onSuccess: () => {
                toast('Rapor bölüm başkanlığına gönderildi')
                setSecili(null)
              },
            },
          )
        }
      >
        {secili && `${ders.kod} ${raporAdi(secili)} bölüm başkanlığına gönderilecek. Bölüm başkanı raporu görebilecek ve gerekirse revizyon isteyebilecek.`}
      </OnayModali>
    </Card>
  )
}
