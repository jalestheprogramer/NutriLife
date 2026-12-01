using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class PacienteRestricao { public int PacienteId { get; set; } public Paciente Paciente { get; set; } = null!; public int RestricaoAlimentarId { get; set; } public RestricaoAlimentar RestricaoAlimentar { get; set; } = null!; }
