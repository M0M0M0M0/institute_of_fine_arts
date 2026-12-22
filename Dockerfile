# The website as a Docker image. Used by docker-compose.yml (profile "web").

# 1. Build with the full SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
# The packages first: this layer is reused while the project file stays the same
COPY src/InstituteOfFineArts.Web/InstituteOfFineArts.Web.csproj src/InstituteOfFineArts.Web/
RUN dotnet restore src/InstituteOfFineArts.Web --use-current-runtime
COPY src/ src/
RUN dotnet publish src/InstituteOfFineArts.Web -c Release --use-current-runtime --self-contained false --no-restore -o /site

# 2. Run with the small runtime image: no source code, no SDK
FROM mcr.microsoft.com/dotnet/aspnet:10.0
# A font for the watermark on pictures (Upload:PublicWatermark)
RUN apt-get update && apt-get install -y --no-install-recommends libfontconfig1 fonts-dejavu-core && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /site .
# Everything the site writes goes to /data (one volume), owned by "app": the site does not run as root
RUN mkdir -p /data/uploads /data/App_Data /data/logs /data/mail-pickup /data/.aspnet \
 && ln -s /data/App_Data App_Data && ln -s /data/logs logs && ln -s /data/mail-pickup mail-pickup \
 && chown -R app:app /data
ENV HOME=/data Upload__RootPath=/data/uploads
VOLUME /data
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "InstituteOfFineArts.Web.dll"]
