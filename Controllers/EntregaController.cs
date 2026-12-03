using Logistica_API.Dtos;
using Logistica_API.Services;
using Microsoft.AspNetCore.Mvc;

namespace Logistica_API.Controllers;

// CAMADA: Controller
// RESPONSABILIDADE: receber as requisições de /entregas; as regras ficam no EntregaService.
// SITUAÇÃO: implementado.
[ApiController]
[Route("entregas")]
[Produces("application/json")]
public class EntregaController : ControllerBase
{
    private readonly EntregaService _service;
    private readonly AlertaService _alertaService;

    public EntregaController(EntregaService service, AlertaService alertaService)
    {
        _service = service;
        _alertaService = alertaService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(EntregaResponseDTO), 201)]
    [ProducesResponseType(typeof(ErroDTO), 400)]
    [ProducesResponseType(typeof(ErroDTO), 404)]
    public async Task<ActionResult<EntregaResponseDTO>> Criar(EntregaRequestDTO dto)
    {
        return StatusCode(201, await _service.Criar(dto));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(EntregaResponseDTO), 200)]
    [ProducesResponseType(typeof(ErroDTO), 404)]
    public EntregaResponseDTO BuscarPorId(long id)
    {
        return _service.BuscarPorId(id);
    }

    /// <summary>Ficha de destino: a entrega do banco junto com o endereço oficial do CEP, vindo do ViaCEP (carta C1).</summary>
    /// <remarks>Se o ViaCEP demorar ou falhar, responde 200 mesmo assim, só com os dados do banco, e "situacaoConsulta" = INDISPONIVEL.</remarks>
    [HttpGet("{id}/destino")]
    [ProducesResponseType(typeof(DestinoEntregaResponseDTO), 200)]
    [ProducesResponseType(typeof(ErroDTO), 404)]
    public async Task<DestinoEntregaResponseDTO> ConsultarDestino(long id)
    {
        return await _service.ConsultarDestino(id);
    }

    /// <summary>Alertas gerados pelo consumer do RabbitMQ para esta entrega (carta bônus).</summary>
    [HttpGet("{id}/alertas")]
    [ProducesResponseType(typeof(List<AlertaResponseDTO>), 200)]
    [ProducesResponseType(typeof(ErroDTO), 404)]
    public List<AlertaResponseDTO> ListarAlertas(long id)
    {
        return _alertaService.ListarDaEntrega(id);
    }

    [HttpPut("{id}/concluir")]
    [ProducesResponseType(typeof(EntregaResponseDTO), 200)]
    [ProducesResponseType(typeof(ErroDTO), 400)]
    [ProducesResponseType(typeof(ErroDTO), 404)]
    public EntregaResponseDTO Concluir(long id)
    {
        return _service.Concluir(id);
    }
}
