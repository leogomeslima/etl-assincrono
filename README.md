# Sistema ETL Assíncrono com Feedback em Tempo Real

Um sistema corporativo distribuído projetado para processamento de rotinas pesadas de ETL (Extract, Transform, Load) de forma assíncrona, garantindo resiliência, alta disponibilidade e monitoramento em tempo real do progresso na interface do usuário.

## Arquitetura e Tecnologias

A arquitetura foi projetada para nível sênior/staff, eliminando gargalos através de um modelo estritamente orientado a eventos.

### Backend (.NET 9)
* **ETL.Api**: API REST que recebe as intenções de job. Ela **gera automaticamente um arquivo CSV com dados reais** utilizando a biblioteca `Bogus` na pasta `data/`, grava o estado inicial (Queued) no Postgres e publica o comando no RabbitMQ contendo o caminho do arquivo gerado.
* **ETL.Worker**: Serviço de processamento em segundo plano. Consome as mensagens do RabbitMQ, **lê o CSV real linha a linha usando `CsvHelper`**, realiza extração de registros, converte nomes para MAIÚSCULO e anonimiza e-mails na fase de Transformação, gerando CSVs temporários a cada etapa. Na fase final de Carga, ele **cria a tabela `etl_users` e realiza inserções físicas no PostgreSQL**. Atualiza o Redis em tempo real via Pub/Sub.
* **ETL.Notifications**: Hub SignalR leve que escuta os eventos Pub/Sub do Redis e propaga em tempo real para o frontend via WebSocket.

### Frontend (React 19)
* **ETL Dashboard**: SPA moderna construída com Vite, Tailwind CSS, Lucide React e Framer Motion. Consome o Hub SignalR para desenhar os gráficos de progresso em tempo real e de forma extremamente suave.

### Infraestrutura
* **PostgreSQL 16**: Banco relacional para retenção do estado de jobs e histórico imutável de eventos (event sourcing-like).
* **RabbitMQ 7**: Message Broker responsável por assegurar a entrega dos comandos de ETL.
* **Redis 7**: Responsável pelo sistema de mensageria leve (Pub/Sub) para notificar o SignalR de forma desacoplada do banco de dados.
* **Docker & Docker Compose**: Orquestração rápida do ambiente de desenvolvimento.

## Funcionalidades de Nível Enterprise
* **Resiliência Nativa**: Re-tentativas (Retries) utilizando biblioteca Polly para conexões externas e lógica de Retry do RabbitMQ baseada em Headers (`x-retry-count`).
* **Mensageria com DLQ**: Configuração rígida de Dead Letter Exchanges (DLX) para mensagens exaustivamente falhas ou não roteáveis.
* **Observabilidade**: OpenTelemetry já injetado nativamente em todo o cluster para rastreio distribuído com Correlation IDs compartilhados na ponta da requisição até a conclusão no Worker.
* **Segurança e Validação**: Model validation explícito no endpoint, isolamento das lógicas em injeção de dependência e desacoplamento de responsabilidades.

---

## Como Executar Localmente

### Pré-requisitos
* [Docker Desktop](https://www.docker.com/products/docker-desktop/)
* [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
* [Node.js 20+](https://nodejs.org/en)

### 1. Inicialização Rápida Automática (Recomendado)
Para rodar toda a aplicação de uma vez sem precisar abrir múltiplos terminais manualmente, utilize o script em PowerShell fornecido:

1. Abra o PowerShell na raiz do projeto (`d:\PROJETOS\ETL assincrono`).
2. Execute o script:
```powershell
.\run-all.ps1
```
*Este script subirá a infraestrutura no Docker e abrirá quatro novas janelas: uma para a API, uma para o Notifications, uma para o Worker e uma rodando o ambiente React no Vite.*

---

### 2. Inicialização Manual (Alternativa)
Caso prefira rodar manualmente, inicie os contêineres de banco de dados, broker e cache:
```bash
docker-compose up -d
```
> **Nota:** O PostgreSQL está exposto na porta `5433` (na máquina local) para evitar conflitos nativos do Windows.

Em abas **separadas** do seu terminal de preferência, rode cada um dos serviços:

**Iniciando a API Principal:**
```bash
cd src/ETL.Api
dotnet run --urls="http://localhost:5000"
```

**Iniciando o Servidor de Notificações (SignalR):**
```bash
cd src/ETL.Notifications
dotnet run --urls="http://localhost:5001"
```

**Iniciando o Worker de Processamento:**
```bash
cd src/ETL.Worker
dotnet run
```

**Rodando o Dashboard (React):**
Em uma nova aba de terminal:
```bash
cd etl-dashboard
npm install
npm run dev
```

Abra o seu navegador em `http://localhost:5173`.

---

## Como Testar

1. Com o dashboard aberto no navegador, abra uma ferramenta de chamadas API (Insomnia, Postman, curl ou a própria extensão de testes REST no VSCode).
2. Envie um payload de criação de Job:

**POST `http://localhost:5000/api/etl/jobs`**
```json
{
  "targetDatabase": "PostgreSQL",
  "recordCount": 5000,
  "batchSize": 100
}
```

3. Você receberá um código HTTP `202 Accepted`. Imediatamente a interface web reagirá ao disparo do evento, avançando pelas fases (Extraindo -> Transformando -> Carregando).
4. Verifique a pasta `data/` na raiz do projeto: Você verá o arquivo original gerado e os arquivos temporários criados em cada fase (`source_`, `extracted_` e `transformed_`).
5. Acesse seu banco PostgreSQL local e faça uma query na nova tabela física gerada (`SELECT * FROM etl_users;`) para confirmar os dados!

## Estrutura de Diretórios
```text
.
├── docker-compose.yml          # Definição de infraestrutura
├── data/                       # Pasta gerada dinamicamente contendo os CSVs reais
├── sql/                        # Scripts de migração/init do banco
├── src/
│   ├── ETL.Api/                # Ponto de entrada REST (Gera os dados com Bogus)
│   ├── ETL.Worker/             # Motor de processamento (Lê/Escreve CSVs e Banco)
│   ├── ETL.Notifications/      # Hub SignalR (WebSockets)
│   └── ETL.Contracts/          # Biblioteca compartilhada de Eventos e Interfaces
└── etl-dashboard/              # Frontend React (Vite)
```
