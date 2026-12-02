namespace Logistica_API.Dtos;

// CAMADA: DTO
// RESPONSABILIDADE: o JSON que o ViaCEP devolve (só os campos que a API usa).
// SITUAÇÃO: implementado (carta C1, Elo Externo).
public class ViaCepRespostaDTO
{
    public string Cep { get; set; }
    public string Logradouro { get; set; }
    public string Bairro { get; set; }
    public string Localidade { get; set; }
    public string Uf { get; set; }
    public string Ddd { get; set; }

    // Só aparece quando o CEP não existe. O ViaCEP já mandou como texto ("true") e como booleano (true),
    // por isso o tipo é object: basta saber se veio preenchido.
    public object Erro { get; set; }
}
