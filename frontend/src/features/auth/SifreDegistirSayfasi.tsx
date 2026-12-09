import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { useToast } from '@/components/ui/toast/useToast'
import { Uyari } from '@/components/ui/Uyari'
import { useSifreDegistir } from './api'
import { GirisCercevesi } from './GirisCercevesi'
import { SIFRE_EN_AZ, sifreDegistirSemasi, type SifreDegistirFormu } from './semalar'
import { useOturum } from './useOturum'
import { anaSayfaYolu } from './yonlendirme'

export function SifreDegistirSayfasi() {
  const { kullanici, oturumAc, cikisYap } = useOturum()
  const degistir = useSifreDegistir()
  const navigate = useNavigate()
  const toast = useToast()
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<SifreDegistirFormu>({ resolver: zodResolver(sifreDegistirSemasi) })

  const zorunlu = kullanici?.mustChangePassword ?? false

  const gonder = handleSubmit(({ mevcutSifre, yeniSifre }) =>
    degistir.mutate(
      { mevcutSifre, yeniSifre },
      {
        onSuccess: (yanit) => {
          oturumAc(yanit)
          toast('Şifreniz değiştirildi')
          navigate(anaSayfaYolu(yanit.kullanici), { replace: true })
        },
      },
    ),
  )

  return (
    <GirisCercevesi
      bilgi="sifreDegistir"
      baslik="Şifre Değiştir"
      aciklama={
        zorunlu
          ? 'İlk girişiniz ya da şifreniz sıfırlandığı için devam etmeden önce yeni bir şifre belirlemelisiniz.'
          : undefined
      }
    >
      <form onSubmit={gonder} noValidate className="space-y-4">
        {degistir.isError && <Uyari tur="hata">{degistir.error.message}</Uyari>}
        <FormAlani
          etiket="Mevcut şifre"
          type="password"
          autoComplete="current-password"
          hata={errors.mevcutSifre?.message}
          {...register('mevcutSifre')}
        />
        <FormAlani
          etiket="Yeni şifre"
          type="password"
          autoComplete="new-password"
          hata={errors.yeniSifre?.message}
          {...register('yeniSifre')}
        />
        <FormAlani
          etiket="Yeni şifre (tekrar)"
          type="password"
          autoComplete="new-password"
          hata={errors.yeniSifreTekrar?.message}
          {...register('yeniSifreTekrar')}
        />
        <p className="text-xs text-gray-500">En az {SIFRE_EN_AZ} karakter; en az bir harf ve bir rakam içermelidir.</p>
        <Button type="submit" className="w-full" yukleniyor={degistir.isPending}>
          Şifreyi Değiştir
        </Button>
        {zorunlu ? (
          <Button varyant="hayalet" className="w-full" onClick={cikisYap}>
            Çıkış Yap
          </Button>
        ) : (
          <Button varyant="hayalet" className="w-full" onClick={() => kullanici && navigate(anaSayfaYolu(kullanici))}>
            Vazgeç
          </Button>
        )}
      </form>
    </GirisCercevesi>
  )
}
