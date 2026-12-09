import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { Uyari } from '@/components/ui/Uyari'
import { useGiris } from './api'
import { GirisCercevesi } from './GirisCercevesi'
import { girisSemasi, type GirisFormu } from './semalar'
import { useOturum } from './useOturum'

export function GirisSayfasi() {
  const { oturumAc } = useOturum()
  const giris = useGiris()
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<GirisFormu>({ resolver: zodResolver(girisSemasi) })

  // Başarılı girişte yönlendirmeyi MisafirGerekli yapar.
  const gonder = handleSubmit((d) => giris.mutate(d, { onSuccess: oturumAc }))

  return (
    <GirisCercevesi bilgi="giris" baslik="Giriş Yap" aciklama="Kurumsal e-posta adresiniz ve şifrenizle giriş yapın.">
      <form onSubmit={gonder} noValidate className="space-y-4">
        {giris.isError && <Uyari tur="hata">{giris.error.message}</Uyari>}
        <FormAlani
          etiket="E-posta"
          type="email"
          autoComplete="username"
          placeholder="ad.soyad@selcuk.edu.tr"
          hata={errors.eposta?.message}
          {...register('eposta')}
        />
        <FormAlani
          etiket="Şifre"
          type="password"
          autoComplete="current-password"
          hata={errors.sifre?.message}
          {...register('sifre')}
        />
        <div className="flex justify-end">
          <Link to="/sifremi-unuttum" className="text-sm font-medium text-vurgu-600 hover:underline">
            Şifremi unuttum
          </Link>
        </div>
        <Button type="submit" className="w-full" yukleniyor={giris.isPending}>
          Giriş Yap
        </Button>
      </form>
    </GirisCercevesi>
  )
}
