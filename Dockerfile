# SDS – tek imaj: ASP.NET Core API + derlenmiş arayüz (wwwroot). Bağlam: depo kökü.
#   docker build -t sds .
# docker compose (yerel) ve Render (render.yaml) bu dosyayı kullanır.

# 1) Arayüz (Vite)
FROM node:22-alpine AS arayuz
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

# 2) API. Önce yalnız proje dosyaları: bağımlılıklar değişmedikçe restore katmanı önbellekten gelir.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS api
WORKDIR /src
COPY backend/Directory.Build.props backend/Sds.sln ./
COPY backend/src/Sds.Domain/Sds.Domain.csproj src/Sds.Domain/
COPY backend/src/Sds.Application/Sds.Application.csproj src/Sds.Application/
COPY backend/src/Sds.Infrastructure/Sds.Infrastructure.csproj src/Sds.Infrastructure/
COPY backend/src/Sds.Api/Sds.Api.csproj src/Sds.Api/
RUN dotnet restore src/Sds.Api/Sds.Api.csproj
COPY backend/src/ src/
RUN dotnet publish src/Sds.Api/Sds.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# 3) Çalışma imajı
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
# Türkçe sıralama/büyük harf (tr-TR) için tam ICU; aspnet imajında ICU var, invariant kip kapalı kalsın.
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ASPNETCORE_HTTP_PORTS=8080 \
    TZ=Europe/Istanbul
COPY --from=api /app .
COPY --from=arayuz /src/dist ./wwwroot
USER app
EXPOSE 8080
# Barındırma servisi PORT verirse (Render) o port dinlenir, yoksa 8080.
ENTRYPOINT ["/bin/sh", "-c", "ASPNETCORE_HTTP_PORTS=\"${PORT:-8080}\" exec dotnet Sds.Api.dll"]
