using Logistica_API.Dtos;

namespace Logistica_API.Clients;

// CAMADA: Client (integração externa)
// RESPONSABILIDADE: o resultado de uma consulta ao ViaCEP: a situação e, quando achou, o endereço.
// SITUAÇÃO: implementado (carta C1, Elo Externo).
public class ResultadoConsultaCep
{
    public const string ENCONTRADO = "ENCONTRADO";
    public const string CEP_NAO_ENCONTRADO = "CEP_NAO_ENCONTRADO";
    public const string INDISPONIVEL = "INDISPONIVEL";
    public const string SEM_CEP = "SEM_CEP";

    public string Situacao { get; private set; }
    public string Mensagem { get; private set; }
    public EnderecoDTO Endereco { get; private set; }

    public static ResultadoConsultaCep Encontrado(EnderecoDTO endereco)
    {
        return new ResultadoConsultaCep { Situacao = ENCONTRADO, Mensagem = "Endereço confirmado pelo ViaCEP", Endereco = endereco };
    }

    public static ResultadoConsultaCep NaoEncontrado()
    {
        return new ResultadoConsultaCep { Situacao = CEP_NAO_ENCONTRADO, Mensagem = "O ViaCEP não conhece este CEP" };
    }

    public static ResultadoConsultaCep Indisponivel(string motivo)
    {
        return new ResultadoConsultaCep { Situacao = INDISPONIVEL, Mensagem = motivo + "; mostrando só o destino cadastrado" };
    }

    public static ResultadoConsultaCep SemCep()
    {
        return new ResultadoConsultaCep { Situacao = SEM_CEP, Mensagem = "A entrega foi cadastrada sem CEP de destino" };
    }
}
