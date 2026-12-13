import { oturum, tarayici, git, foto, hatalar, turuKapat, ORNEK } from './ortak.mjs'
const b = await tarayici()
{
  const p = await oturum(b, null)
  await git(p, '/sifremi-unuttum')
  await p.fill('input[type=email]', 'hoca2@selcuk.edu.tr')
  await foto(p, 'ortak-sifremi-unuttum')
  await p.locator('button[type=submit]').click()
  await p.waitForTimeout(1500)
  await foto(p, 'ortak-sifremi-unuttum-sonuc')
  await p.context().close()
}
{
  const p = await oturum(b, 'baskan')
  await git(p, '/bolum/raporlar')
  await p.getByRole('button', { name: 'Revizyon İste' }).first().click()
  await p.waitForTimeout(500); await foto(p, 'baskan-revizyon-iste'); await p.keyboard.press('Escape')
  await p.getByRole('link', { name: 'Görüntüle' }).first().click()
  await p.waitForTimeout(2000); await turuKapat(p)
  await foto(p, 'baskan-rapor-goruntule')
  await git(p, '/bolum/sifre-talepleri'); await foto(p, 'baskan-sifre-talepleri')
  await p.context().close()
}
console.log(hatalar)
await b.close()
