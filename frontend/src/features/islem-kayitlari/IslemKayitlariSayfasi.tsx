import { useState } from 'react'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { IndirDugmesi } from '@/components/ui/IndirDugmesi'
import { Spinner } from '@/components/ui/Spinner'
import { Uyari } from '@/components/ui/Uyari'
import { BOS_SUZGEC, ISLEM_TURLERI, islemKayitlariIndir, useIslemKayitlari, type IslemKapsami, type IslemKaydi, type IslemSuzgeci } from './api'

const tarihBicimi = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'short', timeStyle: 'medium' })

const ALT_BASLIK: Record<IslemKapsami, string> = {
  Fakulte: 'Fakültedeki tüm kullanıcıların işlemleri',
  Bolum: 'Bölümünüzdeki kullanıcıların ve derslerin işlemleri',
  Kendi: 'Sizin ve derslerinizdeki yardımcılarınızın işlemleri',
}

const alan =
  'rounded-md border border-gray-300 bg-white px-2 py-1.5 text-sm shadow-xs outline-none focus:border-vurgu-500 focus:ring-2 focus:ring-vurgu-100'

/** İşlem kayıtları (GEREKSINIMLER-v2 §3). Kapsamı sunucu rolle denetler; bu sayfa yalnız hangi kapsamın isteneceğini bilir. */
export function IslemKayitlariSayfasi({ kapsam }: { kapsam: IslemKapsami }) {
  const [suzgec, setSuzgec] = useState<IslemSuzgeci>(BOS_SUZGEC)
  const kayitlar = useIslemKayitlari(kapsam, suzgec)
  const bilgi = useBilgiKutusu('islemKayitlari')
  const [acikAyrinti, setAcikAyrinti] = useState<string | null>(null)

  const degistir = <K extends keyof IslemSuzgeci>(k: K, v: IslemSuzgeci[K]) => setSuzgec((s) => ({ ...s, [k]: v }))
  const veri = kayitlar.data

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end gap-3">
        <div className="mr-auto">
          <div className="flex items-center gap-3">
            <h1 className="text-xl font-semibold">İşlem Kayıtları</h1>
            <BilgiDugmesi bilgi={bilgi} />
          </div>
          <p className="text-sm text-gray-500">{ALT_BASLIK[kapsam]}</p>
        </div>
        <IndirDugmesi varyant="ikincil" indir={() => islemKayitlariIndir(kapsam, suzgec)}>
          Excel İndir
        </IndirDugmesi>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <Card className="flex flex-wrap items-end gap-3 text-sm">
        <label className="flex flex-col gap-1">
          <span className="text-xs font-medium text-gray-600">Başlangıç</span>
          <input type="date" value={suzgec.baslangic} onChange={(e) => degistir('baslangic', e.target.value)} className={alan} />
        </label>
        <label className="flex flex-col gap-1">
          <span className="text-xs font-medium text-gray-600">Bitiş</span>
          <input type="date" value={suzgec.bitis} onChange={(e) => degistir('bitis', e.target.value)} className={alan} />
        </label>
        <label className="flex flex-col gap-1">
          <span className="text-xs font-medium text-gray-600">Kullanıcı</span>
          <select value={suzgec.kullaniciId} onChange={(e) => degistir('kullaniciId', e.target.value)} className={alan}>
            <option value="">Tümü</option>
            {veri?.kullanicilar.map((k) => (
              <option key={k.id} value={k.id}>
                {k.ad}
              </option>
            ))}
          </select>
        </label>
        <label className="flex flex-col gap-1">
          <span className="text-xs font-medium text-gray-600">İşlem türü</span>
          <select value={suzgec.tur} onChange={(e) => degistir('tur', e.target.value as IslemSuzgeci['tur'])} className={alan}>
            <option value="">Tümü</option>
            {ISLEM_TURLERI.map(([d, e]) => (
              <option key={d} value={d}>
                {e}
              </option>
            ))}
          </select>
        </label>
        <label className="flex flex-col gap-1">
          <span className="text-xs font-medium text-gray-600">Ders</span>
          <select value={suzgec.dersId} onChange={(e) => degistir('dersId', e.target.value)} className={`${alan} max-w-64`}>
            <option value="">Tümü</option>
            {veri?.dersler.map((d) => (
              <option key={d.id} value={d.id}>
                {d.ad}
              </option>
            ))}
          </select>
        </label>
        <Button varyant="hayalet" boyut="kucuk" onClick={() => setSuzgec(BOS_SUZGEC)} disabled={Object.values(suzgec).every((v) => !v)}>
          Filtreleri Temizle
        </Button>
      </Card>

      <Card dolgusuz>
        {kayitlar.isPending ? (
          <div className="flex justify-center py-8 text-vurgu-500">
            <Spinner />
          </div>
        ) : kayitlar.isError ? (
          <div className="p-4">
            <Uyari tur="hata">{kayitlar.error.message}</Uyari>
          </div>
        ) : kayitlar.data.kayitlar.length === 0 ? (
          <p className="p-8 text-center text-sm text-gray-500">Filtreye uyan işlem kaydı yok.</p>
        ) : (
          <>
            {kayitlar.data.sinirda && (
              <div className="p-3">
                <Uyari tur="bilgi">En yeni {kayitlar.data.kayitlar.length} kayıt gösteriliyor. Daha eskileri için tarih aralığını daraltın ya da Excel indirin.</Uyari>
              </div>
            )}
            <div className="overflow-x-auto">
              <table className="min-w-full text-sm">
                <thead className="bg-gray-50 text-left text-xs font-medium text-gray-500 uppercase">
                  <tr>
                    <th className="px-3 py-2">Tarih</th>
                    <th className="px-3 py-2">Kullanıcı</th>
                    <th className="px-3 py-2">İşlem</th>
                    <th className="px-3 py-2">Ders</th>
                    <th className="px-3 py-2">Açıklama</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-100">
                  {kayitlar.data.kayitlar.map((k) => (
                    <KayitSatiri key={k.id} k={k} acik={acikAyrinti === k.id} degistir={() => setAcikAyrinti((a) => (a === k.id ? null : k.id))} />
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </Card>
    </div>
  )
}

function KayitSatiri({ k, acik, degistir }: { k: IslemKaydi; acik: boolean; degistir: () => void }) {
  return (
    <>
      <tr className="align-top">
        <td className="px-3 py-2 whitespace-nowrap tabular-nums text-gray-600">{tarihBicimi.format(new Date(k.tarih))}</td>
        <td className="px-3 py-2">
          <div className="font-medium">{k.kullaniciAdi || '–'}</div>
          <div className="text-xs text-gray-500">{k.rol}</div>
        </td>
        <td className="px-3 py-2 whitespace-nowrap">{k.turAdi}</td>
        <td className="px-3 py-2">
          {k.dersEtiketi ?? '–'}
          {k.sinav && <div className="text-xs text-gray-500">{k.sinav}</div>}
        </td>
        <td className="px-3 py-2">
          {k.aciklama}
          {k.ayrinti && (
            <button type="button" onClick={degistir} className="ml-2 text-xs text-vurgu-600 hover:underline print:hidden" aria-expanded={acik}>
              {acik ? 'Ayrıntıyı gizle' : 'Ayrıntı'}
            </button>
          )}
        </td>
      </tr>
      {acik && k.ayrinti && (
        <tr>
          <td colSpan={5} className="bg-gray-50 px-3 py-2">
            <pre className="max-h-64 overflow-auto text-xs whitespace-pre-wrap break-all text-gray-700">{bicimliJson(k.ayrinti)}</pre>
          </td>
        </tr>
      )}
    </>
  )
}

function bicimliJson(metin: string): string {
  try {
    return JSON.stringify(JSON.parse(metin), null, 2)
  } catch {
    return metin
  }
}
