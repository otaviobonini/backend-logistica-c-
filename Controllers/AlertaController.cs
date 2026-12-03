using Logistica_API.Dtos;
using Logistica_API.Services;
using Microsoft.AspNetCore.Mvc;

namespace Logistica_API.Controllers;

// CAMADA: Controller
// RESPONSABILIDADE: mostrar os alertas que o consumer do RabbitMQ gerou (carta bônus).
// SITUAÇÃO: implementado.
[ApiController]
[Route("alertas")]
[Produces("application/json")]
public class AlertaController : ControllerBase
{
    private readonly AlertaService _service;

    public AlertaController(AlertaService service)
    {
        _service = service;
    }

    /// <summary>Lista todos os alertas, do mais novo para o mais antigo.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<AlertaResponseDTO>), 200)]
    public List<AlertaResponseDTO> Listar()
    {
        return _service.ListarTodos();
    }
}
