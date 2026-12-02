namespace Logistica_API.Dtos;

// CAMADA: DTO
// RESPONSABILIDADE: endereço oficial do CEP de destino, como a API devolve.
// SITUAÇÃO: implementado (carta C1, Elo Externo).
public class EnderecoDTO
{
    public string Cep { get; set; }
    public string Logradouro { get; set; }
    public string Bairro { get; set; }
    public string Cidade { get; set; }
    public string Uf { get; set; }
    public string Ddd { get; set; }
}
