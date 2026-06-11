param()

# Navega para o diretório onde o script está localizado
$PSScriptRoot = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition
Set-Location $PSScriptRoot

Write-Host "Subindo infraestrutura (RabbitMQ, Redis, Postgres)..." -ForegroundColor Cyan
docker-compose up -d

Write-Host "Aguardando 5 segundos para estabilização dos serviços base..." -ForegroundColor Yellow
Start-Sleep -Seconds 5

Write-Host "Iniciando a API (porta 5000)..." -ForegroundColor Green
Start-Process "dotnet" -ArgumentList "run --project src\ETL.Api\ETL.Api.csproj --urls=http://localhost:5000" -WorkingDirectory $PSScriptRoot

Write-Host "Iniciando o Servidor de Notificações (porta 5001)..." -ForegroundColor Green
Start-Process "dotnet" -ArgumentList "run --project src\ETL.Notifications\ETL.Notifications.csproj --urls=http://localhost:5001" -WorkingDirectory $PSScriptRoot

Write-Host "Iniciando o Worker (Background Processing)..." -ForegroundColor Green
Start-Process "dotnet" -ArgumentList "run --project src\ETL.Worker\ETL.Worker.csproj" -WorkingDirectory $PSScriptRoot

Write-Host "Instalando dependências do Dashboard React..." -ForegroundColor Magenta
$dashboardPath = Join-Path $PSScriptRoot "etl-dashboard"
Start-Process "cmd" -ArgumentList "/c npm install && npm run dev" -WorkingDirectory $dashboardPath

Write-Host ""
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host "Todos os serviços foram iniciados em novas janelas!" -ForegroundColor Green
Write-Host "Acesse o Dashboard em: http://localhost:5173" -ForegroundColor Yellow
Write-Host "Acesse o Swagger da API em: http://localhost:5000/swagger" -ForegroundColor Yellow
Write-Host "========================================================" -ForegroundColor Cyan
Write-Host ""
