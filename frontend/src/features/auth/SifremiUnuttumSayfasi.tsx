import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'
import { Button } from '@/components/ui/Button'
import { FormAlani } from '@/components/ui/FormAlani'
import { Uyari } from '@/components/ui/Uyari'
import { useSifremiUnuttum } from './api'
import { GirisCercevesi } from './GirisCercevesi'
import { sifremiUnuttumSemasi, type SifremiUnuttumFormu } from './semalar'

export function SifremiUnuttumSayfasi() {
  const talep = useSifremiUnuttum()
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<SifremiUnuttumFormu>({ resolver: zodResolver(sifremiUnuttumSemasi) })

  return (
    <GirisCercevesi
      baslik="Şifremi Unuttum"
      aciklama="E-posta adresinizi girin. Talebiniz sistem yöneticisinin onayına gönderilir."
    >
      {talep.isSuccess ? (
        <div className="space-y-4">
          <Uyari tur="basari">
            Talebiniz alındı. Yönetici onayladığında şifreniz <strong>e-postanızın @ öncesi + personel numaranız + *</strong>{' '}
            olarak sıfırlanır (örn. ali@selcuk.edu.tr, 12345 → <code>ali12345*</code>). İlk girişte yeni şifre belirlemeniz
            istenecektir.
          </Uyari>
          <Link to="/giris" className="block text-center text-sm font-medium text-vurgu-600 hover:underline">
            Giriş ekranına dön
          </Link>
        </div>
      ) : (
        <form onSubmit={handleSubmit((d) => talep.mutate(d))} noValidate className="space-y-4">
          {talep.isError && <Uyari tur="hata">{talep.error.message}</Uyari>}
          <FormAlani
            etiket="E-posta"
            type="email"
            autoComplete="username"
            hata={errors.eposta?.message}
            {...register('eposta')}
          />
          <Button type="submit" className="w-full" yukleniyor={talep.isPending}>
            Sıfırlama Talebi Gönder
          </Button>
          <Link to="/giris" className="block text-center text-sm text-gray-600 hover:underline">
            Giriş ekranına dön
          </Link>
        </form>
      )}
    </GirisCercevesi>
  )
}
