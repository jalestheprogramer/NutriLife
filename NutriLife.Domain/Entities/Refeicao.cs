using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class Refeicao { public int Id { get; set; } public int PlanoAlimentarId { get; set; } public PlanoAlimentar PlanoAlimentar { get; set; } = null!; [Required, MaxLength(80)] public string Nome { get; set; } = ""; public ICollection<ItemRefeicao> Itens { get; set; } = new List<ItemRefeicao>(); public decimal CalcularEnergia() => Itens.Sum(x => x.Alimento.CalcularEnergia(x.Gramas)); }
