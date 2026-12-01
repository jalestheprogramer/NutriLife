using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using NutriLife.Data.Identity;
using Microsoft.EntityFrameworkCore;
using NutriLife.Domain.Entities;
namespace NutriLife.Data.Context;
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Pessoa> Pessoas => Set<Pessoa>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Nutricionista> Nutricionistas => Set<Nutricionista>();
    public DbSet<Administrador> Administradores => Set<Administrador>();
    public DbSet<Consulta> Consultas => Set<Consulta>();
    public DbSet<AvaliacaoNutricional> Avaliacoes => Set<AvaliacaoNutricional>();
    public DbSet<MedicaoCorporal> Medicoes => Set<MedicaoCorporal>();
    public DbSet<PlanoAlimentar> Planos => Set<PlanoAlimentar>();
    public DbSet<Refeicao> Refeicoes => Set<Refeicao>();
    public DbSet<CategoriaAlimento> Categorias => Set<CategoriaAlimento>();
    public DbSet<Alimento> Alimentos => Set<Alimento>();
    public DbSet<Nutriente> Nutrientes => Set<Nutriente>();
    public DbSet<AlimentoNutriente> AlimentosNutrientes => Set<AlimentoNutriente>();
    public DbSet<ItemRefeicao> ItensRefeicao => Set<ItemRefeicao>();
    public DbSet<MetaNutricional> Metas => Set<MetaNutricional>();
    public DbSet<RestricaoAlimentar> Restricoes => Set<RestricaoAlimentar>();
    public DbSet<PacienteRestricao> PacientesRestricoes => Set<PacienteRestricao>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<ApplicationUser>().HasOne(x => x.Pessoa).WithOne()
            .HasForeignKey<ApplicationUser>(x => x.PessoaId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Pessoa>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Consulta>().HasOne(x => x.Avaliacao).WithOne(x => x.Consulta).HasForeignKey<AvaliacaoNutricional>(x => x.ConsultaId);
        b.Entity<AlimentoNutriente>().HasKey(x => new { x.AlimentoId, x.NutrienteId });
        b.Entity<PacienteRestricao>().HasKey(x => new { x.PacienteId, x.RestricaoAlimentarId });
        b.Entity<Alimento>().HasIndex(x => x.CodigoBarras).IsUnique().HasFilter("[CodigoBarras] IS NOT NULL");
        foreach (var entity in b.Model.GetEntityTypes().Where(e => e.ClrType.Namespace == typeof(Pessoa).Namespace))
        {
            foreach (var fk in entity.GetForeignKeys()) fk.DeleteBehavior = DeleteBehavior.Restrict;
            foreach (var p in entity.GetProperties().Where(p => p.ClrType == typeof(decimal))) { p.SetPrecision(12); p.SetScale(4); }
        }
        b.Entity<CategoriaAlimento>().HasData(new CategoriaAlimento { Id = 1, Nome = "Cereais" }, new CategoriaAlimento { Id = 2, Nome = "Carnes" });
        b.Entity<Alimento>().HasData(new Alimento { Id = 1, Nome = "Arroz cozido", EnergiaKcalPor100g = 130m, CategoriaAlimentoId = 1 }, new Alimento { Id = 2, Nome = "Frango", EnergiaKcalPor100g = 165m, CategoriaAlimentoId = 2 });
        b.Entity<Nutriente>().HasData(new Nutriente { Id = 1, Nome = "Proteína", Unidade = "g" });
    }
}
