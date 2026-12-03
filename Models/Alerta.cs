using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Logistica_API.Models;

// CAMADA: Model
// RESPONSABILIDADE: um alerta operacional sobre uma entrega (carga no limite, CNH perto de vencer).
// Quem cria os alertas é o consumer do RabbitMQ, depois que a entrega já foi registrada (carta bônus).
// SITUAÇÃO: pronta.
[Table("alertas")]
public class Alerta
{
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [MaxLength(30)]
    [Column("tipo")]
    public string Tipo { get; set; }

    [Required]
    [MaxLength(255)]
    [Column("mensagem")]
    public string Mensagem { get; set; }

    [Column("criado_em")]
    public DateTime CriadoEm { get; set; }

    [Column("entrega_id")]
    public long EntregaId { get; set; }

    [DeleteBehavior(DeleteBehavior.Cascade)]
    public Entrega Entrega { get; set; }
}
