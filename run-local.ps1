# Локальный запуск API + бота на ПК (используем Раilway PostgreSQL, чтобы данные были те же, что в проде)
$env:DATABASE_URL = "postgresql://postgres:oicNYlbzdTnhGkZHDULosrpnzNauuHsO@sakura.proxy.rlwy.net:47460/railway"
$env:BotConfiguration__Token = "8849018754:AAG45gShNM-y8WIyM1DUFA_o1IFZccc_NTc"
$env:BotConfiguration__AdminId = "782434296"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project .\AlphaOutcomeBot.API\AlphaOutcomeBot.API.csproj