using Logistica_API.Dtos;
using Logistica_API.Mappers;
using Logistica_API.Mensageria;
using Logistica_API.Models;
using Logistica_API.Repositories;

namespace Logistica_API.Services;

// CAMADA: Service
// RESPONSABILIDADE: regras de alerta de uma entrega que saiu (A1 e A2) e consulta dos alertas.
// GerarAlertas é chamado pelo consumer do RabbitMQ, fora da requisição que criou a entrega (carta bônus).
// SITUAÇÃO: implementado.
public class AlertaService
{
    public const string CARGA_NO_LIMITE = "CARGA_NO_LIMITE";
    public const string CNH_PERTO_DE_VENCER = "CNH_PERTO_DE_VENCER";

    // A1: a carga ocupa 90% ou mais da capacidade do veículo.
    private const decimal LIMITE_OCUPACAO = 0.90m;

    // A2: a CNH do motorista vence em até 30 dias depois da saída.
    private const int DIAS_AVISO_CNH = 30;

    private readonly AlertaRepository _repository;
    private readonly EntregaRepository _entregaRepository;
    private readonly AlertaMapper _mapper;
    private readonly ILogger<AlertaService> _logger;

    public AlertaService(AlertaRepository repository, EntregaRepository entregaRepository,
        AlertaMapper mapper, ILogger<AlertaService> logger)
    {
        _repository = repository;
        _entregaRepository = entregaRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public List<AlertaResponseDTO> GerarAlertas(EntregaCriadaEvento evento)
    {
        List<Alerta> novos = new List<Alerta>();

        decimal ocupacao = evento.PesoKg / evento.CapacidadeKg;
        if (ocupacao >= LIMITE_OCUPACAO)
        {
            AdicionarSeNovo(novos, evento.EntregaId, CARGA_NO_LIMITE,
                "A1: a carga de " + evento.PesoKg + " kg ocupa " + Math.Round(ocupacao * 100) + "% da capacidade do veículo "
                + evento.PlacaVeiculo + " (" + evento.CapacidadeKg + " kg). Conferir amarração e pneus antes de sair");
        }

        int diasParaVencer = evento.ValidadeCnh.DayNumber - evento.DataSaida.DayNumber;
        if (diasParaVencer <= DIAS_AVISO_CNH)
        {
            AdicionarSeNovo(novos, evento.EntregaId, CNH_PERTO_DE_VENCER,
                "A2: a CNH de " + evento.NomeMotorista + " vence em " + diasParaVencer + " dia(s), em "
                + evento.ValidadeCnh.ToString("dd/MM/yyyy") + ". Agendar a renovação");
        }

        if (novos.Count == 0)
        {
            _logger.LogInformation("Entrega {EntregaId} conferida pelo consumer: nenhum alerta", evento.EntregaId);
        }

        return novos.Select(_mapper.ParaResposta).ToList();
    }

    public List<AlertaResponseDTO> ListarTodos()
    {
        return _repository.ListarTodos().Select(_mapper.ParaResposta).ToList();
    }

    public List<AlertaResponseDTO> ListarDaEntrega(long entregaId)
    {
        if (!_entregaRepository.Existe(entregaId))
        {
            throw new EntregaNaoEncontradaException(entregaId);
        }
        return _repository.ListarDaEntrega(entregaId).Select(_mapper.ParaResposta).ToList();
    }

    private void AdicionarSeNovo(List<Alerta> novos, long entregaId, string tipo, string mensagem)
    {
        // O RabbitMQ pode entregar a mesma mensagem de novo; o alerta não deve aparecer duas vezes.
        if (_repository.Existe(entregaId, tipo))
        {
            return;
        }

        Alerta alerta = _repository.Salvar(new Alerta
        {
            EntregaId = entregaId,
            Tipo = tipo,
            Mensagem = mensagem,
            CriadoEm = DateTime.UtcNow
        });
        _logger.LogWarning("Alerta {Tipo} criado para a entrega {EntregaId}: {Mensagem}", tipo, entregaId, mensagem);
        novos.Add(alerta);
    }
}
