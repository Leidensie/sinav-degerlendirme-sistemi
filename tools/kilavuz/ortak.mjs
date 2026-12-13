// Kılavuz ekran görüntüleri için ortak yardımcılar (bkz. README.md).
import { fileURLToPath } from 'node:url'
import { chromium } from 'playwright-core'
export const KOK = fileURLToPath(new URL('../../', import.meta.url))
export const CHROME = process.env.CHROME_YOLU // boşsa Playwright'ın kendi Chromium'u
export const EKRAN = KOK + 'docs/kilavuz/ekranlar'
export const ORNEK = KOK + 'tools/ornek-veri/'
export const ADRES = process.env.SDS_ADRES ?? 'http://localhost'
export const HESAPLAR = {
  dekanlik: ['dekanlik@selcuk.edu.tr', 'Dekanlik.2026!'],
  baskan: ['bolum.baskani@selcuk.edu.tr', 'Baskan.2026!'],
  hoca: ['hoca@selcuk.edu.tr', 'Hoca.2026!'],
  yardimci: ['yardimci@selcuk.edu.tr', 'Yardimci.2026!'],
}
export const hatalar = []
export async function tarayici() {
  return chromium.launch({ executablePath: CHROME })
}
export async function oturum(b, hesap, { tur = false } = {}) {
  const ctx = await b.newContext({ viewport: { width: 1280, height: 800 }, locale: 'tr-TR', acceptDownloads: true })
  const p = await ctx.newPage()
  p.on('console', (m) => m.type() === 'error' && !m.text().includes('401') && hatalar.push(`${hesap}: ${m.text()}`))
  p.on('pageerror', (e) => hatalar.push(`${hesap}: ${e}`))
  if (hesap) {
    await p.goto(ADRES + '/giris')
    await p.fill('input[type=email]', HESAPLAR[hesap][0])
    await p.fill('input[type=password]', HESAPLAR[hesap][1])
    await p.click('button[type=submit]')
    await p.waitForURL((u) => !u.pathname.startsWith('/giris'))
    await p.waitForTimeout(600)
    if (!tur) await turuKapat(p)
  }
  return p
}
export async function turuKapat(p) {
  for (let i = 0; i < 6; i++) {
    await p.waitForTimeout(250)
    if (await p.locator('.driver-popover').count()) {
      await p.keyboard.press('Escape')
      await p.waitForTimeout(300)
    }
  }
}
export async function git(p, yol) {
  await p.goto(ADRES + yol)
  await p.waitForLoadState('networkidle')
  await turuKapat(p)
}
export async function foto(p, ad, { tam = false, oge } = {}) {
  await p.waitForTimeout(300)
  const yol = `${EKRAN}/${ad}.png`
  if (oge) await p.locator(oge).first().screenshot({ path: yol })
  else await p.screenshot({ path: yol, fullPage: tam })
  console.log('📷', ad)
}
