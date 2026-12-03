using RabbitMQ.Client;

namespace Logistica_API.Mensageria;

// CAMADA: Mensageria
// RESPONSABILIDADE: configurações do RabbitMQ, lidas da seção "RabbitMQ" do appsettings.json.
// Os tempos curtos fazem a API desistir rápido quando o broker está lento ou fora do ar.
// SITUAÇÃO: implementado (carta bônus C★).
public class RabbitMqOpcoes
{
    public string Host { get; set; } = "127.0.0.1";
    public int Porta { get; set; } = 5672;
    public string Usuario { get; set; } = "logistica";
    public string Senha { get; set; } = "logistica";
    public string Fila { get; set; } = "entregas.criadas";
    public int TimeoutSegundos { get; set; } = 1;

    public ConnectionFactory CriarFabrica(string nomeConexao)
    {
        TimeSpan limite = TimeSpan.FromSeconds(TimeoutSegundos);
        return new ConnectionFactory
        {
            HostName = Host,
            Port = Porta,
            UserName = Usuario,
            Password = Senha,
            ClientProvidedName = nomeConexao,
            RequestedConnectionTimeout = limite,
            SocketReadTimeout = limite,
            SocketWriteTimeout = limite,
            ContinuationTimeout = limite,
            // A reconexão é feita pelo nosso código (publicador e consumer), não pela biblioteca.
            AutomaticRecoveryEnabled = false
        };
    }
}
