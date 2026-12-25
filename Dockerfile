FROM ghcr.io/jdx/mise:2026.10.15-debian AS build
WORKDIR /src
ENV MISE_TRUSTED_CONFIG_PATHS=/src
RUN apt-get update && apt-get install -y --no-install-recommends libicu76 \
    && rm -rf /var/lib/apt/lists/*
COPY mise.toml global.json ./
RUN mise install dotnet && mise reshim
COPY Directory.Build.props .editorconfig ./
COPY src/Admin.csproj src/
RUN dotnet restore src/Admin.csproj
COPY src/ src/
COPY flags.example.json ./
RUN dotnet publish src/Admin.csproj --no-restore -c Release -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0.1-resolute-chiseled-extra AS admin-ui
WORKDIR /app
COPY --from=build /out/ ./
COPY third_party/licenses/ /usr/share/licenses/jobdeck-admin-ui/third_party/
USER $APP_UID
ENTRYPOINT ["dotnet", "Admin.dll"]
