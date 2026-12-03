using Logistica_API.Models;

namespace Logistica_API.Repositories;

// CAMADA: Repository
// RESPONSABILIDADE: acesso à tabela alertas.
// SITUAÇÃO: implementado.
public class AlertaRepository
{
    private readonly AppDbContext _contexto;

    public AlertaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public Alerta Salvar(Alerta alerta)
    {
        _contexto.Alertas.Add(alerta);
        _contexto.SaveChanges();
        return alerta;
    }

    // Usado para não duplicar alerta quando o RabbitMQ entrega a mesma mensagem duas vezes.
    public bool Existe(long entregaId, string tipo)
    {
        return _contexto.Alertas.Any(a => a.EntregaId == entregaId && a.Tipo == tipo);
    }

    public List<Alerta> ListarTodos()
    {
        return _contexto.Alertas.OrderByDescending(a => a.Id).ToList();
    }

    public List<Alerta> ListarDaEntrega(long entregaId)
    {
        return _contexto.Alertas.Where(a => a.EntregaId == entregaId).OrderBy(a => a.Id).ToList();
    }
}
