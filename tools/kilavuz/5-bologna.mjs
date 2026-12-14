// Ders verisi aktarım ekranları (Bologna sitesinden ve Excel şablonundan).
// Uygulama sahte Bologna sitesine bağlı olmalı (compose-bologna.yml, bkz. README.md).
// Eşleşmeyi göstermek için bölüme "Ayşe Yıldız" kullanıcısını ekler (demo verisini değiştirir, hiçbir aktarımı uygulamaz).
import { execFileSync } from 'node:child_process'
import { tmpdir } from 'node:os'
import { oturum, tarayici, git, foto, hatalar, ADRES, ORNEK } from './ortak.mjs'
const b = await tarayici()
const basarisiz = []
async function adim(ad, f) {
  try { await f() } catch (e) { basarisiz.push(`${ad}: ${String(e.message).split('\n')[0]}`) }
}
const tikla = (p, metin) => p.getByRole('button', { name: metin }).first().click()
const sekme = (p, metin) => p.getByRole('tab', { name: metin }).click()
const modalKapat = async (p) => { await p.keyboard.press('Escape'); await p.waitForTimeout(300) }
{
  const p = await oturum(b, 'baskan')
  await adim('kullanici', async () => {
    const token = await p.evaluate(() => localStorage.getItem('sds.token'))
    const ben = await (await fetch(`${ADRES}/api/auth/ben`, { headers: { Authorization: `Bearer ${token}` } })).json()
    const y = await fetch(`${ADRES}/api/bolumler/${ben.bolumId}/kullanicilar`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
      body: JSON.stringify({ adSoyad: 'Ayşe Yıldız', eposta: 'ayse.yildiz@selcuk.edu.tr', personelNo: '90001', unvan: 'Dr. Öğr. Üyesi', ogretimElemani: true, yardimci: false }),
    })
    if (!y.ok && y.status !== 409 && y.status !== 400) throw new Error(`kullanıcı eklenemedi: ${y.status}`)
  })
  await adim('bologna', async () => {
    await git(p, '/bolum/dersler/aktarim'); await foto(p, 'baskan-bologna')
    await tikla(p, "Bologna'dan Oku")
    await p.waitForSelector('text=1 / 3 ders kontrol edildi', { timeout: 30000 })
    await foto(p, 'baskan-bologna-ilerleme')
    await p.waitForSelector('text=E-posta gerekli', { timeout: 60000 })
    await foto(p, 'baskan-bologna-onizleme', { tam: true })
    await foto(p, 'baskan-bologna-eposta-gerekli', { oge: 'div.rounded-lg:has(h2:text-matches("^E-posta gerekli"))' })
  })
  await adim('tamamla', async () => {
    const indirme = p.waitForEvent('download')
    await tikla(p, 'Eksik E-postaları Excel ile Tamamla')
    const yol = tmpdir() + '/sds-eksik-epostalar.xlsx'
    await (await indirme).saveAs(yol)
    // Personel sayfasında e-postası boş olanlara örnek e-posta ve personel no yazılır (openpyxl gerekir; PYTHON ile yorumlayıcı seçilebilir).
    execFileSync(process.env.PYTHON ?? 'python', ['-c', `
import sys, openpyxl
k = openpyxl.load_workbook(sys.argv[1]); s = k['Personel']
b = {c.value: c.column for c in s[1]}
for i, r in enumerate(s.iter_rows(min_row=2), start=1):
    if r[b['Ad Soyad'] - 1].value and not r[b['E-posta'] - 1].value:
        r[b['E-posta'] - 1].value = f'bologna.hoca{i}@selcuk.edu.tr'; r[b['Personel No'] - 1].value = f'9100{i}'
k.save(sys.argv[1])`, yol])
    await tikla(p, 'Doldurulmuş Dosyayı Yükle')
    await p.setInputFiles('input[type=file]', yol)
    await tikla(p, 'Önizle')
    await p.waitForSelector('text=Karşılaştırmayı kontrol edin')
    await foto(p, 'baskan-bologna-tamamlama', { tam: true })
  })
  await adim('excel', async () => {
    await git(p, '/bolum/dersler/aktarim'); await sekme(p, 'Excel Şablonundan'); await foto(p, 'baskan-aktarim')
    await p.setInputFiles('input[type=file]', ORNEK + 'bologna/ornek-ders-verisi.xlsx')
    await tikla(p, 'Önizle')
    await p.waitForSelector('text=Karşılaştırmayı kontrol edin')
    await foto(p, 'baskan-aktarim-onizleme', { tam: true })
    await tikla(p, 'Onayla ve Uygula'); await p.waitForTimeout(500); await foto(p, 'baskan-aktarim-onay'); await modalKapat(p)
  })
  await p.context().close()
}
console.log('BAŞARISIZ:', basarisiz)
console.log('konsol:', hatalar)
await b.close()
