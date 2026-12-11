import { useState } from 'react'
import { Button } from './Button'
import { Uyari } from './Uyari'

/**
 * Yeni açılan ya da sıfırlanan hesabın rastgele geçici şifresi (GEREKSINIMLER-v2 §2). Şifre yalnız bu kutuda bir kez gösterilir;
 * pencere kapanınca bir daha görüntülenemez.
 */
export function GeciciSifreKutusu({ adSoyad, eposta, sifre }: { adSoyad: string; eposta: string; sifre: string }) {
  const [kopyalandi, setKopyalandi] = useState(false)
  const kopyala = async () => {
    try {
      await navigator.clipboard.writeText(sifre)
      setKopyalandi(true)
    } catch {
      setKopyalandi(false)
    }
  }

  return (
    <div className="space-y-3 text-sm">
      <p>
        <strong>{adSoyad}</strong> ({eposta}) için geçici şifre:
      </p>
      <div className="flex flex-wrap items-center gap-2">
        <code data-testid="gecici-sifre" className="rounded bg-gray-100 px-3 py-2 font-mono text-base tracking-wide select-all">
          {sifre}
        </code>
        <Button boyut="kucuk" varyant="ikincil" onClick={kopyala}>
          {kopyalandi ? 'Kopyalandı' : 'Kopyala'}
        </Button>
      </div>
      <Uyari tur="uyari">
        Bu şifre yalnız şimdi gösterilir, pencereyi kapattıktan sonra yeniden görüntülenemez. Şifreyi kişiye güvenli bir yoldan iletin.
        Kişi ilk girişte kendi şifresini belirlemek zorundadır.
      </Uyari>
    </div>
  )
}
