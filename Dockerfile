# One container with everything: the server also hands out both halves of the built app and the decks. The offline half is also to be
# had by itself, as a folder of files for any host with HTTPS:
#   docker build --target offline --output artifacts/offline .
FROM node:26-alpine AS app
WORKDIR /source/app
COPY app/package.json app/package-lock.json ./
RUN npm ci
COPY app/ ./

FROM app AS online
RUN npm run build

# The C# for the page is compiled ahead of time. That takes some minutes, but without it an AI would think many times slower.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS csharp
RUN apt-get update -qq && apt-get install -y -qq python3 > /dev/null
WORKDIR /source
COPY global.json ./
RUN dotnet workload install wasm-tools
COPY Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/

FROM csharp AS server
RUN mkdir app && dotnet publish src/SidiBarrani.Server -c Release -o /out

FROM csharp AS tables
RUN dotnet publish src/SidiBarrani.Offline -c Release -p:RunAOTCompilation=true -o /out --nologo -v q
# The runtime is passed on with them, so its licences are too.
RUN cp /usr/share/dotnet/LICENSE.txt /usr/share/dotnet/ThirdPartyNotices.txt /out/wwwroot/_framework/

FROM app AS packed
COPY decks/ ../decks/
COPY --from=tables /out /tables
RUN npm run build:offline -- /tables ../decks

FROM scratch AS offline
COPY --from=packed /source/app/dist/offline/browser /

FROM mcr.microsoft.com/dotnet/aspnet:11.0.1
WORKDIR /srv
COPY --from=server /out ./
COPY --from=online /source/app/dist/sidibarrani/browser ./wwwroot
COPY --from=offline / ./offline
COPY decks/ ./decks
ENV Decks=/srv/decks Offline=/srv/offline
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "SidiBarrani.Server.dll"]
