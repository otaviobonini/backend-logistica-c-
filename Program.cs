using System.Reflection;
using Logistica_API.Clients;
using Logistica_API.Controllers;
using Logistica_API.Mappers;
using Logistica_API.Mensageria;
using Logistica_API.Repositories;
using Logistica_API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opcoes =>
    opcoes.UseNpgsql(builder.Configuration.GetConnectionString("Banco")));

builder.Services.AddScoped<VeiculoRepository>();
builder.Services.AddScoped<MotoristaRepository>();
builder.Services.AddScoped<EntregaRepository>();
builder.Services.AddScoped<AlertaRepository>();

builder.Services.AddScoped<VeiculoMapper>();
builder.Services.AddScoped<MotoristaMapper>();
builder.Services.AddScoped<EntregaMapper>();
builder.Services.AddScoped<AlertaMapper>();

builder.Services.AddScoped<VeiculoService>();
builder.Services.AddScoped<MotoristaService>();
builder.Services.AddScoped<EntregaService>();
builder.Services.AddScoped<AlertaService>();

// Carta C1 (Elo Externo): cliente HTTP do ViaCEP, com endereço e tempo máximo de espera do appsettings.json.
builder.Services.AddHttpClient<ViaCepClient>(cliente =>
{
    cliente.BaseAddress = new Uri(builder.Configuration["ViaCep:UrlBase"]);
    cliente.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("ViaCep:TimeoutSegundos"));
});

// Carta bônus (Mensageiro Interestelar): producer e consumer do RabbitMQ.
builder.Services.Configure<RabbitMqOpcoes>(builder.Configuration.GetSection("RabbitMQ"));
builder.Services.AddSingleton<PublicadorDeEventos>();
builder.Services.AddHostedService<AlertaEntregaConsumer>();

builder.Services.AddControllers(opcoes => opcoes.Filters.Add<ApiExceptionFilter>())
    .ConfigureApiBehaviorOptions(opcoes => opcoes.InvalidModelStateResponseFactory = ApiExceptionFilter.TratarValidacao);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opcoes =>
{
    opcoes.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Logística API",
        Version = "Projeto Final",
        Description = "API para uma transportadora controlar veículos, motoristas e entregas, com as regras R1 a R4. "
            + "Carta C1: CEP de destino conferido no ViaCEP. Carta bônus: alertas gerados por um consumer do RabbitMQ."
    });
    opcoes.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, Assembly.GetExecutingAssembly().GetName().Name + ".xml"));
});

var app = builder.Build();

using (var escopo = app.Services.CreateScope())
{
    escopo.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();
