import { oturum, tarayici, git, foto, hatalar, turuKapat, ADRES, ORNEK } from './ortak.mjs'
const BIL = process.env.BIL // BIL301'in kimliği (README)
const b = await tarayici()
const basarisiz = []
async function adim(ad, f) {
  try { await f() } catch (e) { basarisiz.push(`${ad}: ${String(e.message).split('\n')[0]}`) }
}
const tikla = (p, metin, secenek = {}) => p.getByRole('button', { name: metin, exact: secenek.exact ?? false }).first().click()
const modalKapat = async (p) => { await p.keyboard.press('Escape'); await p.waitForTimeout(300) }

// ---------- Ortak ----------
{
  const p = await oturum(b, null)
  await adim('giris', async () => { await git(p, '/giris'); await foto(p, 'ortak-giris') })
  await adim('unuttum', async () => {
    await p.click('text=Şifremi unuttum')
    await p.waitForURL(/sifremi-unuttum/)
    await p.fill('input[type=email]', 'hoca2@selcuk.edu.tr')
    await foto(p, 'ortak-sifremi-unuttum')
    await p.locator('button[type=submit]').click()
    await p.waitForTimeout(1200)
    await foto(p, 'ortak-sifremi-unuttum-sonuc')
  })
  await p.context().close()
}
// ---------- Öğretim elemanı ----------
{
  const p = await oturum(b, 'hoca', { tur: true })
  await adim('tur', async () => { await p.waitForSelector('.driver-popover', { timeout: 5000 }); await foto(p, 'ortak-tanitim-turu') ; await turuKapat(p) })
  await adim('menu', async () => {
    await p.click('text=Demo Öğretim Elemanı')
    await p.waitForTimeout(400)
    await foto(p, 'ortak-kullanici-menusu')
    await modalKapat(p)
  })
  await adim('derslerim', async () => { await git(p, '/dersler'); await foto(p, 'hoca-derslerim') })
  await adim('ders', async () => { await git(p, `/dersler/${BIL}`); await foto(p, 'hoca-ders-sayfasi', { tam: true }) })
  await adim('kart-menu', async () => {
    await p.locator('button[aria-label*="menü" i], button[aria-label*="işlem" i]').first().click()
    await p.waitForTimeout(400)
    await foto(p, 'hoca-kart-menusu')
    await modalKapat(p)
  })
  await adim('yeni-sinav', async () => {
    await git(p, `/dersler/${BIL}`)
    await tikla(p, 'Yeni Sınav Girişi')
    await p.waitForTimeout(800)
    await turuKapat(p)
    await foto(p, 'hoca-yeni-sinav-girisi')
  })
  for (let i = 1; i <= 5; i++) {
    await adim(`cs${i}`, async () => { await git(p, `/dersler/${BIL}/vize/sihirbaz?adim=${i}`); await p.waitForTimeout(800); await foto(p, `hoca-cs-adim${i}`, { tam: true }) })
  }
  for (let i = 1; i <= 5; i++) {
    await adim(`au${i}`, async () => { await git(p, `/dersler/${BIL}/final/sihirbaz?adim=${i}`); await p.waitForTimeout(800); await foto(p, `hoca-au-adim${i}`, { tam: true }) })
  }
  await adim('analiz', async () => {
    await git(p, `/dersler/${BIL}/vize/analiz`); await p.waitForTimeout(1500)
    await foto(p, 'hoca-analiz'); await foto(p, 'hoca-analiz-tam', { tam: true })
  })
  await adim('analiz-au', async () => { await git(p, `/dersler/${BIL}/final/analiz`); await p.waitForTimeout(1500); await foto(p, 'hoca-analiz-acik-uclu') })
  await adim('donem', async () => {
    await git(p, `/dersler/${BIL}/donem-degerlendirme`); await p.waitForTimeout(1200)
    await foto(p, 'hoca-donem-degerlendirme'); await foto(p, 'hoca-donem-degerlendirme-tam', { tam: true })
  })
  await adim('gonder', async () => {
    await git(p, `/dersler/${BIL}`)
    await tikla(p, 'Bölüme Gönder')
    await p.waitForTimeout(500)
    await foto(p, 'hoca-bolume-gonder')
    await p.getByRole('dialog').getByRole('button', { name: /Gönder/ }).click()
    await p.waitForTimeout(1200)
    await foto(p, 'hoca-raporlar-gonderildi', { oge: 'text=Raporlar >> xpath=ancestor::div[contains(@class,"rounded-lg")][1]' })
  })
  await adim('islem', async () => { await git(p, '/islem-kayitlari'); await foto(p, 'hoca-islem-kayitlarim') })
  await p.context().close()
}
// ---------- Yardımcı ----------
{
  const p = await oturum(b, 'yardimci')
  await adim('y-dersler', async () => { await git(p, '/dersler'); await foto(p, 'yardimci-derslerim') })
  await adim('y-ders', async () => { await git(p, `/dersler/${BIL}`); await foto(p, 'yardimci-ders-sayfasi', { tam: true }) })
  await p.context().close()
}
// ---------- Bölüm başkanı ----------
let geciciSifre = null
{
  const p = await oturum(b, 'baskan')
  await adim('b-dersler', async () => { await git(p, '/bolum/dersler'); await foto(p, 'baskan-bolum-dersleri', { tam: true }) })
  await adim('b-yeni-ders', async () => { await tikla(p, 'Yeni Ders Ekle'); await p.waitForTimeout(500); await foto(p, 'baskan-yeni-ders'); await modalKapat(p) })
  await adim('b-ders-duzenle', async () => { await git(p, '/bolum/dersler'); await tikla(p, 'Düzenle'); await p.waitForTimeout(500); await foto(p, 'baskan-ders-duzenle'); await modalKapat(p) })
  await adim('b-aktarim', async () => {
    await git(p, '/bolum/dersler/aktarim'); await foto(p, 'baskan-aktarim')
    await p.setInputFiles('input[type=file]', ORNEK + 'bologna/ornek-ders-verisi.xlsx')
    await tikla(p, 'Önizle', { exact: true })
    await p.waitForSelector('text=3. Karşılaştırmayı kontrol edin')
    await foto(p, 'baskan-aktarim-onizleme', { tam: true })
    await tikla(p, 'Onayla ve Uygula'); await p.waitForTimeout(500); await foto(p, 'baskan-aktarim-onay'); await modalKapat(p)
  })
  await adim('b-kullanicilar', async () => { await git(p, '/bolum/kullanicilar'); await foto(p, 'baskan-kullanicilar') })
  await adim('b-kullanici-ekle', async () => {
    await tikla(p, 'Kullanıcı Ekle'); await p.waitForTimeout(500)
    const d = p.getByRole('dialog')
    const girdiler = d.locator('input:not([type=checkbox]):not([type=radio])')
    const n = await girdiler.count()
    const degerler = ['Ayşe Yılmaz', 'ayse.yilmaz@selcuk.edu.tr', '10077']
    for (let i = 0; i < Math.min(n, 3); i++) await girdiler.nth(i).fill(degerler[i])
    const sec = d.locator('select'); if (await sec.count()) await sec.first().selectOption({ index: 2 }).catch(() => {})
    await foto(p, 'baskan-kullanici-ekle')
    await d.locator('button[type=submit]').click()
    await p.waitForTimeout(1200)
    await foto(p, 'baskan-gecici-sifre')
    const metin = await p.getByRole('dialog').innerText()
    const m = metin.match(/[A-Za-z0-9!@#$%^&*._\-+=?]{10,}/g)
    geciciSifre = m?.find((x) => !x.includes('@') && /\d/.test(x) && /[A-Za-z]/.test(x)) ?? null
    await modalKapat(p)
  })
  await adim('b-talepler', async () => { await git(p, '/bolum/sifre-talepleri'); await foto(p, 'baskan-sifre-talepleri') })
  await adim('b-raporlar', async () => { await git(p, '/bolum/raporlar'); await foto(p, 'baskan-raporlar') })
  await adim('b-rapor-ac', async () => {
    await p.getByRole('link', { name: /Aç|Görüntüle|Vize/ }).first().click()
    await p.waitForTimeout(1500); await turuKapat(p)
    await foto(p, 'baskan-rapor-goruntule')
    await tikla(p, 'Revizyon İste'); await p.waitForTimeout(500); await foto(p, 'baskan-revizyon-iste'); await modalKapat(p)
  })
  await adim('b-islem', async () => { await git(p, '/bolum/islem-kayitlari'); await foto(p, 'baskan-islem-kayitlari') })
  await p.context().close()
}
// ---------- İlk giriş ----------
await adim('ilk-giris', async () => {
  if (!geciciSifre) throw new Error('geçici şifre okunamadı')
  const p = await oturum(b, null)
  await git(p, '/giris')
  await p.fill('input[type=email]', 'ayse.yilmaz@selcuk.edu.tr')
  await p.fill('input[type=password]', geciciSifre)
  await p.click('button[type=submit]')
  await p.waitForURL(/sifre-degistir/)
  await p.waitForTimeout(500)
  await foto(p, 'ortak-ilk-giris-sifre-degistir')
  await p.context().close()
})
// ---------- Dekanlık ----------
{
  const p = await oturum(b, 'dekanlik')
  await adim('d-bolumler', async () => { await git(p, '/yonetim/bolumler'); await foto(p, 'dekanlik-bolumler') })
  await adim('d-bolum-ekle', async () => { await tikla(p, 'Bölüm Ekle'); await p.waitForTimeout(500); await foto(p, 'dekanlik-bolum-ekle'); await modalKapat(p) })
  await adim('d-baskan', async () => { await git(p, '/yonetim/bolumler'); await tikla(p, 'Başkanı Değiştir'); await p.waitForTimeout(500); await foto(p, 'dekanlik-baskan-degistir'); await modalKapat(p) })
  await adim('d-donemler', async () => { await git(p, '/yonetim/donemler'); await foto(p, 'dekanlik-donemler', { tam: true }) })
  await adim('d-talepler', async () => { await git(p, '/yonetim/sifre-talepleri'); await foto(p, 'dekanlik-sifre-talepleri') })
  await adim('d-raporlar', async () => { await git(p, '/yonetim/raporlar'); await foto(p, 'dekanlik-raporlar') })
  await adim('d-islem', async () => { await git(p, '/yonetim/islem-kayitlari'); await foto(p, 'dekanlik-islem-kayitlari') })
  await adim('d-notlandirma', async () => { await git(p, '/yonetim/notlandirma'); await foto(p, 'dekanlik-notlandirma', { tam: true }) })
  await adim('d-optik', async () => { await git(p, '/yonetim/optik-form'); await foto(p, 'dekanlik-optik-form', { tam: true }) })
  await p.context().close()
}
console.log('BAŞARISIZ:', basarisiz)
console.log('konsol:', hatalar)
await b.close()
