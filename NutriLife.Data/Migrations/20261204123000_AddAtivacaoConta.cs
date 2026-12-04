using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NutriLife.Data.Migrations;

public partial class AddAtivacaoConta : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // As contas anteriores permanecem ativas. Novos pacientes são criados pendentes pela API.
        migrationBuilder.AddColumn<bool>(name: "Ativo", table: "AspNetUsers", type: "bit", nullable: false, defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Ativo", table: "AspNetUsers");
    }
}
