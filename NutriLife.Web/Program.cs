using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using NutriLife.Data.Context;
using NutriLife.Data.Identity;
using NutriLife.Web.Security;
using NutriLife.Web.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState.Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage)
                ? "Valor inválido ou em formato incorreto." : e.ErrorMessage).ToArray());
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new { mensagem = "Confira os campos informados.", errors });
    };
});
builder.Services.AddHttpClient<OpenFoodFactsService>(client =>
{
    client.BaseAddress = new Uri("https://world.openfoodfacts.org/");
    client.Timeout = TimeSpan.FromSeconds(12);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("NutriLife/0.5 (https://github.com/jalestheprogramer/NutriLife)");
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer",
        Description = "Cole o accessToken recebido em POST /api/auth/login, sem o prefixo Bearer."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
    });
});
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddAuthentication(IdentityConstants.BearerScheme)
    .AddBearerToken(IdentityConstants.BearerScheme, options => options.BearerTokenExpiration = TimeSpan.FromHours(1));
builder.Services.AddAuthorization();
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 10;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<AppDbContext>().AddSignInManager();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    var senha = app.Configuration["DemoSeed:Password"];
    if (!string.IsNullOrWhiteSpace(senha))
        await IdentitySeed.ExecutarAsync(app.Services, senha);
}
// Evita devolver stack traces ou erros do SQL Server ao navegador.
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
    if (feature?.Error is Exception erro)
        app.Logger.LogError(erro, "Falha não tratada no NutriLife. Referência {Referencia}", context.TraceIdentifier);
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { mensagem = "Não foi possível concluir a operação. Tente novamente ou procure o administrador.", referencia = context.TraceIdentifier });
}));
app.UseStatusCodePages(async statusContext =>
{
    var context = statusContext.HttpContext;
    if (!context.Request.Path.StartsWithSegments("/api")) return;
    var mensagem = context.Response.StatusCode switch
    {
        400 => "Dados inválidos. Confira os campos informados.",
        401 => "Autenticação necessária ou sessão expirada.",
        403 => "Você não tem permissão para esta operação.",
        404 => "Registro não encontrado ou fora do seu acesso.",
        409 => "Conflito de dados. Atualize e tente novamente.",
        _ => "Não foi possível concluir a operação."
    };
    await context.Response.WriteAsJsonAsync(new { mensagem });
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
// O bearer do Identity é autocontido: confira o security stamp a cada requisição.
// Contas removidas ou editadas não mantêm acesso até o vencimento do token.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var signIn = context.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
        var user = await signIn.ValidateSecurityStampAsync(context.User);
        if (user is null || !user.Ativo)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { mensagem = "Sessão encerrada ou conta desativada. Entre novamente após a ativação." });
            return;
        }
    }
    await next(context);
});
app.UseAuthorization();
app.MapRazorPages();
app.MapControllers();
app.Run();
