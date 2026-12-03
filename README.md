# Logística API

Sistema para uma transportadora pequena controlar a frota, os motoristas e as entregas, barrando na hora a saída de uma carga irregular: acima da capacidade do veículo, com motorista de CNH vencida ou num veículo que já está em outra entrega.

Projeto Final da disciplina de Backend (Engenharia de Software, SATC). **Projeto Final (N3):** a API da Etapa 1 mais a carta sorteada, **C1 🔗 Elo Externo** (CEP de destino conferido no ViaCEP), e a carta bônus **C★ Mensageiro Interestelar** (alertas gerados por um consumer do RabbitMQ).

## Índice

- [Integrantes](#integrantes)
- [O problema](#o-problema)
- [Tecnologias](#tecnologias)
- [Arquitetura](#arquitetura)
- [Entidades](#entidades)
- [Rotas](#rotas)
- [Como executar](#como-executar)
- [Carta sorteada: C1 Elo Externo](#carta-sorteada-c1--elo-externo)
- [Carta bônus: C★ Mensageiro Interestelar](#carta-bônus-c-mensageiro-interestelar)
- [Limitações](#limitações)
- [Situação do projeto](#situação-do-projeto)
- [Documentação](#documentação)

## Integrantes

| Nome | GitHub |
|---|---|
| Miguel Torres | [@miguel1411mt](https://github.com/miguel1411mt) |
| Otavio Bonini | [@otaviobonini](https://github.com/otaviobonini) |
| João Vinícius | [@Jviiniciuss](https://github.com/Jviiniciuss) |

## O problema

**Tema sorteado:** Logística e Cadeia de Suprimentos

Uma transportadora pequena controla as entregas numa planilha. Quem monta a carga não sabe a capacidade de cada veículo, ninguém confere se a CNH do motorista está em dia e o mesmo veículo às vezes é escalado para duas entregas ao mesmo tempo. O resultado é multa por excesso de peso, motorista dirigindo irregular e entrega atrasada. O sistema guarda a frota, os motoristas e cada entrega, e não deixa sair uma carga que quebre alguma dessas regras.

**Quem usa o sistema:**

| Quem | O que faz no sistema |
|---|---|
| Operador de logística | Cadastra veículos e motoristas, registra a saída e a conclusão das entregas |
| Gerente da transportadora | Consulta a frota, os motoristas e a situação de cada entrega |

**Regras de negócio.** O grupo criou as três primeiras regras olhando para os problemas da planilha: excesso de peso, CNH vencida e veículo escalado duas vezes. A R4 veio com a carta C1: carga mandada para um CEP que não existe.

| # | Regra | Onde está no código | Rota que usa |
|---|---|---|---|
| R1 | O peso da entrega não pode passar da capacidade de carga do veículo | `EntregaService.Criar` | `POST /entregas` |
| R2 | Motorista com a CNH vencida não pode receber entrega | `EntregaService.Criar` | `POST /entregas` |
| R3 | Um veículo só pode estar em uma entrega em andamento por vez. Ele é liberado quando a entrega é concluída, e uma entrega concluída não pode ser concluída de novo | `EntregaService.Criar` e `EntregaService.Concluir` | `POST /entregas` e `PUT /entregas/{id}/concluir` |
| R4 | Se a entrega informar um CEP de destino, ele precisa existir. Quem confere é o ViaCEP; se o ViaCEP estiver fora do ar, a entrega é registrada mesmo assim | `EntregaService.Criar` | `POST /entregas` |

Quando uma regra barra o pedido, a API devolve `400` com a regra explicada na mensagem.

**Alertas operacionais.** Não barram nada: são avisos que o consumer do RabbitMQ gera depois que a entrega já saiu (carta bônus).

| # | Alerta | Onde está no código | Onde aparece |
|---|---|---|---|
| A1 | `CARGA_NO_LIMITE`: a carga ocupa 90% ou mais da capacidade do veículo | `AlertaService.GerarAlertas` | `GET /alertas` e `GET /entregas/{id}/alertas` |
| A2 | `CNH_PERTO_DE_VENCER`: a CNH do motorista vence em até 30 dias depois da saída | `AlertaService.GerarAlertas` | `GET /alertas` e `GET /entregas/{id}/alertas` |

**Fora do escopo:** cálculo de rotas e de frete, rastreamento em tempo real, login de usuários e tela de frontend.

## Tecnologias

| O quê | Qual |
|---|---|
| Linguagem | C# 12, .NET 8 |
| Framework | ASP.NET Core 8 (Web API, Data Annotations) |
| Acesso ao banco | Entity Framework Core 8, com o provedor Npgsql |
| Banco de dados | PostgreSQL 16, em Docker |
| Migrations | EF Core Migrations |
| Documentação da API | Swashbuckle (Swagger UI) |
| API externa (carta C1) | [ViaCEP](https://viacep.com.br), consumida com `HttpClient` (`AddHttpClient<ViaCepClient>`) |
| Mensageria (carta bônus) | RabbitMQ 3.13, em Docker, com a biblioteca `RabbitMQ.Client` 6.8.1 |

## Arquitetura

A API é organizada em camadas. Uma requisição entra pelo Controller, passa pelo Service, que aplica as regras de negócio, e chega ao banco pelo Repository; a resposta faz o caminho de volta. O Mapper converte DTO em entidade e entidade em DTO. Todas as classes recebem as dependências pelo construtor, registradas em `Program.cs`.

**Mapa da estrutura:**

| Entidade | Migration | Model | Repository | DTOs | Mapper | Service | Controller |
|---|---|---|---|---|---|---|---|
| Veiculo | `CriarVeiculos`, pronta | `Veiculo`, pronta | `VeiculoRepository`, pronto | `VeiculoRequestDTO`, `VeiculoResponseDTO`, prontos | `VeiculoMapper`, implementado | `VeiculoService`, implementado | `VeiculoController`, implementado |
| Motorista | `CriarMotoristas`, pronta | `Motorista`, pronta | `MotoristaRepository`, pronto | `MotoristaRequestDTO`, `MotoristaResponseDTO`, prontos | `MotoristaMapper`, implementado | `MotoristaService`, implementado | `MotoristaController`, implementado |
| Entrega | `CriarEntregas` e `AdicionarCepDestino`, prontas | `Entrega`, pronta | `EntregaRepository`, pronto | `EntregaRequestDTO`, `EntregaResponseDTO`, `DestinoEntregaResponseDTO`, prontos | `EntregaMapper`, implementado | `EntregaService`, implementado (R1 a R4) | `EntregaController`, em parte: sem `GET /entregas` |
| Alerta | `CriarAlertas`, pronta | `Alerta`, pronta | `AlertaRepository`, pronto | `AlertaResponseDTO`, pronto | `AlertaMapper`, implementado | `AlertaService`, implementado (A1 e A2) | `AlertaController`, implementado |

Também fazem parte do projeto: `AppDbContext` (a ligação com o banco, em `Repositories/`), `ApiExceptionFilter`, `ErroDTO`, `CampoErroDTO`, `RecursoNaoEncontradoException` e `RegraDeNegocioException`. Cada entidade tem a sua exceção de "não encontrado": `VeiculoNaoEncontradoException`, `MotoristaNaoEncontradoException` e `EntregaNaoEncontradaException`.

Duas pastas novas vieram com as cartas:

| Pasta | Classes | Para quê |
|---|---|---|
| `Clients/` | `ViaCepClient`, `ResultadoConsultaCep` | Falar com a API externa do ViaCEP (carta C1) |
| `Mensageria/` | `PublicadorDeEventos` (producer), `AlertaEntregaConsumer` (consumer), `EntregaCriadaEvento`, `RabbitMqOpcoes` | Publicar e consumir mensagens no RabbitMQ (carta bônus) |

**Correspondência com o Java.** O enunciado foi escrito para Java e Spring Boot. Este projeto usa C#, e cada peça tem o seu equivalente:

| No enunciado (Java) | Neste projeto (C#) |
|---|---|
| Pacotes `controller`, `service`, `mapper`, `repository`, `model` e `dto` | Pastas `Controllers`, `Services`, `Mappers`, `Repositories`, `Models` e `Dtos` |
| `@Entity` | Classes de `Models/` com `[Table]` e `[Column]`, registradas como `DbSet` no `AppDbContext` |
| `JpaRepository` | Classes de `Repositories/` que usam o `AppDbContext` do Entity Framework Core |
| Flyway, em `db/migration` | EF Core Migrations, em `Migrations/`, aplicadas quando a API sobe |
| `@Valid` e Bean Validation | `[ApiController]` e Data Annotations (`[Required]`, `[StringLength]`, `[Range]`) nos DTOs |
| `ApiExceptionHandler` com `@RestControllerAdvice` | `ApiExceptionFilter`, registrado em `Program.cs` |
| springdoc-openapi | Swashbuckle |
| `RestClient` (Aula 12) | `HttpClient` tipado, registrado com `AddHttpClient<ViaCepClient>` |
| `spring-boot-starter-amqp`, `RabbitTemplate` e `@RabbitListener` | `RabbitMQ.Client`, `PublicadorDeEventos` e `AlertaEntregaConsumer` (um `BackgroundService`) |

Onde cada critério da revisão aparece no projeto está em [docs/autoavaliacao.md](docs/autoavaliacao.md).

## Entidades

| Entidade | O que representa | Como se relaciona |
|---|---|---|
| Veiculo | Um veículo da frota, com a placa e a capacidade de carga | Aparece em várias entregas |
| Motorista | Um motorista da transportadora, com a CNH e a validade dela | Faz várias entregas |
| Entrega | Uma carga levada até um destino, com o CEP do destino (opcional), a data de saída e a de conclusão | Pertence a um veículo e a um motorista |
| Alerta | Um aviso operacional sobre uma entrega, gerado pelo consumer do RabbitMQ | Pertence a uma entrega; uma entrega tem vários alertas |

Atributos, tipos e o diagrama das tabelas estão em [docs/modelo-de-dominio.md](docs/modelo-de-dominio.md).

## Rotas

### As que já funcionam

| Verbo | Caminho | O que faz | Regra | Sucesso | Erros |
|---|---|---|---|---|---|
| `POST` | `/veiculos` | Cadastra um veículo | Nenhuma | `201` | `400` |
| `GET` | `/veiculos` | Lista os veículos | Nenhuma | `200` | Nenhum |
| `GET` | `/veiculos/{id}` | Busca um veículo pelo id | Nenhuma | `200` | `404` |
| `POST` | `/motoristas` | Cadastra um motorista | Nenhuma | `201` | `400` |
| `GET` | `/motoristas` | Lista os motoristas | Nenhuma | `200` | Nenhum |
| `GET` | `/motoristas/{id}` | Busca um motorista pelo id | Nenhuma | `200` | `404` |
| `POST` | `/entregas` | Registra a saída de uma entrega | R1, R2 e R3 | `201` | `400`, `404` |
| `GET` | `/entregas/{id}` | Busca uma entrega pelo id | Nenhuma | `200` | `404` |
| `PUT` | `/entregas/{id}/concluir` | Conclui a entrega e libera o veículo | R3 | `200` | `400`, `404` |
| `GET` | `/entregas/{id}/destino` | Ficha de destino: a entrega junto com o endereço oficial do CEP, vindo do ViaCEP (carta C1) | Nenhuma | `200` | `404` |
| `GET` | `/entregas/{id}/alertas` | Alertas que o consumer gerou para a entrega (carta bônus) | Nenhuma | `200` | `404` |
| `GET` | `/alertas` | Todos os alertas, do mais novo para o mais antigo (carta bônus) | Nenhuma | `200` | Nenhum |

Exemplo de requisição:

```http
POST /entregas
Content-Type: application/json

{
  "descricao": "Cimento CP II, 6 sacos",
  "destino": "Rua Henrique Lage, 500, Criciúma",
  "cepDestino": "88801-010",
  "pesoKg": 300,
  "veiculoId": 2,
  "motoristaId": 1
}
```

O `cepDestino` é opcional (8 dígitos, com ou sem hífen). Resposta, `201 Created`. Entram os ids; veículo e motorista voltam completos, e a data de saída quem define é a API:

```json
{
  "id": 1,
  "descricao": "Cimento CP II, 6 sacos",
  "destino": "Rua Henrique Lage, 500, Criciúma",
  "cepDestino": "88801010",
  "pesoKg": 300,
  "dataSaida": "2026-10-10",
  "dataConclusao": null,
  "emAndamento": true,
  "veiculo": { "id": 2, "placa": "XYZ9K88", "modelo": "Fiat Fiorino", "capacidadeKg": 650.00 },
  "motorista": { "id": 1, "nome": "Carlos Pereira", "cnh": "12345678900", "validadeCnh": "2028-05-10" }
}
```

### Erros

Todo erro sai no mesmo formato. Este é o `400` da regra R1, quando a carga passa da capacidade do veículo:

```json
{
  "status": 400,
  "erro": "Bad Request",
  "mensagem": "R1: o peso da entrega (800 kg) passa da capacidade do veículo XYZ9K88 (650.00 kg)",
  "caminho": "/entregas",
  "timestamp": "2026-10-10T21:43:46",
  "campos": []
}
```

O `400` da regra R4, com um CEP que o ViaCEP não conhece:

```json
{
  "status": 400,
  "erro": "Bad Request",
  "mensagem": "R4: o CEP de destino 99999999 não existe (conferido no ViaCEP)",
  "caminho": "/entregas",
  "timestamp": "2026-12-02T20:10:31",
  "campos": []
}
```

Um campo inválido também devolve `400`, com a lista `campos` dizendo qual campo corrigir (por exemplo, `cepDestino` com letras). Um veículo, motorista ou entrega que não existe devolve `404`.

### As planejadas

Estão no contrato, mas ainda não respondem.

| Recurso | O que vai fazer |
|---|---|
| `PUT /veiculos/{id}` e `DELETE /veiculos/{id}` | Atualizar e remover veículos |
| `PUT /motoristas/{id}` e `DELETE /motoristas/{id}` | Atualizar e remover motoristas |
| `GET /entregas` | Listar as entregas |

O contrato completo, com todas as rotas e os DTOs, está em [docs/contrato-da-api.md](docs/contrato-da-api.md).

## Como executar

Passo a passo para rodar o projeto do zero em um computador com Windows. Em Linux e Mac os comandos são os mesmos.

### 1. O que instalar

| Programa | Para que serve | Como conferir |
|---|---|---|
| SDK do .NET 8 (<https://dotnet.microsoft.com/download/dotnet/8.0>) | Compila e roda a API | `dotnet --version` deve mostrar `8.x.x` |
| Docker Desktop (<https://www.docker.com/products/docker-desktop>) | Roda o PostgreSQL | `docker --version`; o Docker Desktop precisa estar aberto e com o ícone indicando que está rodando |
| Git | Baixa o projeto | `git --version` |
| Visual Studio 2022 (17.8 ou mais novo), com a carga de trabalho "ASP.NET e desenvolvimento Web", ou VS Code com a extensão C# Dev Kit | Editor, opcional para só rodar | Abre o projeto sem erros |

Depois de instalar o .NET ou o Docker, feche e abra o terminal de novo.

### 2. Baixar o projeto

```bash
git clone https://github.com/otaviobonini/backend-logistica-c-.git
cd backend-logistica-c-
```

### 3. Subir o banco de dados

Com o Docker Desktop aberto, na pasta do projeto:

```bash
docker compose up -d
```

Na primeira vez, o Docker baixa a imagem do PostgreSQL, o que pode demorar um pouco. Para conferir que o banco subiu:

```bash
docker ps
```

Devem aparecer os containers `logistica-postgres` e `logistica-rabbitmq` com o status `Up` e, depois de alguns segundos, `(healthy)`. O banco fica na porta 5437, com banco, usuário e senha `logistica`. O RabbitMQ fica na porta 5672, com o painel em <http://localhost:15672> (usuário e senha `logistica`). Essas mesmas informações estão em `appsettings.json`.

### 4. Rodar a API

Escolha uma das três formas.

**Pelo terminal**, na pasta do projeto:

```bash
dotnet run
```

Na primeira vez, o .NET baixa os pacotes. Quando aparecer a linha abaixo, a API está no ar. Deixe essa janela aberta.

```
Now listening on: http://localhost:5080
```

**Pelo Visual Studio:** abra o arquivo `Logistica_API.sln`, escolha o perfil `http` ao lado do botão verde de executar e aperte F5. O navegador abre sozinho no Swagger.

**Pelo VS Code:** abra a pasta do projeto, abra o terminal integrado (`Ctrl+'`) e rode `dotnet run`.

Na primeira execução, a API cria as tabelas sozinha, aplicando as migrations da pasta `Migrations/`. Não é preciso rodar nenhum script SQL. Logo depois de subir, o log mostra `Consumer conectado ao RabbitMQ, ouvindo a fila entregas.criadas`.

### 5. Abrir o Swagger

| Endereço | O que é |
|---|---|
| <http://localhost:5080/swagger> | Swagger UI: as rotas, com **Try it out** para enviar requisições |
| <http://localhost:5080/swagger/v1/swagger.json> | O contrato OpenAPI em JSON |

Para usar uma rota no Swagger: clique nela, clique em **Try it out**, preencha o JSON e clique em **Execute**. O resultado aparece logo abaixo, com o status e o JSON da resposta.

No Postman, importe todas as rotas de uma vez: **Import**, depois **Link**, e cole `http://localhost:5080/swagger/v1/swagger.json`.

### 6. Ver as regras funcionando

Cadastre um veículo com capacidade de 650 kg e dois motoristas, um com a CNH válida e outro com a CNH vencida. Tente uma entrega de 800 kg (R1), depois uma entrega com o motorista de CNH vencida (R2). Registre uma entrega válida e tente outra com o mesmo veículo (R3). Conclua a primeira em `PUT /entregas/{id}/concluir` e o veículo volta a aceitar entregas.

Para as cartas, siga os roteiros em [Como demonstrar a C1](#como-demonstrar-a-c1) e [Como demonstrar a C★](#como-demonstrar-a-c).

### 7. Parar

1. Na janela da API, aperte `Ctrl+C`.
2. Para parar o banco e manter os dados: `docker compose stop`.
3. Para apagar o banco e começar do zero: `docker compose down -v`. Na próxima vez, as migrations recriam as tabelas.

## Carta sorteada: C1 🔗 Elo Externo

**O que a carta pede:** consumir uma API pública real, continuar funcionando se ela falhar e responder juntando o dado externo com dados do próprio sistema.

**API escolhida:** [ViaCEP](https://viacep.com.br), pública, gratuita e sem chave. Dado um CEP, devolve logradouro, bairro, cidade, UF e DDD.

**Por que faz sentido no tema.** Na planilha da transportadora, o destino era um texto livre, e endereço digitado errado é entrega que volta. Com o CEP, o sistema confere o destino antes da saída e entrega ao motorista o endereço oficial.

**Como foi implementada.**

| Peça | O que faz |
|---|---|
| `Clients/ViaCepClient.cs` | Chama `GET https://viacep.com.br/ws/{cep}/json/` com `HttpClient`. Nunca lança exceção: devolve `ENCONTRADO`, `CEP_NAO_ENCONTRADO` ou `INDISPONIVEL` |
| `Program.cs` | Registra o cliente com `AddHttpClient<ViaCepClient>`, com endereço e tempo máximo de espera lidos do `appsettings.json` (`ViaCep:TimeoutSegundos`, 5 s) |
| `EntregaService.Criar` | Regra **R4**: se o ViaCEP disser que o CEP não existe, devolve `400`. Se o ViaCEP estiver fora, registra a entrega e deixa um `WARN` no log |
| `EntregaService.ConsultarDestino` | Monta a ficha de destino de `GET /entregas/{id}/destino` |
| Migration `AdicionarCepDestino` | Coluna `cep_destino` (opcional) na tabela `entregas` |

**Os três critérios.**

| Critério | Como foi atendido |
|---|---|
| Uma rota usa dados de uma API externa real | `GET /entregas/{id}/destino` e a R4 em `POST /entregas` consultam o ViaCEP |
| Se o serviço externo falhar, a aplicação continua | Tempo máximo de 5 s. Erro de rede, demora e resposta inválida viram a situação `INDISPONIVEL`: a ficha de destino responde `200` só com os dados do banco, e o `POST` registra a entrega sem conferir o CEP |
| A resposta junta o dado externo com dados do sistema | A ficha junta a entrega, a placa do veículo e o motorista (banco) com o endereço oficial (ViaCEP), confere se a cidade do CEP aparece no destino digitado (`cidadeConfere`) e monta um `resumo` pronto para o motorista |

**Exemplo:** `GET /entregas/1/destino`, resposta `200 OK`:

```json
{
  "entregaId": 1,
  "descricao": "Cimento CP II, 6 sacos",
  "pesoKg": 300,
  "emAndamento": true,
  "placaVeiculo": "XYZ9K88",
  "nomeMotorista": "Carlos Pereira",
  "destinoCadastrado": "Rua Henrique Lage, 500, Criciúma",
  "cepDestino": "88801010",
  "enderecoOficial": {
    "cep": "88801-010",
    "logradouro": "Rua Henrique Lage",
    "bairro": "Centro",
    "cidade": "Criciúma",
    "uf": "SC",
    "ddd": "48"
  },
  "cidadeConfere": true,
  "situacaoConsulta": "ENCONTRADO",
  "mensagemConsulta": "Endereço confirmado pelo ViaCEP",
  "resumo": "Levar 300 kg (Cimento CP II, 6 sacos) para Rua Henrique Lage, Centro, Criciúma/SC, CEP 88801-010, no veículo XYZ9K88, com Carlos Pereira."
}
```

Com o ViaCEP fora do ar, a mesma rota responde `200` com `"enderecoOficial": null`, `"cidadeConfere": null`, `"situacaoConsulta": "INDISPONIVEL"` e o `resumo` montado com o destino cadastrado.

### Como demonstrar a C1

1. Crie uma entrega com `"cepDestino": "88801-010"` e abra `GET /entregas/{id}/destino`: aparece o endereço oficial.
2. Tente uma entrega com `"cepDestino": "99999-999"`: `400` da R4.
3. Para simular a queda do ViaCEP, pare a API, troque `ViaCep:UrlBase` no `appsettings.json` por `https://viacep.invalido/ws/` e rode de novo. `GET /entregas/{id}/destino` responde `200` com `situacaoConsulta` `INDISPONIVEL`, e o `POST /entregas` com CEP continua registrando a entrega. O log mostra o `WARN`. Depois, volte o endereço certo.

## Carta bônus: C★ Mensageiro Interestelar

**Broker:** RabbitMQ 3.13, rodando no Docker pelo `docker-compose.yml` (serviço `rabbitmq`). Painel em <http://localhost:15672>, usuário e senha `logistica`.

**Evento publicado:** `EntregaCriada`, na fila durável `entregas.criadas`. A mensagem é um JSON com a entrega, o peso, a data de saída, o veículo (placa e capacidade) e o motorista (nome e validade da CNH).

**O fluxo.**

1. `POST /entregas` aplica R1 a R4, salva a entrega e chama o **producer** (`Mensageria/PublicadorDeEventos.cs`), que publica `EntregaCriada` na fila. A API responde `201` na hora, sem esperar o processamento.
2. O **consumer** (`Mensageria/AlertaEntregaConsumer.cs`) roda em segundo plano, com conexão própria ao RabbitMQ. Ele lê cada mensagem no seu tempo e passa ao `AlertaService`.
3. O `AlertaService` aplica as regras de alerta e grava na tabela `alertas`:
   - **A1** `CARGA_NO_LIMITE`: a carga ocupa 90% ou mais da capacidade do veículo; é preciso conferir amarração e pneus.
   - **A2** `CNH_PERTO_DE_VENCER`: a CNH do motorista vence em até 30 dias depois da saída; é preciso agendar a renovação.
4. Os alertas aparecem em `GET /alertas` e `GET /entregas/{id}/alertas`.

**Os três critérios.**

| Critério | Como foi atendido |
|---|---|
| Producer publicando num broker real, rodando via Docker | `PublicadorDeEventos` publica no RabbitMQ do `docker-compose.yml`, com mensagem persistente e confirmação do broker |
| Consumer separado, processando de forma assíncrona | `AlertaEntregaConsumer` é um `BackgroundService` com conexão própria, fora das requisições HTTP. Confirma (`ack`) cada mensagem só depois de gravar os alertas, e uma mensagem repetida não duplica alerta |
| Se o broker ficar lento ou cair, a rota continua respondendo | Conexão e confirmação têm tempo máximo de 1 s (`RabbitMQ:TimeoutSegundos`). Se falhar, a entrega já está salva, o `POST` responde `201`, o log mostra um `WARN` e o publicador fica 15 s sem tentar, para as próximas requisições não esperarem. O consumer tenta reconectar a cada 5 s |

**Exemplo:** veículo de 650 kg, entrega de 600 kg (92%) e um motorista cuja CNH vence daqui a 10 dias. O `POST /entregas` responde `201` e, logo depois, `GET /entregas/1/alertas` mostra:

```json
[
  {
    "id": 1,
    "entregaId": 1,
    "tipo": "CARGA_NO_LIMITE",
    "mensagem": "A1: a carga de 600 kg ocupa 92% da capacidade do veículo XYZ9K88 (650.00 kg). Conferir amarração e pneus antes de sair",
    "criadoEm": "2026-12-02T23:10:31.52Z"
  },
  {
    "id": 2,
    "entregaId": 1,
    "tipo": "CNH_PERTO_DE_VENCER",
    "mensagem": "A2: a CNH de Carlos Pereira vence em 10 dia(s), em 12/12/2026. Agendar a renovação",
    "criadoEm": "2026-12-02T23:10:31.55Z"
  }
]
```

### Como demonstrar a C★

1. Com tudo no ar, crie uma entrega de 600 kg num veículo de 650 kg. O log da API mostra, em sequência, `Evento EntregaCriada ... publicado`, `Consumer recebeu EntregaCriada` e `Alerta CARGA_NO_LIMITE criado`. Confira em `GET /alertas`.
2. No painel do RabbitMQ (<http://localhost:15672>, aba **Queues**), a fila `entregas.criadas` mostra as mensagens passando.
3. Derrube o broker: `docker stop logistica-rabbitmq`. Conclua a entrega anterior e crie outra: o `POST` continua respondendo `201` e o log mostra o `WARN`. Suba de novo com `docker start logistica-rabbitmq`; em alguns segundos o consumer reconecta.

## Limitações

| O quê | Por quê |
|---|---|
| Ainda faltam `PUT` e `DELETE` de veículos e motoristas e `GET /entregas` | Ficaram da Etapa 1 |
| Se o RabbitMQ estiver fora no momento do `POST`, o evento daquela entrega se perde e ela fica sem alertas | A entrega é salva e a rota responde, que é o que a carta pede. Para não perder o evento seria preciso um *outbox* (guardar o evento no banco e publicar depois), que ficou de fora |
| O consumer roda no mesmo processo da API | Tem conexão e ciclo de vida próprios e não depende das requisições, mas para junto se a API for desligada. Separar em outro executável seria o próximo passo |
| Com o ViaCEP fora do ar, a R4 não é conferida | Foi uma escolha: a transportadora não pode parar porque um serviço de fora caiu. O caso fica registrado no log |

## Situação do projeto

| Parte | Situação |
|---|---|
| Desenho | Completo: problema e regras neste README, modelo e contrato em `docs/` |
| Estrutura | As 3 entidades têm migration, entidade, Repository, DTOs, Mapper, Service e Controller |
| API e regras | Veículos com as 3 rotas da API simples; cadastro, listagem e busca de motoristas; saída, busca e conclusão de entregas com R1, R2, R3 e R4 implementadas |
| Carta C1 | Implementada: ViaCEP na R4 e na ficha de destino, com tempo máximo e plano B |
| Carta bônus C★ | Implementada: producer, consumer e alertas A1 e A2 com RabbitMQ no Docker |

**Ainda não funciona:** `PUT` e `DELETE` de veículos e motoristas, e `GET /entregas`.

## Documentação

| Documento | O que tem |
|---|---|
| [Modelo de domínio](docs/modelo-de-dominio.md) | Entidades, relacionamentos, diagrama das tabelas, migrations |
| [Contrato da API](docs/contrato-da-api.md) | Todas as rotas, os DTOs, exemplos de JSON e erros |
| [Autoavaliação](docs/autoavaliacao.md) | Os critérios da revisão do código, marcados pelo grupo |
