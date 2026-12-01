using System.ComponentModel.DataAnnotations;
namespace NutriLife.Domain.Entities;
public class Administrador : Pessoa { [MaxLength(80)] public string Setor { get; set; } = ""; }
