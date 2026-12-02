namespace Logistica_API.Dtos;

// CAMADA: DTO
// RESPONSABILIDADE: ficha de destino da entrega: junta os dados da entrega (banco) com o endereço do ViaCEP.
// SITUAÇÃO: implementado (carta C1, Elo Externo).
public class DestinoEntregaResponseDTO
{
    public long EntregaId { get; set; }
    public string Descricao { get; set; }
    public decimal PesoKg { get; set; }
    public bool EmAndamento { get; set; }
    public string PlacaVeiculo { get; set; }
    public string NomeMotorista { get; set; }

    // O que foi digitado no cadastro da entrega.
    public string DestinoCadastrado { get; set; }
    public string CepDestino { get; set; }

    // O que veio do ViaCEP. Fica nulo quando não há CEP ou o ViaCEP está fora do ar.
    public EnderecoDTO EnderecoOficial { get; set; }

    // A cidade do CEP aparece no destino cadastrado? Nulo quando não deu para conferir.
    public bool? CidadeConfere { get; set; }

    // Situação da consulta: ENCONTRADO, CEP_NAO_ENCONTRADO, INDISPONIVEL ou SEM_CEP.
    public string SituacaoConsulta { get; set; }
    public string MensagemConsulta { get; set; }

    // Frase pronta para o motorista, montada com os dados do banco e do ViaCEP.
    public string Resumo { get; set; }
}
