using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class Paciente : Pessoa { public DateOnly Nascimento { get; set; } public ICollection<PacienteRestricao> Restricoes { get; set; } = new List<PacienteRestricao>(); }
