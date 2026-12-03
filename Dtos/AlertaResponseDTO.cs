namespace Logistica_API.Dtos;

// CAMADA: DTO
// RESPONSABILIDADE: dados do alerta que a API devolve.
// SITUAÇÃO: pronto.
public class AlertaResponseDTO
{
    public long Id { get; set; }
    public long EntregaId { get; set; }
    public string Tipo { get; set; }
    public string Mensagem { get; set; }
    public DateTime CriadoEm { get; set; }
}
