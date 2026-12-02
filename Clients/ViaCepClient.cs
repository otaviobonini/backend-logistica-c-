using System.Net.Http.Json;
using System.Text.Json;
using Logistica_API.Dtos;

namespace Logistica_API.Clients;

// CAMADA: Client (integração externa)
// RESPONSABILIDADE: consultar um CEP na API pública do ViaCEP (https://viacep.com.br).
// Nunca lança exceção para quem chama: se o ViaCEP demorar ou falhar, devolve a situação INDISPONIVEL
// e a API continua funcionando. O tempo máximo de espera fica em appsettings.json (ViaCep:TimeoutSegundos).
// SITUAÇÃO: implementado (carta C1, Elo Externo).
public class ViaCepClient
{
    private readonly HttpClient _http;
    private readonly ILogger<ViaCepClient> _logger;

    public ViaCepClient(HttpClient http, ILogger<ViaCepClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<ResultadoConsultaCep> Consultar(string cep)
    {
        try
        {
            using HttpResponseMessage resposta = await _http.GetAsync(cep + "/json/");

            if (!resposta.IsSuccessStatusCode)
            {
                _logger.LogWarning("ViaCEP respondeu {Status} para o CEP {Cep}", (int)resposta.StatusCode, cep);
                return ResultadoConsultaCep.Indisponivel("O ViaCEP respondeu com erro " + (int)resposta.StatusCode);
            }

            ViaCepRespostaDTO corpo = await resposta.Content.ReadFromJsonAsync<ViaCepRespostaDTO>();

            // Para um CEP que não existe, o ViaCEP responde 200 com {"erro": "true"}.
            if (corpo == null || corpo.Erro != null)
            {
                return ResultadoConsultaCep.NaoEncontrado();
            }

            return ResultadoConsultaCep.Encontrado(new EnderecoDTO
            {
                Cep = corpo.Cep,
                Logradouro = corpo.Logradouro,
                Bairro = corpo.Bairro,
                Cidade = corpo.Localidade,
                Uf = corpo.Uf,
                Ddd = corpo.Ddd
            });
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("ViaCEP não respondeu a tempo para o CEP {Cep}", cep);
            return ResultadoConsultaCep.Indisponivel("O ViaCEP não respondeu a tempo");
        }
        catch (Exception e) when (e is HttpRequestException || e is JsonException)
        {
            _logger.LogWarning("Falha ao consultar o CEP {Cep} no ViaCEP: {Erro}", cep, e.Message);
            return ResultadoConsultaCep.Indisponivel("Não foi possível falar com o ViaCEP");
        }
    }
}
