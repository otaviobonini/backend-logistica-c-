namespace Logistica_API.Mensageria;

// CAMADA: Mensageria
// RESPONSABILIDADE: a mensagem "entrega criada", publicada na fila quando uma entrega sai.
// Leva tudo o que o consumer precisa para gerar os alertas, sem ter que voltar ao banco.
// SITUAÇÃO: implementado (carta bônus C★).
public class EntregaCriadaEvento
{
    public long EntregaId { get; set; }
    public string Descricao { get; set; }
    public decimal PesoKg { get; set; }
    public DateOnly DataSaida { get; set; }
    public long VeiculoId { get; set; }
    public string PlacaVeiculo { get; set; }
    public decimal CapacidadeKg { get; set; }
    public long MotoristaId { get; set; }
    public string NomeMotorista { get; set; }
    public DateOnly ValidadeCnh { get; set; }
    public DateTime OcorridoEm { get; set; }
}
