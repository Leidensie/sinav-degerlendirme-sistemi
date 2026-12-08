import { useState, type ReactNode } from 'react'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import type { SinavTuru } from '@/features/dersler/types'
import { SihirbazAltligi } from '@/features/sinav-sihirbazi/SihirbazAltligi'
import { useEslestirme, useEslestirmeIslemi, type EslestirmeIslemi } from './api'
import {
  aramayaUyar,
  bekleyenEslesmeler,
  durumEtiketi,
  haneParcalari,
  herkesEslesti,
  listeDurumu,
  okunamayanHaneGoster,
  oneriTuruEtiketi,
  optikDurumu,
  type KayitDurumu,
} from './eslestirmeYardimcilari'
import type { Eslestirme, EslestirmeListe, EslestirmeOptik } from './types'

type Props = { s: { dersId: string; tur: SinavTuru }; geri: () => void; ileri: () => void }

const durumRenkleri: Record<KayitDurumu, { serit: string; nokta: string; rozet: string }> = {
  eslesti: { serit: 'border-l-green-500', nokta: 'bg-green-500', rozet: 'bg-green-100 text-green-800' },
  oneri: { serit: 'border-l-vurgu-500', nokta: 'bg-vurgu-500', rozet: 'bg-vurgu-100 text-gray-800' },
  eslesmedi: { serit: 'border-l-red-500', nokta: 'bg-red-500', rozet: 'bg-red-100 text-red-700' },
  gozArdi: { serit: 'border-l-gray-300', nokta: 'bg-gray-300', rozet: 'bg-gray-100 text-gray-500' },
}

/**
 * Adım 3 (GEREKSINIMLER §7.3). Her işlem taslağa hemen yazılır; İleri sınav öğrencilerini oluşturur.
 * 4. adımda girilen ek notlar ve elle düzeltmeler öğrenci numarasına bağlıdır; bu adım yeniden kaydedilse de korunur.
 */
export function EslestirmeAdimi({ s, geri, ileri }: Props) {
  const eslestirme = useEslestirme(s)
  const islem = useEslestirmeIslemi(s)
  const toast = useToast()
  const [optikSecili, setOptikSecili] = useState<Set<string>>(new Set())
  const [listeSecili, setListeSecili] = useState<Set<string>>(new Set())
  const [sifirlaAcik, setSifirlaAcik] = useState(false)
  const [hata, setHata] = useState<string | null>(null)

  if (eslestirme.isPending) return <SayfaYukleniyor metin="Eşleştirme yükleniyor..." />
  if (eslestirme.isError) return <Uyari tur="hata">{eslestirme.error.message}</Uyari>
  const e = eslestirme.data

  const calistir = (i: EslestirmeIslemi, basari?: string, sonra?: () => void) => {
    setHata(null)
    islem.mutate(i, {
      onSuccess: () => {
        setOptikSecili(new Set())
        setListeSecili(new Set())
        if (basari) toast(basari)
        sonra?.()
      },
      onError: (h) => setHata(h.message),
    })
  }

  const optikById = new Map(e.optik.map((o) => [o.id, o]))
  const listeById = new Map(e.liste.map((l) => [l.id, l]))
  const oneriOptik = new Set(e.oneriler.map((o) => o.optikId))
  const oneriListe = new Set(e.oneriler.map((o) => o.listeId))
  const seciliOptik = [...optikSecili].map((id) => optikById.get(id)).filter((o): o is EslestirmeOptik => !!o)
  const seciliListe = [...listeSecili].map((id) => listeById.get(id)).filter((l): l is EslestirmeListe => !!l)
  const eslestirilebilir = seciliOptik.length === 1 && seciliListe.length === 1
  const gozArdiEdilebilir = seciliOptik.length + seciliListe.length > 0
  const kitapcikSecilecek = e.optik.filter((o) => o.kitapcikSecilmeli && !o.gozArdi)
  const bekleyen = bekleyenEslesmeler(e)

  return (
    <div className="space-y-4">
      {e.tamamlandi && (
        <Uyari tur="basari">
          Eşleştirme kaydedildi: {e.sayilar.eslesen} öğrenci sınava girdi, {e.sayilar.listeEslesmemis} öğrenci girmedi olarak kaydedildi.
        </Uyari>
      )}

      {herkesEslesti(e) ? (
        <Card className="border-green-200 bg-green-50 text-center">
          <p className="text-3xl">✓</p>
          <p className="mt-2 text-lg font-semibold text-green-800">Optik verilerinize göre sınava herkes katılmış ve bilgilerini doğru girmiş</p>
          <p className="mt-1 text-sm text-green-700">{e.sayilar.eslesen} öğrencinin tamamı eşleşti.</p>
        </Card>
      ) : (
        <Ozet e={e} />
      )}

      {e.hataliSatirlar.length > 0 && (
        <Uyari tur="uyari">
          <p className="font-medium">
            Optik dosyasında okunamayan {e.hataliSatirlar.length} satır var. Bu satırlardaki öğrenciler sınava girmemiş görünebilir:
          </p>
          <ul className="mt-1 space-y-0.5">
            {e.hataliSatirlar.map((h) => (
              <li key={h.satirNo}>
                <span className="font-mono text-xs font-semibold">Satır {h.satirNo}:</span> {[h.ogrenciNo, h.adSoyad].filter(Boolean).join(' ') || 'numara okunamadı'} — {h.mesaj}
              </li>
            ))}
          </ul>
        </Uyari>
      )}

      {hata && <Uyari tur="hata">{hata}</Uyari>}

      {e.oneriler.length > 0 && (
        <Card className="space-y-3">
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="font-semibold">Eşleştirme Önerileri ({e.oneriler.length})</h2>
            <span className="text-xs text-gray-500">
              Tek hanesi farklı numaralar ve numarası boş ya da tutmayan kayıtlarda ad benzerliği; onaylamadan eşleşmez.
            </span>
            <Button
              varyant="ikincil"
              boyut="kucuk"
              className="ml-auto"
              disabled={islem.isPending}
              onClick={() =>
                calistir(
                  { tur: 'eslestir', kaynak: 'Oneri', ciftler: e.oneriler.map((o) => ({ optikId: o.optikId, listeId: o.listeId })) },
                  `${e.oneriler.length} öneri onaylandı`,
                )
              }
            >
              Tümünü Onayla
            </Button>
          </div>
          <ul className="divide-y divide-gray-100">
            {e.oneriler.map((o) => {
              const op = optikById.get(o.optikId)!
              const li = listeById.get(o.listeId)!
              return (
                <li key={o.optikId} className="flex flex-wrap items-center gap-3 py-2 text-sm">
                  <span className="rounded bg-vurgu-100 px-1.5 py-0.5 text-xs text-gray-700">{oneriTuruEtiketi[o.tur]}</span>
                  <span>
                    <Numara no={op.ogrenciNo} hane={o.farkliHane} /> {op.adSoyad} <span className="text-xs text-gray-400">(optik {op.satirNo}. satır)</span>
                  </span>
                  <span className="text-gray-400">↔</span>
                  <span>
                    <Numara no={li.ogrenciNo} hane={o.farkliHane} /> {li.adSoyad}
                  </span>
                  <Button
                    boyut="kucuk"
                    className="ml-auto"
                    disabled={islem.isPending}
                    onClick={() => calistir({ tur: 'eslestir', kaynak: 'Oneri', ciftler: [{ optikId: o.optikId, listeId: o.listeId }] }, 'Öneri onaylandı')}
                  >
                    Onayla
                  </Button>
                </li>
              )
            })}
          </ul>
        </Card>
      )}

      {kitapcikSecilecek.length > 0 && (
        <Card className="space-y-2">
          <h2 className="font-semibold">Kitapçığı Belirsiz Kayıtlar ({kitapcikSecilecek.length})</h2>
          <p className="text-sm text-gray-600">
            Bu kayıtların kitapçık alanı boş ya da tanımlı kitapçıklardan ({e.kitapciklar.join(', ')}) biri değil. Eşleşen her kayıt için kitapçığı seçin.
          </p>
          <ul className="divide-y divide-gray-100">
            {kitapcikSecilecek.map((o) => (
              <li key={o.id} className="flex flex-wrap items-center gap-3 py-1.5 text-sm">
                <span className="w-16 text-gray-500">{o.satirNo}. satır</span>
                <span className="font-mono">{o.ogrenciNo}</span>
                <span>{o.adSoyad}</span>
                <span className="text-xs text-gray-500">optikte: {o.kitapcik ?? 'boş'}</span>
                <select
                  value={o.seciliKitapcik ?? ''}
                  disabled={islem.isPending}
                  onChange={(ev) => calistir({ tur: 'kitapcik', optikId: o.id, kitapcik: ev.target.value || null })}
                  aria-label={`${o.satirNo}. satırın kitapçığı`}
                  className={`ml-auto rounded-md border px-2 py-1 text-sm ${o.etkinKitapcik ? 'border-gray-300' : 'border-red-400'}`}
                >
                  <option value="">Seçin</option>
                  {e.kitapciklar.map((k) => (
                    <option key={k} value={k}>
                      {k} kitapçığı
                    </option>
                  ))}
                </select>
              </li>
            ))}
          </ul>
        </Card>
      )}

      <Card className="space-y-3">
        <div className="flex flex-wrap items-center gap-2">
          <Button
            disabled={!eslestirilebilir || islem.isPending}
            title={eslestirilebilir ? undefined : 'Her iki listeden birer kayıt seçin.'}
            onClick={() =>
              calistir({ tur: 'eslestir', kaynak: 'Elle', ciftler: [{ optikId: seciliOptik[0].id, listeId: seciliListe[0].id }] }, 'Kayıtlar eşleştirildi')
            }
          >
            Seçili Kayıtları Eşleştir
          </Button>
          <Button
            varyant="ikincil"
            disabled={!gozArdiEdilebilir || islem.isPending}
            onClick={() =>
              calistir(
                { tur: 'goz-ardi', gozArdi: true, optikIdleri: [...optikSecili], listeIdleri: [...listeSecili] },
                `${optikSecili.size + listeSecili.size} kayıt göz ardı edildi`,
              )
            }
          >
            Seçilenleri Göz Ardı Et
          </Button>
          <RenkKodlari />
        </div>
        <div className="grid gap-4 lg:grid-cols-2">
          <KayitListesi
            baslik="Optik Verisi"
            kayitlar={e.optik}
            durum={(o) => optikDurumu(o, oneriOptik)}
            secili={optikSecili}
            setSecili={setOptikSecili}
            satir={(o) => (
              <>
                <span className="w-10 shrink-0 text-xs text-gray-400">{o.satirNo}.</span>
                <span className={`w-24 shrink-0 font-mono ${o.numaraBos ? 'italic text-gray-500' : ''}`}>{okunamayanHaneGoster(o.ogrenciNo)}</span>
                <span className="min-w-0 flex-1 truncate">{o.adSoyad || '—'}</span>
                <span className="w-6 shrink-0 text-center text-xs text-gray-500" title="Kitapçık">
                  {o.etkinKitapcik ?? '?'}
                </span>
              </>
            )}
            eslesenAdi={(o) => {
              const l = o.eslesenListeId ? listeById.get(o.eslesenListeId) : undefined
              return l ? `${l.ogrenciNo} ${l.adSoyad}` : null
            }}
            geriAl={(o) =>
              o.gozArdi
                ? calistir({ tur: 'goz-ardi', gozArdi: false, optikIdleri: [o.id], listeIdleri: [] })
                : calistir({ tur: 'coz', optikId: o.id }, 'Eşleşme geri alındı')
            }
            islemde={islem.isPending}
          />
          <KayitListesi
            baslik="Sınıf Listesi"
            kayitlar={e.liste}
            durum={(l) => listeDurumu(l, oneriListe)}
            secili={listeSecili}
            setSecili={setListeSecili}
            satir={(l) => (
              <>
                <span className="w-24 shrink-0 font-mono">{l.ogrenciNo}</span>
                <span className="min-w-0 flex-1 truncate">{l.adSoyad || '—'}</span>
                {l.hataliOptikSatirNo !== null && (
                  <span className="shrink-0 text-xs font-medium text-vurgu-600" title={`Optik dosyasının ${l.hataliOptikSatirNo}. satırı okunamadı; bu öğrenci o satırda olabilir.`}>
                    ⚠ {l.hataliOptikSatirNo}. satır hatalı
                  </span>
                )}
              </>
            )}
            eslesenAdi={(l) => {
              const o = l.eslesenOptikId ? optikById.get(l.eslesenOptikId) : undefined
              return o ? `optik ${o.satirNo}. satır` : null
            }}
            geriAl={(l) =>
              l.gozArdi
                ? calistir({ tur: 'goz-ardi', gozArdi: false, optikIdleri: [], listeIdleri: [l.id] })
                : l.eslesenOptikId && calistir({ tur: 'coz', optikId: l.eslesenOptikId }, 'Eşleşme geri alındı')
            }
            islemde={islem.isPending}
          />
        </div>
      </Card>

      <Card className="space-y-2">
        <h2 className="font-semibold">Bekleyen Eşleştirmeler ({bekleyen.length})</h2>
        {bekleyen.length === 0 ? (
          <p className="text-sm text-gray-500">Elle ya da öneriyle yapılan eşleştirme yok. Numarası birebir tutan kayıtlar otomatik eşleşti.</p>
        ) : (
          <ul className="divide-y divide-gray-100">
            {bekleyen.map(({ optik, liste }) => (
              <li key={optik.id} className="flex flex-wrap items-center gap-3 py-1.5 text-sm">
                <span>
                  <span className="font-mono">{okunamayanHaneGoster(optik.ogrenciNo)}</span> {optik.adSoyad} <span className="text-xs text-gray-400">({optik.satirNo}. satır)</span>
                </span>
                <span className="text-gray-400">→</span>
                <span>
                  <span className="font-mono">{liste.ogrenciNo}</span> {liste.adSoyad}
                </span>
                <span className="rounded bg-gray-100 px-1.5 py-0.5 text-xs text-gray-600">
                  {optik.eslesmeKaynagi === 'Elle' ? 'Elle' : optik.eslesmeKaynagi === 'Oneri' ? 'Öneri' : 'Otomatik'}
                </span>
                {optik.adUyumsuz && <span className="text-xs font-medium text-red-600">Adlar farklı görünüyor, kontrol edin</span>}
                <Button
                  varyant="hayalet"
                  boyut="kucuk"
                  className="ml-auto"
                  disabled={islem.isPending}
                  onClick={() => calistir({ tur: 'coz', optikId: optik.id }, 'Eşleşme geri alındı')}
                >
                  Geri Al
                </Button>
              </li>
            ))}
          </ul>
        )}
        {e.sayilar.listeEslesmemis > 0 && (
          <p className="text-sm text-gray-600">
            İleri dediğinizde eşleşmemiş {e.sayilar.listeEslesmemis} öğrenci <strong>sınava girmedi</strong> olarak kaydedilir ve istatistiklere katılmaz.
          </p>
        )}
      </Card>

      {!e.tamamlandi && e.tamamlanmaHatalari.length > 0 && (
        <Uyari tur="bilgi">
          <ul className="list-disc space-y-0.5 pl-4">
            {e.tamamlanmaHatalari.map((h) => (
              <li key={h}>{h}</li>
            ))}
          </ul>
        </Uyari>
      )}

      <SihirbazAltligi
        geri={geri}
        sifirla={() => setSifirlaAcik(true)}
        ileri={
          e.tamamlandi
            ? { tikla: ileri }
            : {
                etiket: 'Eşleştirmeyi Kaydet',
                tikla: () => calistir({ tur: 'tamamla' }, 'Eşleştirme kaydedildi', ileri),
                yukleniyor: islem.isPending && islem.variables?.tur === 'tamamla',
                pasif: e.tamamlanmaHatalari.length > 0,
                pasifNedeni: 'Her optik kaydı eşleştirilmeli ya da göz ardı edilmeli.',
              }
        }
      />

      <OnayModali
        acik={sifirlaAcik}
        baslik="Eşleştirmeyi Sıfırla"
        onayMetni="Sıfırla"
        yukleniyor={islem.isPending}
        kapat={() => setSifirlaAcik(false)}
        onayla={() => calistir({ tur: 'sifirla' }, 'Eşleştirme sıfırlandı', () => setSifirlaAcik(false))}
      >
        <p>Elle ve öneriyle yapılan eşleştirmeler, göz ardı etmeler ve kitapçık seçimleri silinir; numarası birebir tutanlar yeniden eşleşir.</p>
      </OnayModali>
    </div>
  )
}

function Ozet({ e }: { e: Eslestirme }) {
  const s = e.sayilar
  const kutu = (etiket: string, deger: number, renk = '') => (
    <div className="rounded-md bg-gray-50 px-3 py-2">
      <p className="text-xs text-gray-500">{etiket}</p>
      <p className={`text-lg font-semibold ${renk}`}>{deger}</p>
    </div>
  )
  return (
    <Card className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
      {kutu('Optik kaydı', s.optikToplam)}
      {kutu('Sınıf listesi', s.listeToplam)}
      {kutu('Eşleşen', s.eslesen, 'text-green-700')}
      {kutu('Öneri', s.oneri, s.oneri > 0 ? 'text-vurgu-600' : '')}
      {kutu('Eşleşmemiş optik', s.optikEslesmemis, s.optikEslesmemis > 0 ? 'text-red-600' : '')}
      {kutu('Girmedi sayılacak', s.listeEslesmemis)}
    </Card>
  )
}

type KayitListesiProps<T extends { id: string; ogrenciNo: string; adSoyad: string; gozArdi: boolean }> = {
  baslik: string
  kayitlar: T[]
  durum: (k: T) => KayitDurumu
  secili: Set<string>
  setSecili: (s: Set<string>) => void
  satir: (k: T) => ReactNode
  eslesenAdi: (k: T) => string | null
  geriAl: (k: T) => void
  islemde: boolean
}

/** Bir taraftaki kayıtlar: arama, "yalnız eşleşmemişler" süzgeci, çoklu seçim (yalnızca eşleşmemiş kayıtlar seçilebilir). */
function KayitListesi<T extends { id: string; ogrenciNo: string; adSoyad: string; gozArdi: boolean }>(props: KayitListesiProps<T>) {
  const { baslik, kayitlar, durum, secili, setSecili, satir, eslesenAdi, geriAl, islemde } = props
  const [arama, setArama] = useState('')
  const [yalnizAcikta, setYalnizAcikta] = useState(true)
  const eslesmemis = kayitlar.filter((k) => ['eslesmedi', 'oneri'].includes(durum(k))).length
  const gorunen = kayitlar.filter((k) => aramayaUyar(k, arama) && (!yalnizAcikta || durum(k) !== 'eslesti'))
  const sec = (id: string) => {
    const yeni = new Set(secili)
    if (yeni.has(id)) yeni.delete(id)
    else yeni.add(id)
    setSecili(yeni)
  }

  return (
    <div className="flex min-w-0 flex-col rounded-md border border-gray-200">
      <div className="space-y-2 border-b border-gray-200 bg-gray-50 px-3 py-2">
        <h3 className="text-sm font-semibold">
          {baslik} <span className="font-normal text-gray-500">({eslesmemis} eşleşmemiş)</span>
        </h3>
        <div className="flex flex-wrap items-center gap-2">
          <input
            type="search"
            value={arama}
            onChange={(e) => setArama(e.target.value)}
            placeholder="Numara ya da ad ile ara"
            className="min-w-0 flex-1 rounded-md border border-gray-300 px-2 py-1 text-sm"
          />
          <label className="flex items-center gap-1 text-xs text-gray-600">
            <input type="checkbox" checked={yalnizAcikta} onChange={(e) => setYalnizAcikta(e.target.checked)} />
            Eşleşenleri gizle
          </label>
        </div>
      </div>
      <ul className="max-h-96 divide-y divide-gray-100 overflow-auto">
        {gorunen.length === 0 && <li className="px-3 py-4 text-center text-sm text-gray-500">Gösterilecek kayıt yok.</li>}
        {gorunen.map((k) => {
          const d = durum(k)
          const secilebilir = d === 'eslesmedi' || d === 'oneri'
          const eslesen = eslesenAdi(k)
          return (
            <li key={k.id} className={`flex items-center gap-2 border-l-4 px-2 py-1.5 text-sm ${durumRenkleri[d].serit} ${secili.has(k.id) ? 'bg-vurgu-50' : ''}`}>
              <input
                type="checkbox"
                disabled={!secilebilir}
                checked={secili.has(k.id)}
                onChange={() => sec(k.id)}
                aria-label={`${k.ogrenciNo} seç`}
              />
              <button type="button" disabled={!secilebilir} onClick={() => sec(k.id)} className="flex min-w-0 flex-1 items-center gap-2 text-left disabled:cursor-default">
                {satir(k)}
              </button>
              {eslesen && <span className="hidden max-w-36 truncate text-xs text-gray-500 xl:inline">→ {eslesen}</span>}
              <span className={`shrink-0 rounded px-1.5 py-0.5 text-[11px] ${durumRenkleri[d].rozet}`}>{durumEtiketi[d]}</span>
              {(d === 'eslesti' || d === 'gozArdi') && (
                <Button varyant="hayalet" boyut="kucuk" disabled={islemde} onClick={() => geriAl(k)}>
                  Geri Al
                </Button>
              )}
            </li>
          )
        })}
      </ul>
    </div>
  )
}

function Numara({ no, hane }: { no: string; hane: number | null }) {
  if (hane === null) return <span className="font-mono">{okunamayanHaneGoster(no)}</span>
  const [once, fark, sonra] = haneParcalari(no, hane)
  return (
    <span className="font-mono">
      {once}
      <mark className="rounded bg-vurgu-100 px-0.5 font-bold">{fark}</mark>
      {sonra}
    </span>
  )
}

function RenkKodlari() {
  return (
    <details className="ml-auto text-xs">
      <summary className="cursor-pointer text-gray-600">Renk Kodları</summary>
      <ul className="mt-1 space-y-1">
        {(Object.keys(durumEtiketi) as KayitDurumu[]).map((d) => (
          <li key={d} className="flex items-center gap-2">
            <span className={`inline-block h-3 w-1 rounded ${durumRenkleri[d].nokta}`} />
            <span className={`rounded px-1.5 py-0.5 ${durumRenkleri[d].rozet}`}>{durumEtiketi[d]}</span>
          </li>
        ))}
      </ul>
    </details>
  )
}
