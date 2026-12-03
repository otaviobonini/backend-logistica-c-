using System.Text.Json;
using Logistica_API.Services;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Logistica_API.Mensageria;

// CAMADA: Mensageria (consumer)
// RESPONSABILIDADE: ler os eventos EntregaCriada da fila do RabbitMQ, no seu próprio tempo, e passar cada um
// ao AlertaService, que gera os alertas operacionais da entrega (A1 e A2).
// Roda em segundo plano, com conexão própria, separado das requisições HTTP. Se o broker cair, tenta
// reconectar a cada 5 s sem afetar a API.
// SITUAÇÃO: implementado (carta bônus C★).
public class AlertaEntregaConsumer : BackgroundService
{
    private static readonly TimeSpan ESPERA_RECONEXAO = TimeSpan.FromSeconds(5);
    private static readonly JsonSerializerOptions JSON = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private readonly RabbitMqOpcoes _opcoes;
    private readonly IServiceScopeFactory _escopos;
    private readonly ILogger<AlertaEntregaConsumer> _logger;

    public AlertaEntregaConsumer(IOptions<RabbitMqOpcoes> opcoes, IServiceScopeFactory escopos, ILogger<AlertaEntregaConsumer> logger)
    {
        _opcoes = opcoes.Value;
        _escopos = escopos;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        // Sai da inicialização da API na hora: conectar ao broker não pode atrasar a subida.
        await Task.Yield();

        while (!parar.IsCancellationRequested)
        {
            try
            {
                using IConnection conexao = _opcoes.CriarFabrica("logistica-api-consumer").CreateConnection();
                using IModel canal = conexao.CreateModel();
                canal.QueueDeclare(queue: _opcoes.Fila, durable: true, exclusive: false, autoDelete: false, arguments: null);
                canal.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);

                TaskCompletionSource caiu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                conexao.ConnectionShutdown += (_, motivo) => caiu.TrySetResult();

                EventingBasicConsumer consumidor = new EventingBasicConsumer(canal);
                consumidor.Received += (_, mensagem) => Processar(canal, mensagem);
                canal.BasicConsume(queue: _opcoes.Fila, autoAck: false, consumer: consumidor);

                _logger.LogInformation("Consumer conectado ao RabbitMQ, ouvindo a fila {Fila}", _opcoes.Fila);

                // Fica aqui até a conexão cair ou a API ser desligada.
                await Task.WhenAny(caiu.Task, Task.Delay(Timeout.Infinite, parar));

                if (!parar.IsCancellationRequested)
                {
                    _logger.LogWarning("Consumer perdeu a conexão com o RabbitMQ");
                }
            }
            catch (Exception e) when (!parar.IsCancellationRequested)
            {
                _logger.LogWarning("Consumer sem conexão com o RabbitMQ ({Erro}); nova tentativa em {Segundos} s",
                    e.Message, ESPERA_RECONEXAO.TotalSeconds);
            }

            try
            {
                await Task.Delay(ESPERA_RECONEXAO, parar);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private void Processar(IModel canal, BasicDeliverEventArgs mensagem)
    {
        try
        {
            EntregaCriadaEvento evento = JsonSerializer.Deserialize<EntregaCriadaEvento>(mensagem.Body.Span, JSON);
            _logger.LogInformation("Consumer recebeu EntregaCriada da entrega {EntregaId}", evento.EntregaId);

            // O consumer vive a aplicação inteira; cada mensagem ganha o seu escopo (e o seu DbContext).
            using (IServiceScope escopo = _escopos.CreateScope())
            {
                escopo.ServiceProvider.GetRequiredService<AlertaService>().GerarAlertas(evento);
            }

            canal.BasicAck(mensagem.DeliveryTag, multiple: false);
        }
        catch (Exception e)
        {
            // Uma falha passageira (ex.: banco fora) ganha uma segunda chance; na segunda vez a mensagem é descartada,
            // para não travar a fila com uma mensagem que nunca vai dar certo.
            bool tentarDeNovo = !mensagem.Redelivered;
            _logger.LogError(e, "Falha ao processar mensagem da fila {Fila}; {Destino}",
                _opcoes.Fila, tentarDeNovo ? "volta para a fila" : "descartada");
            canal.BasicNack(mensagem.DeliveryTag, multiple: false, requeue: tentarDeNovo);
        }
    }
}
