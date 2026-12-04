# syntax=docker/dockerfile:1

# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy riêng các file .csproj trước để cache bước restore
COPY src/ELearning.Domain/ELearning.Domain.csproj                 src/ELearning.Domain/
COPY src/ELearning.Application/ELearning.Application.csproj       src/ELearning.Application/
COPY src/ELearning.Infrastructure/ELearning.Infrastructure.csproj src/ELearning.Infrastructure/
COPY src/ELearning.API/ELearning.API.csproj                       src/ELearning.API/
RUN dotnet restore src/ELearning.API/ELearning.API.csproj

COPY src ./src
RUN dotnet publish src/ELearning.API/ELearning.API.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Thư mục lưu file tài liệu (mount volume vào đây)
RUN mkdir -p /data/uploads && chown -R $APP_UID /data

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Storage__RootPath=/data/uploads

USER $APP_UID
EXPOSE 8080
VOLUME ["/data/uploads"]
ENTRYPOINT ["dotnet", "ELearning.API.dll"]
