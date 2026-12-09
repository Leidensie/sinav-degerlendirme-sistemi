import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'
import { BilgiDugmesi, BilgiKutusu } from '@/components/bilgi/BilgiKutusu'
import { useBilgiKutusu } from '@/components/bilgi/useBilgiKutusu'
import { Breadcrumb } from '@/components/ui/Breadcrumb'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { OnayModali } from '@/components/ui/OnayModali'
import { SayfaYukleniyor } from '@/components/ui/Spinner'
import { Stepper } from '@/components/ui/Stepper'
import { Uyari } from '@/components/ui/Uyari'
import { NotYuklemeAdimi } from '@/features/acik-uclu/NotYuklemeAdimi'
import { SinifListesiAdimi } from '@/features/acik-uclu/SinifListesiAdimi'
import { SoruSayisiAdimi } from '@/features/acik-uclu/SoruSayisiAdimi'
import { CevapAnahtariAdimi } from '@/features/coktan-secmeli/CevapAnahtariAdimi'
import { DosyaYuklemeAdimi } from '@/features/coktan-secmeli/DosyaYuklemeAdimi'
import { EslestirmeAdimi } from '@/features/coktan-secmeli/EslestirmeAdimi'
import { KitapcikEslestirmePaneli } from '@/features/coktan-secmeli/KitapcikEslestirmePaneli'
import { useDers } from '@/features/dersler/api'
import { DersHatasi } from '@/features/dersler/DersSayfasi'
import { analizYolu, sinavFormatiAdi, sinavTuruAdi, yoldanSinavTuru } from '@/features/dersler/etiketler'
import { NotDuzenlemeAdimi } from '@/features/not-duzenleme/NotDuzenlemeAdimi'
import { useDuzenlemeyeAc } from '@/features/ogrenme-ciktilari/api'
import { OgrenmeCiktilariAdimi } from '@/features/ogrenme-ciktilari/OgrenmeCiktilariAdimi'
import type { DersDetay, SinavTuru } from '@/features/dersler/types'
import { ApiHatasi } from '@/lib/api'
import { ACIK_UCLU_ADIMLARI, COKTAN_SECMELI_ADIMLARI, gecerliAdim, HAZIR_ADIM_SAYISI, sihirbazBilgiAnahtari } from './adimlar'
import { useSinav } from './api'
import { SinavSilModali } from './SinavSilModali'
import { SinavTarihiAlani } from './SinavTarihiAlani'

/** /dersler/:dersId/:sinavTuru/sihirbaz?adim=N — sihirbazın durumu sunucudaki taslaktadır, sayfa yenilense de kalınan yerden açılır. */
export function SihirbazSayfasi() {
  const { dersId, sinavTuru } = useParams()
  const tur = yoldanSinavTuru(sinavTuru)
  const ders = useDers(dersId)

  if (ders.isPending) return <SayfaYukleniyor />
  if (ders.isError) return <DersHatasi hata={ders.error} />
  if (!tur) return <DersHatasi hata={new Error('Sınav türü geçersiz.')} />
  return <SihirbazIcerigi ders={ders.data} tur={tur} />
}

function SihirbazIcerigi({ ders, tur }: { ders: DersDetay; tur: SinavTuru }) {
  const sinav = useSinav(ders.id, tur)
  const [arama, setArama] = useSearchParams()
  const navigate = useNavigate()
  const [silAcik, setSilAcik] = useState(false)
  const [acmaOnayi, setAcmaOnayi] = useState(false)
  const duzenlemeyeAc = useDuzenlemeyeAc({ dersId: ders.id, tur })
  const dersYolu = `/dersler/${ders.id}`
  const istenen = arama.get('adim')
  const tamamlanan = sinav.data?.tamamlananAdim
  const istenenAdim = istenen === null ? null : Number(istenen)
  const bilgi = useBilgiKutusu(
    sihirbazBilgiAnahtari(sinav.data?.format === 'AcikUclu', tamamlanan === undefined ? 1 : gecerliAdim(istenenAdim, tamamlanan)),
  )

  // Adım adreste yoksa kalınan yer adrese yazılır; böylece bir adım tamamlanınca sayfa kendiliğinden ilerlemez.
  useEffect(() => {
    if (istenen === null && tamamlanan !== undefined) setArama({ adim: String(gecerliAdim(null, tamamlanan)) }, { replace: true })
  }, [istenen, tamamlanan, setArama])

  const breadcrumb = (
    <Breadcrumb
      ogeler={[
        { etiket: `${ders.kod} – ${ders.ad}`, yol: dersYolu },
        { etiket: sinavTuruAdi[tur], yol: dersYolu },
        { etiket: 'Sınav Girişi' },
      ]}
    />
  )

  if (sinav.isPending) return <SayfaYukleniyor metin="Sınav yükleniyor..." />
  if (sinav.isError) {
    const yok = sinav.error instanceof ApiHatasi && sinav.error.durumKodu === 404
    return (
      <div className="space-y-4">
        {breadcrumb}
        <Uyari tur={yok ? 'bilgi' : 'hata'}>{yok ? `Bu derste ${sinavTuruAdi[tur]} sınavı yok.` : sinav.error.message}</Uyari>
        <Link to={dersYolu} className="text-sm text-gray-600 hover:underline">
          ← Ders sayfasına dön
        </Link>
      </div>
    )
  }

  const s = sinav.data
  const adim = gecerliAdim(istenenAdim, s.tamamlananAdim)
  const git = (n: number) => {
    setArama({ adim: String(n) })
    window.scrollTo({ top: 0 })
  }
  const ref = { dersId: ders.id, tur }
  const tamamlandi = s.durum === 'Tamamlandi'
  const acikUclu = s.format === 'AcikUclu'

  return (
    <div className="space-y-6">
      {breadcrumb}
      <div className="flex flex-wrap items-start gap-3">
        <div>
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="text-xl font-semibold">
              {sinavTuruAdi[tur]} · {sinavFormatiAdi[s.format]}
            </h1>
            <BilgiDugmesi bilgi={bilgi} />
          </div>
          <p className="mt-1 text-sm text-gray-500">
            {ders.kod} – {ders.ad} ·{' '}
            {tamamlandi ? 'Tamamlandı, adımlar salt okunur.' : 'Taslak, her değişiklik sunucuya kaydedilir.'}
          </p>
        </div>
        <Button varyant="ikincil" className="ml-auto text-red-600" onClick={() => setSilAcik(true)}>
          Sınavı Sil
        </Button>
      </div>
      <BilgiKutusu bilgi={bilgi} />

      <>
          {tamamlandi && (
            <Uyari tur="basari">
              <div className="flex flex-wrap items-center gap-3">
                <span className="mr-auto">
                  Sınav girişi tamamlandı. Adımları inceleyebilirsiniz; değiştirmek için sınavı düzenlemeye açın (analiz raporu yeniden
                  "Kaydet ve Analizi Gör" diyene kadar kapanır).
                </span>
                <Link to={analizYolu(ders.id, tur)} className="font-medium underline">
                  Analizi Gör
                </Link>
                <Button boyut="kucuk" varyant="ikincil" onClick={() => setAcmaOnayi(true)}>
                  Düzenlemeye Aç
                </Button>
              </div>
            </Uyari>
          )}
          <Card>
            <Stepper
              adimlar={acikUclu ? ACIK_UCLU_ADIMLARI : COKTAN_SECMELI_ADIMLARI}
              aktif={adim}
              tamamlanan={s.tamamlananAdim}
              izinli={Math.min(s.tamamlananAdim + 1, HAZIR_ADIM_SAYISI)}
              hazir={HAZIR_ADIM_SAYISI}
              sec={git}
            />
          </Card>
          {/* Sınav tarihi hesaplara girmez; tamamlanmış sınavda da düzenlenebilsin diye salt okunur alanın dışında. */}
          {adim === 1 && <SinavTarihiAlani dersId={ders.id} tur={tur} sinavTarihi={s.sinavTarihi} />}
          {/* Tamamlanmış sınavda adımlar salt okunur: fieldset tüm düğme ve alanları devre dışı bırakır. */}
          <fieldset disabled={tamamlandi} className="min-w-0 space-y-6">
            {adim === 1 && (acikUclu ? <SinifListesiAdimi s={ref} ileri={() => git(2)} /> : <DosyaYuklemeAdimi s={ref} ileri={() => git(2)} />)}
            {adim === 2 &&
              (acikUclu ? (
                <SoruSayisiAdimi s={ref} geri={() => git(1)} ileri={() => git(3)} />
              ) : (
                <CevapAnahtariAdimi s={ref} geri={() => git(1)} ileri={() => git(3)} />
              ))}
            {adim === 3 &&
              (acikUclu ? (
                <NotYuklemeAdimi s={ref} geri={() => git(2)} ileri={() => git(4)} />
              ) : (
                <EslestirmeAdimi s={ref} geri={() => git(2)} ileri={() => git(4)} />
              ))}
            {adim === 4 && <NotDuzenlemeAdimi s={ref} geri={() => git(3)} ileri={() => git(5)} />}
            {adim === 5 && (
              <OgrenmeCiktilariAdimi
                s={ref}
                geri={() => git(4)}
                analizeGit={() => navigate(analizYolu(ders.id, tur))}
                ustBolum={(v) => !acikUclu && v.kitapcikEslemesiGerekli && <KitapcikEslestirmePaneli s={ref} v={v} />}
              />
            )}
          </fieldset>
      </>

      <OnayModali
        acik={acmaOnayi}
        baslik="Sınav düzenlemeye açılsın mı?"
        onayMetni="Düzenlemeye Aç"
        tehlikeli={false}
        kapat={() => setAcmaOnayi(false)}
        yukleniyor={duzenlemeyeAc.isPending}
        hata={duzenlemeyeAc.isError ? duzenlemeyeAc.error.message : null}
        onayla={() => duzenlemeyeAc.mutate(undefined, { onSuccess: () => setAcmaOnayi(false) })}
      >
        <p>Sınav yeniden taslağa döner; girilmiş tüm veriler korunur.</p>
        <p>Analiz raporu, 5. adımda yeniden "Kaydet ve Analizi Gör"e basana kadar kapalı olur. O anki analiz eşikleri yeniden kopyalanır.</p>
      </OnayModali>

      <SinavSilModali
        dersId={ders.id}
        tur={tur}
        acik={silAcik}
        kapat={() => setSilAcik(false)}
        silindi={() => navigate(dersYolu, { replace: true })}
      />
    </div>
  )
}
