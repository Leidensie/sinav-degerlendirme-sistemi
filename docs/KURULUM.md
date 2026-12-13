# Kurulum Rehberi (CachyOS) – Claude Code + SDS geliştirme ortamı

CachyOS, Arch tabanlı olduğu için paketler `pacman` ile kurulur. Varsayılan kabuk **fish**'tir; aşağıdaki komutlar fish'te de çalışır.

## 1. Sistem paketleri
```bash
sudo pacman -Syu
sudo pacman -S --needed git base-devel github-cli \
  docker docker-compose docker-buildx \
  dotnet-sdk-8.0 aspnet-runtime-8.0 \
  nodejs-lts-jod npm \
  libreoffice-fresh          # (opsiyonel) üretilen Excel'leri Linux'ta açıp kontrol etmek için
```
> `dotnet-sdk-8.0` bulunamazsa: `pacman -Ss dotnet-sdk` ile mevcut sürümleri gör. Gerekirse AUR'dan (`paru -S dotnet-sdk-8.0-bin`) kur.
> `nodejs-lts-jod` Node 22 LTS'dir. Çakışma olursa `nodejs` paketi de olur.

## 2. Docker'ı başlat ve kullanıcını gruba ekle
```bash
sudo systemctl enable --now docker
sudo usermod -aG docker $USER
```
Ardından **oturumu kapatıp aç** (ya da bilgisayarı yeniden başlat). Kontrol: `docker run --rm hello-world`

## 3. EF Core aracı
```bash
dotnet tool install --global dotnet-ef
fish_add_path ~/.dotnet/tools      # fish kullanıyorsan (bash/zsh: ~/.bashrc'ye PATH ekle)
```

## 4. GitHub
```bash
git config --global user.name "Adın Soyadın"
git config --global user.email "github-epostan"
gh auth login                      # GitHub.com → HTTPS → tarayıcıyla giriş
```

## 5. Claude Code
```bash
curl -fsSL https://claude.ai/install.sh | bash
fish_add_path ~/.local/bin         # fish kullanıyorsan; yeni terminal aç
claude --version
claude doctor
```
Claude Code için Pro, Max veya üstü bir Claude hesabı gerekir (ücretsiz plan yetmez). İlk `claude` çalıştırmasında tarayıcıdan giriş yapılır.

## 6. Repoyu hazırla ve başlat
```bash
gh repo clone KULLANICI_ADIN/REPO_ADIN ~/projeler/sds
cd ~/projeler/sds
# Sohbetten indirdiğin sds-baslangic.zip'i repo köküne aç (CLAUDE.md ve docs/ klasörü gelir)
unzip ~/İndirilenler/sds-baslangic.zip -d .      # İngilizce sistemde: ~/Downloads/
git add CLAUDE.md docs
git commit -m "docs: gereksinimler, calisma kurallari ve kurulum rehberi"
git push
claude
```

## 7. Claude Code'a ilk mesaj (kopyala-yapıştır)
```
CLAUDE.md ve docs/GEREKSINIMLER.md dosyalarını oku. Önce makinede gerekli araçların
(dotnet 8, node, docker, dotnet-ef, gh) kurulu ve çalışır olduğunu kontrol et; eksik varsa
bana komutunu söyle. Sonra Aşama 0'ı (kurulum ve iskelet) yap: backend solution ve projeleri,
Vite+React+TS+Tailwind frontend, Postgres için docker-compose, .gitignore, .env.example,
GitHub Actions iskeleti, docs/ILERLEME.md. Bitince build ve testleri çalıştır, bana özet
ver, onaylarsam commit'leyip push et. Ardından Aşama 1'e geçmeden önce bana sor.
```

## 8. Demo betikleri (repo kökünde)
Önkoşul: kökte `.env` dosyası (`cp .env.example .env`), Docker çalışıyor, `curl` ve `jq` kurulu (`sudo pacman -S --needed jq`).

| Betik | Ne yapar |
|---|---|
| `./demo-baslat.sh` | Veritabanını (Docker), API'yi (5080) ve frontend'i (5173) arka planda başlatır, hazır olunca `http://localhost:5173` yazar. Zaten çalışan servisi yeniden başlatmaz. |
| `./demo-durdur.sh` | API'yi ve frontend'i kapatır, veritabanı kapsayıcısını durdurur (veriler korunur). `--db-acik` ile veritabanı açık kalır. |
| `./demo-veri-hazirla.sh [--docker]` | Demo verisini API üzerinden sıfırdan kurar (`--docker`: `docker compose` ile açılan tam sisteme, http://localhost): `hoca@selcuk.edu.tr` hesabında BIL301 (çoktan seçmeli Vize ve açık uçlu Final tamamlanmış, analizler hazır) ve boş MAT102. |

> ⚠️ **`demo-veri-hazirla.sh` geliştirme veritabanını (`.env`'deki `POSTGRES_DB`, varsayılan `sds`) onay sormadan SİLER** ve yeniden oluşturur.
> Elle girdiğiniz tüm dersler, sınavlar ve kullanıcılar kaybolur. Betik silmeden önce veritabanını repo dışına yedekler:
> `../sds-yedekler/<db>-<tarih>.sql` (klasör `SDS_YEDEK_KLASORU` ile değiştirilebilir). Geri yüklemek için:
> `docker compose exec -T db psql -U sds -d sds < ../sds-yedekler/<dosya>.sql` (boş bir `sds` veritabanına).

Loglar ve PID dosyaları `${TMPDIR:-/tmp}/sds-demo/` altındadır (`api.log`, `web.log`). Betik örnek dosyaları her çalıştırmada `tools/ornek-veri/cikti/` içine yeniden üretir (gerçek dosya biçiminde).

## Windows'ta çalışmak istersen
- Claude Code: PowerShell'de `irm https://claude.ai/install.ps1 | iex`. Git for Windows kurulu olsun.
- Docker için Docker Desktop (WSL 2 tabanlı) gerekir. .NET 8 SDK ve Node 22'yi resmi sitelerden kur.
- Repo GitHub'da olduğu için iki sistem arasında `git pull` ile geçiş yapabilirsin.

## 9. Tam sistem Docker ile
`docker compose up --build` → http://localhost (db + tek imajlı uygulama: API derlenmiş arayüzü de sunar). Temiz kurulumdur, `.env`'de başlangıç hesapları gerekir.
Ayrıntılar, demo senaryosu ve canlıya alma (Render + Neon): kökteki `README.md`.
