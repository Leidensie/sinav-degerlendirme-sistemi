# SDS API – çok aşamalı derleme. Bağlam: backend/  (docker compose bunu kendisi kullanır)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS derleme
WORKDIR /src
# Önce yalnız proje dosyaları: bağımlılıklar değişmedikçe restore katmanı önbellekten gelir.
COPY Directory.Build.props Sds.sln ./
COPY src/Sds.Domain/Sds.Domain.csproj src/Sds.Domain/
COPY src/Sds.Application/Sds.Application.csproj src/Sds.Application/
COPY src/Sds.Infrastructure/Sds.Infrastructure.csproj src/Sds.Infrastructure/
COPY src/Sds.Api/Sds.Api.csproj src/Sds.Api/
RUN dotnet restore src/Sds.Api/Sds.Api.csproj
COPY src/ src/
RUN dotnet publish src/Sds.Api/Sds.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
# Türkçe sıralama/büyük harf (tr-TR) için tam ICU; aspnet imajında ICU var, yine de invariant kipini kapalı tut.
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ASPNETCORE_HTTP_PORTS=8080 \
    TZ=Europe/Istanbul
COPY --from=derleme /app .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Sds.Api.dll"]
