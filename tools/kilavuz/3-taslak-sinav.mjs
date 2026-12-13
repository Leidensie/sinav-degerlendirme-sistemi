import { oturum, tarayici, git, foto, hatalar, turuKapat, ORNEK } from './ortak.mjs'
const BIL = process.env.BIL // BIL301'in kimliği (README), V = ORNEK + 'cikti/'
const b = await tarayici()
const p = await oturum(b, 'hoca')
await git(p, `/dersler/${BIL}`)
await p.getByRole('button', { name: 'Yeni Sınav Girişi' }).first().click()
await p.getByRole('button', { name: /Çoktan Seçmeli/ }).click()
await p.waitForURL(/sihirbaz/); await p.waitForTimeout(1000); await turuKapat(p)
await foto(p, 'hoca-cs-adim1-bos', { tam: true })
const girdiler = p.locator('input[type=file]')
console.log('dosya girdisi', await girdiler.count())
await girdiler.nth(0).setInputFiles(V + 'optik.txt'); await p.waitForTimeout(1500)
await girdiler.nth(1).setInputFiles(V + 'sinif-listesi.xlsx').catch(async () => { await p.locator('input[type=file]').last().setInputFiles(V + 'sinif-listesi.xlsx') })
await p.waitForTimeout(1500)
await foto(p, 'hoca-cs-adim1-yuklendi', { tam: true })
await p.getByRole('button', { name: /İleri/ }).click(); await p.waitForTimeout(1500); await turuKapat(p)
await foto(p, 'hoca-cs-adim2-taslak', { tam: true })
for (const sekme of ['Optikten Seç', 'Şık Şık İşaretle', 'Metin Olarak Yapıştır', 'Soru Kitapçığından (Yapay Zeka)']) {
  const d = p.getByRole('button', { name: sekme }).or(p.getByRole('tab', { name: sekme })).first()
  if (await d.count()) { await d.click(); await p.waitForTimeout(600); await foto(p, 'hoca-cs-anahtar-' + sekme.split(' ')[0].toLowerCase().replace('ş','s').replace('ı','i').replace('ğ','g'), { tam: true }) }
  else console.log('yok:', sekme)
}
console.log(hatalar)
await b.close()
