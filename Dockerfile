FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY *.sln ./
COPY AlphaOutcomeBot.Shared/*.csproj AlphaOutcomeBot.Shared/
COPY AlphaOutcomeBot.Core/*.csproj AlphaOutcomeBot.Core/
COPY AlphaOutcomeBot.Infrastructure/*.csproj AlphaOutcomeBot.Infrastructure/
COPY AlphaOutcomeBot.Bot/*.csproj AlphaOutcomeBot.Bot/
COPY AlphaOutcomeBot.API/*.csproj AlphaOutcomeBot.API/
RUN dotnet restore AlphaOutcomeBot.API/AlphaOutcomeBot.API.csproj

COPY . .
RUN dotnet publish AlphaOutcomeBot.API -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:${PORT}
CMD ["dotnet", "AlphaOutcomeBot.API.dll"]
