using System.Globalization;
using Logistica_API.Clients;
using Logistica_API.Dtos;
using Logistica_API.Mappers;
using Logistica_API.Mensageria;
using Logistica_API.Models;
using Logistica_API.Repositories;

namespace Logistica_API.Services;

// CAMADA: Service
// RESPONSABILIDADE: regras de negócio das entregas: R1 (capacidade), R2 (CNH válida), R3 (veículo livre)
// e R4 (CEP de destino existe, conferido no ViaCEP). Também monta a ficha de destino (carta C1)
// e avisa a fila do RabbitMQ que uma entrega saiu (carta bônus C★).
// SITUAÇÃO: implementado.
public class EntregaService
{
    private readonly EntregaRepository _repository;
    private readonly VeiculoRepository _veiculoRepository;
    private readonly MotoristaRepository _motoristaRepository;
    private readonly EntregaMapper _mapper;
    private readonly ViaCepClient _viaCep;
    private readonly PublicadorDeEventos _publicador;
    private readonly ILogger<EntregaService> _logger;

    public EntregaService(EntregaRepository repository, VeiculoRepository veiculoRepository,
        MotoristaRepository motoristaRepository, EntregaMapper mapper, ViaCepClient viaCep,
        PublicadorDeEventos publicador, ILogger<EntregaService> logger)
    {
        _repository = repository;
        _veiculoRepository = veiculoRepository;
        _motoristaRepository = motoristaRepository;
        _mapper = mapper;
        _viaCep = viaCep;
        _publicador = publicador;
        _logger = logger;
    }

    public async Task<EntregaResponseDTO> Criar(EntregaRequestDTO dto)
    {
        Veiculo veiculo = _veiculoRepository.BuscarPorId(dto.VeiculoId.Value);
        if (veiculo == null)
        {
            throw new VeiculoNaoEncontradoException(dto.VeiculoId.Value);
        }

        Motorista motorista = _motoristaRepository.BuscarPorId(dto.MotoristaId.Value);
        if (motorista == null)
        {
            throw new MotoristaNaoEncontradoException(dto.MotoristaId.Value);
        }

        DateOnly hoje = DateOnly.FromDateTime(DateTime.Today);

        if (dto.PesoKg > veiculo.CapacidadeKg)
        {
            throw new RegraDeNegocioException("R1: o peso da entrega (" + dto.PesoKg + " kg) passa da capacidade do veículo "
                + veiculo.Placa + " (" + veiculo.CapacidadeKg + " kg)");
        }

        if (motorista.ValidadeCnh < hoje)
        {
            throw new RegraDeNegocioException("R2: a CNH do motorista " + motorista.Nome + " venceu em "
                + motorista.ValidadeCnh.ToString("dd/MM/yyyy"));
        }

        if (_repository.ExisteEmAndamentoParaVeiculo(veiculo.Id))
        {
            throw new RegraDeNegocioException("R3: o veículo " + veiculo.Placa + " já está em uma entrega em andamento");
        }

        Entrega entrega = _mapper.ParaEntidade(dto, veiculo, motorista);

        if (entrega.CepDestino != null)
        {
            await ConferirCep(entrega.CepDestino);
        }

        entrega.DataSaida = hoje;
        Entrega salva = _repository.Salvar(entrega);

        // Carta bônus: avisa a fila e responde na hora. Se o RabbitMQ estiver fora, a entrega já foi salva
        // e a resposta continua sendo 201; o publicador só registra um WARN no log.
        _publicador.PublicarEntregaCriada(_mapper.ParaEvento(salva));

        return _mapper.ParaResposta(salva);
    }

    public EntregaResponseDTO BuscarPorId(long id)
    {
        return _mapper.ParaResposta(BuscarEntrega(id));
    }

    public EntregaResponseDTO Concluir(long id)
    {
        Entrega entrega = BuscarEntrega(id);

        if (entrega.DataConclusao != null)
        {
            throw new RegraDeNegocioException("R3: a entrega " + id + " já foi concluída");
        }

        entrega.DataConclusao = DateOnly.FromDateTime(DateTime.Today);
        _repository.SalvarAlteracoes();
        return _mapper.ParaResposta(entrega);
    }

    // Carta C1: junta a entrega do banco com o endereço oficial do CEP, vindo do ViaCEP.
    // Se o ViaCEP falhar, a rota responde 200 mesmo assim, só com os dados do banco.
    public async Task<DestinoEntregaResponseDTO> ConsultarDestino(long id)
    {
        Entrega entrega = BuscarEntrega(id);

        ResultadoConsultaCep consulta = entrega.CepDestino == null
            ? ResultadoConsultaCep.SemCep()
            : await _viaCep.Consultar(entrega.CepDestino);

        bool? cidadeConfere = null;
        if (consulta.Endereco != null)
        {
            cidadeConfere = Contem(entrega.Destino, consulta.Endereco.Cidade);
        }

        return _mapper.ParaDestino(entrega, consulta, cidadeConfere);
    }

    // R4: um CEP que o ViaCEP diz que não existe barra a entrega. Se o ViaCEP estiver fora do ar,
    // a entrega não fica parada esperando: é registrada e o caso vai para o log.
    private async Task ConferirCep(string cep)
    {
        ResultadoConsultaCep consulta = await _viaCep.Consultar(cep);

        if (consulta.Situacao == ResultadoConsultaCep.CEP_NAO_ENCONTRADO)
        {
            throw new RegraDeNegocioException("R4: o CEP de destino " + cep + " não existe (conferido no ViaCEP)");
        }

        if (consulta.Situacao == ResultadoConsultaCep.INDISPONIVEL)
        {
            _logger.LogWarning("R4 não conferida: ViaCEP indisponível; entrega registrada com o CEP {Cep} sem checagem", cep);
        }
    }

    private static bool Contem(string texto, string trecho)
    {
        if (string.IsNullOrWhiteSpace(texto) || string.IsNullOrWhiteSpace(trecho))
        {
            return false;
        }
        // Ignora maiúsculas e acentos: "criciuma" confere com "Criciúma".
        return CultureInfo.InvariantCulture.CompareInfo.IndexOf(texto, trecho,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }

    private Entrega BuscarEntrega(long id)
    {
        Entrega entrega = _repository.BuscarPorId(id);
        if (entrega == null)
        {
            throw new EntregaNaoEncontradaException(id);
        }
        return entrega;
    }
}
