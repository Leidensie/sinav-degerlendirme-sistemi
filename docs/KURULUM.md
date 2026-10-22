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

## Windows'ta çalışmak istersen
- Claude Code: PowerShell'de `irm https://claude.ai/install.ps1 | iex`. Git for Windows kurulu olsun.
- Docker için Docker Desktop (WSL 2 tabanlı) gerekir. .NET 8 SDK ve Node 22'yi resmi sitelerden kur.
- Repo GitHub'da olduğu için iki sistem arasında `git pull` ile geçiş yapabilirsin.
