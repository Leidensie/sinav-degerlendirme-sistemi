import { driver, type Driver } from 'driver.js'
import 'driver.js/dist/driver.css'
import { TUR_DUGMELERI } from './turMetinleri'

/** Driver.js ayrı parça olarak yalnız tur açılırken yüklenir (TurYoneticisi dinamik içe aktarır). */
export function turuCalistir(adimlar: { oge?: Element; baslik: string; metin: string }[], kapaninca: (tur: Driver) => void): Driver {
  const tur: Driver = driver({
    steps: adimlar.map((a) => ({ element: a.oge, popover: { title: a.baslik, description: a.metin } })),
    showProgress: true,
    progressText: TUR_DUGMELERI.ilerleme,
    nextBtnText: TUR_DUGMELERI.ileri,
    prevBtnText: TUR_DUGMELERI.geri,
    doneBtnText: TUR_DUGMELERI.bitir,
    closeBtnLabel: 'Turu kapat',
    popoverClass: 'sds-tur',
    stagePadding: 6,
    stageRadius: 8,
    onDestroyed: () => kapaninca(tur),
  })
  tur.drive()
  return tur
}
