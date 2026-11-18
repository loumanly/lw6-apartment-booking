# ЛР6: образ для Railway. Репозиторій — Solution з кількох проєктів,
# тому явно збираємо лише Web API (LW4.ApartmentBooking), без тестових проєктів.

# ---------- 1. Збірка ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY nuget.config ./
COPY LW4.ApartmentBooking/LW4.ApartmentBooking.csproj LW4.ApartmentBooking/
RUN dotnet restore LW4.ApartmentBooking/LW4.ApartmentBooking.csproj

COPY LW4.ApartmentBooking/ LW4.ApartmentBooking/
RUN dotnet publish LW4.ApartmentBooking/LW4.ApartmentBooking.csproj -c Release -o /app/publish --no-restore

# ---------- 2. Запуск ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
# Railway підставляє свій PORT; 8080 — значення за замовчуванням для локального docker run
ENV PORT=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "LW4.ApartmentBooking.dll"]
