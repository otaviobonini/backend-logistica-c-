# Modelo de domínio

O sistema tem quatro entidades: Veiculo, Motorista, Entrega e Alerta. Cada entrega pertence a um veículo e a um motorista, e cada alerta pertence a uma entrega.

## Entidades

### Veiculo

Veículo da frota. A capacidade é usada na regra R1.

| Atributo | Tipo C# | Coluna | Obrigatório | Observação |
| `Id` | `long` | `id` | sim | Gerado pelo banco |
| `Placa` | `string` | `placa` | sim | Até 10 caracteres |
| `Modelo` | `string` | `modelo` | sim | Até 100 caracteres |
| `CapacidadeKg` | `decimal` | `capacidade_kg` | sim | Maior que zero |

### Motorista

Motorista da transportadora. A validade da CNH é usada na regra R2.

| Atributo | Tipo C# | Coluna | Obrigatório | Observação |
| `Id` | `long` | `id` | sim | Gerado pelo banco |
| `Nome` | `string` | `nome` | sim | Até 150 caracteres |
| `Cnh` | `string` | `cnh` | sim | Até 20 caracteres |
| `ValidadeCnh` | `DateOnly` | `validade_cnh` | sim | Formato `yyyy-MM-dd` |

### Entrega

Carga levada por um veículo e um motorista até o destino.

| Atributo | Tipo C# | Coluna | Obrigatório | Observação |
| `Id` | `long` | `id` | sim | Gerado pelo banco |
| `Descricao` | `string` | `descricao` | sim | Até 255 caracteres |
| `Destino` | `string` | `destino` | sim | Até 255 caracteres |
| `CepDestino` | `string` | `cep_destino` | não | 8 dígitos, sem hífen; conferido no ViaCEP (R4) |
| `PesoKg` | `decimal` | `peso_kg` | sim | Maior que zero e não pode passar da capacidade do veículo (R1) |
| `DataSaida` | `DateOnly` | `data_saida` | sim | A API preenche com o dia do cadastro |
| `DataConclusao` | `DateOnly?` | `data_conclusao` | não | Fica vazia até a entrega ser concluída (R3) |
| `VeiculoId` | `long` | `veiculo_id` | sim | Chave estrangeira para `veiculos` |
| `MotoristaId` | `long` | `motorista_id` | sim | Chave estrangeira para `motoristas` |

### Alerta

Aviso operacional sobre uma entrega (A1 e A2). Quem cria é o consumer do RabbitMQ, depois que a entrega já saiu.

| Atributo | Tipo C# | Coluna | Obrigatório | Observação |
| `Id` | `long` | `id` | sim | Gerado pelo banco |
| `Tipo` | `string` | `tipo` | sim | `CARGA_NO_LIMITE` ou `CNH_PERTO_DE_VENCER` |
| `Mensagem` | `string` | `mensagem` | sim | Até 255 caracteres |
| `CriadoEm` | `DateTime` | `criado_em` | sim | Em UTC |
| `EntregaId` | `long` | `entrega_id` | sim | Chave estrangeira para `entregas` |

## Relacionamentos

| De | Para | Tipo | No banco | No código |
| Entrega | Veiculo | muitos para um | `entregas.veiculo_id` referencia `veiculos(id)` | `VeiculoId` e `Veiculo` em `Entrega` |
| Entrega | Motorista | muitos para um | `entregas.motorista_id` referencia `motoristas(id)` | `MotoristaId` e `Motorista` em `Entrega` |
| Alerta | Entrega | muitos para um | `alertas.entrega_id` referencia `entregas(id)` | `EntregaId` e `Entrega` em `Alerta` |

Um veículo ou motorista que já tem entrega não pode ser apagado (`ON DELETE RESTRICT`). Os alertas de uma entrega são apagados junto com ela (`ON DELETE CASCADE`).

## Diagrama ER

```mermaid
erDiagram
    VEICULOS ||--o{ ENTREGAS : "faz"
    MOTORISTAS ||--o{ ENTREGAS : "dirige"
    ENTREGAS ||--o{ ALERTAS : "gera"

    VEICULOS {
        bigint id PK
        varchar placa
        varchar modelo
        numeric capacidade_kg
    }
    MOTORISTAS {
        bigint id PK
        varchar nome
        varchar cnh
        date validade_cnh
    }
    ENTREGAS {
        bigint id PK
        varchar descricao
        varchar destino
        varchar cep_destino
        numeric peso_kg
        date data_saida
        date data_conclusao
        bigint veiculo_id FK
        bigint motorista_id FK
    }
    ALERTAS {
        bigint id PK
        varchar tipo
        varchar mensagem
        timestamptz criado_em
        bigint entrega_id FK
    }
```

## Migrations

Ficam em `Migrations/` e rodam em ordem quando a API sobe.

| Ordem | Arquivo | O que cria |
| 1 | `20261010214223_CriarVeiculos.cs` | Tabela `veiculos` |
| 2 | `20261010214236_CriarMotoristas.cs` | Tabela `motoristas` |
| 3 | `20261010214245_CriarEntregas.cs` | Tabela `entregas`, com as duas chaves estrangeiras |
| 4 | `20261202224859_AdicionarCepDestino.cs` | Coluna `cep_destino` em `entregas` (carta C1) |
| 5 | `20261202224945_CriarAlertas.cs` | Tabela `alertas`, com chave estrangeira para `entregas` (carta bônus) |
