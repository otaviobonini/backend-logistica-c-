using Logistica_API.Clients;
using Logistica_API.Dtos;
using Logistica_API.Models;

namespace Logistica_API.Mappers;

// CAMADA: Mapper
// RESPONSABILIDADE: converter DTO em Entrega e Entrega em DTO, e montar a ficha de destino (carta C1).
// SITUAÇÃO: implementado.
public class EntregaMapper
{
    private readonly VeiculoMapper _veiculoMapper;
    private readonly MotoristaMapper _motoristaMapper;

    public EntregaMapper(VeiculoMapper veiculoMapper, MotoristaMapper motoristaMapper)
    {
        _veiculoMapper = veiculoMapper;
        _motoristaMapper = motoristaMapper;
    }

    public Entrega ParaEntidade(EntregaRequestDTO dto, Veiculo veiculo, Motorista motorista)
    {
        return new Entrega
        {
            Descricao = dto.Descricao,
            Destino = dto.Destino,
            CepDestino = string.IsNullOrWhiteSpace(dto.CepDestino) ? null : dto.CepDestino.Replace("-", ""),
            PesoKg = dto.PesoKg,
            Veiculo = veiculo,
            Motorista = motorista
        };
    }

    public EntregaResponseDTO ParaResposta(Entrega entrega)
    {
        return new EntregaResponseDTO
        {
            Id = entrega.Id,
            Descricao = entrega.Descricao,
            Destino = entrega.Destino,
            CepDestino = entrega.CepDestino,
            PesoKg = entrega.PesoKg,
            DataSaida = entrega.DataSaida,
            DataConclusao = entrega.DataConclusao,
            EmAndamento = entrega.DataConclusao == null,
            Veiculo = _veiculoMapper.ParaResposta(entrega.Veiculo),
            Motorista = _motoristaMapper.ParaResposta(entrega.Motorista)
        };
    }

    public DestinoEntregaResponseDTO ParaDestino(Entrega entrega, ResultadoConsultaCep consulta, bool? cidadeConfere)
    {
        return new DestinoEntregaResponseDTO
        {
            EntregaId = entrega.Id,
            Descricao = entrega.Descricao,
            PesoKg = entrega.PesoKg,
            EmAndamento = entrega.DataConclusao == null,
            PlacaVeiculo = entrega.Veiculo.Placa,
            NomeMotorista = entrega.Motorista.Nome,
            DestinoCadastrado = entrega.Destino,
            CepDestino = entrega.CepDestino,
            EnderecoOficial = consulta.Endereco,
            CidadeConfere = cidadeConfere,
            SituacaoConsulta = consulta.Situacao,
            MensagemConsulta = consulta.Mensagem,
            Resumo = MontarResumo(entrega, consulta.Endereco)
        };
    }

    private static string MontarResumo(Entrega entrega, EnderecoDTO endereco)
    {
        string carga = "Levar " + entrega.PesoKg + " kg (" + entrega.Descricao + ")";
        string equipe = ", no veículo " + entrega.Veiculo.Placa + ", com " + entrega.Motorista.Nome + ".";

        if (endereco == null)
        {
            return carga + " para " + entrega.Destino + equipe;
        }

        string logradouro = string.IsNullOrWhiteSpace(endereco.Logradouro) ? "" : endereco.Logradouro + ", ";
        string bairro = string.IsNullOrWhiteSpace(endereco.Bairro) ? "" : endereco.Bairro + ", ";
        return carga + " para " + logradouro + bairro + endereco.Cidade + "/" + endereco.Uf
            + ", CEP " + endereco.Cep + equipe;
    }
}
