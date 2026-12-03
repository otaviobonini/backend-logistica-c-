using Logistica_API.Dtos;
using Logistica_API.Models;

namespace Logistica_API.Mappers;

// CAMADA: Mapper
// RESPONSABILIDADE: converter Alerta em DTO.
// SITUAÇÃO: implementado.
public class AlertaMapper
{
    public AlertaResponseDTO ParaResposta(Alerta alerta)
    {
        return new AlertaResponseDTO
        {
            Id = alerta.Id,
            EntregaId = alerta.EntregaId,
            Tipo = alerta.Tipo,
            Mensagem = alerta.Mensagem,
            CriadoEm = alerta.CriadoEm
        };
    }
}
