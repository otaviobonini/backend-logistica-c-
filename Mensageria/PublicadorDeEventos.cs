using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Logistica_API.Mensageria;

// CAMADA: Mensageria (producer)
// RESPONSABILIDADE: publicar o evento EntregaCriada na fila do RabbitMQ.
// Nunca derruba a requisição: se o broker estiver fora do ar ou lento, desiste em no máximo
// RabbitMQ:TimeoutSegundos, registra um WARN e devolve false. Depois de uma falha, fica 15 s sem tentar,
// para que as próximas requisições não paguem o tempo de espera de novo.
// SITUAÇÃO: implementado (carta bônus C★).
public class PublicadorDeEventos : IDisposable
{
    private static readonly TimeSpan PAUSA_APOS_FALHA = TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions JSON = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private readonly RabbitMqOpcoes _opcoes;
    private readonly ILogger<PublicadorDeEventos> _logger;

    // O canal do RabbitMQ não pode ser usado por duas threads ao mesmo tempo.
    private readonly object _trava = new object();
    private IConnection _conexao;
    private IModel _canal;
    private DateTime _proximaTentativa = DateTime.MinValue;

    public PublicadorDeEventos(IOptions<RabbitMqOpcoes> opcoes, ILogger<PublicadorDeEventos> logger)
    {
        _opcoes = opcoes.Value;
        _logger = logger;
    }

    public bool PublicarEntregaCriada(EntregaCriadaEvento evento)
    {
        byte[] corpo = JsonSerializer.SerializeToUtf8Bytes(evento, JSON);

        lock (_trava)
        {
            if (DateTime.UtcNow < _proximaTentativa)
            {
                _logger.LogWarning("RabbitMQ fora do ar: evento EntregaCriada da entrega {EntregaId} não foi publicado", evento.EntregaId);
                return false;
            }

            try
            {
                IModel canal = ObterCanal();

                IBasicProperties propriedades = canal.CreateBasicProperties();
                propriedades.Persistent = true;
                propriedades.ContentType = "application/json";
                propriedades.Type = "EntregaCriada";

                canal.BasicPublish(exchange: "", routingKey: _opcoes.Fila, basicProperties: propriedades, body: corpo);
                // Espera o broker confirmar que guardou a mensagem, mas só até o limite configurado.
                canal.WaitForConfirmsOrDie(TimeSpan.FromSeconds(_opcoes.TimeoutSegundos));

                _logger.LogInformation("Evento EntregaCriada da entrega {EntregaId} publicado na fila {Fila}", evento.EntregaId, _opcoes.Fila);
                return true;
            }
            catch (Exception e)
            {
                _logger.LogWarning("Não foi possível publicar o evento da entrega {EntregaId} no RabbitMQ ({Erro}). "
                    + "A entrega foi registrada normalmente; nova tentativa de conexão em {Segundos} s",
                    evento.EntregaId, e.Message, PAUSA_APOS_FALHA.TotalSeconds);
                Fechar();
                _proximaTentativa = DateTime.UtcNow + PAUSA_APOS_FALHA;
                return false;
            }
        }
    }

    private IModel ObterCanal()
    {
        if (_canal != null && _canal.IsOpen)
        {
            return _canal;
        }

        Fechar();
        _conexao = _opcoes.CriarFabrica("logistica-api-producer").CreateConnection();
        _canal = _conexao.CreateModel();
        _canal.QueueDeclare(queue: _opcoes.Fila, durable: true, exclusive: false, autoDelete: false, arguments: null);
        _canal.ConfirmSelect();
        return _canal;
    }

    private void Fechar()
    {
        try { _canal?.Dispose(); } catch { }
        try { _conexao?.Dispose(); } catch { }
        _canal = null;
        _conexao = null;
    }

    public void Dispose()
    {
        lock (_trava)
        {
            Fechar();
        }
    }
}
