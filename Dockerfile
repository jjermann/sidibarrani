# One container with everything: the server also serves the built app and the decks.
FROM node:26-alpine AS app
WORKDIR /app
COPY app/package.json app/package-lock.json ./
RUN npm ci
COPY app/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS server
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN mkdir app && dotnet publish src/SidiBarrani.Server -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:11.0.1
WORKDIR /srv
COPY --from=server /out ./
COPY --from=app /app/dist/sidibarrani/browser ./wwwroot
COPY decks/ ./decks
ENV Decks=/srv/decks
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "SidiBarrani.Server.dll"]
