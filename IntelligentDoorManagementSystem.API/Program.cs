using System.Text;
using System.Text.Json.Serialization;
using BusinessLogicLayer.ServiceContracts;
using FluentValidation.AspNetCore;
using Hangfire;
using Hangfire.MemoryStorage;
using IntelligentDoorManagementSystem.API.Middlewares;
using IntelligentDoorManagementSystem.API.OperationFilters;
using IntelligentDoorManagementSystem.API.SignalR;
using IntelligentDoorManagementSystem.API.TransformOutbound;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using QuestPDF.Infrastructure;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;
using StackExchange.Redis;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Entities.Momo;
using IntelligentDoorManagementSystem.API.Hubs;
using Hangfire.Dashboard;
using IntelligentDoorManagementSystem.API.Services;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["RedisServer"];
    options.ConfigurationOptions = new StackExchange.Redis.ConfigurationOptions
    {
        ConnectTimeout = 500,
        SyncTimeout = 1000,
        ResponseTimeout = 1000,
        ConnectRetry = 1,
        AbortOnConnectFail = false
    };
});

#region Register Background Service

builder.Services.AddHostedService<TrainingNotificationService>();

#endregion

// HangFire
builder.Services.AddHangfire(config => { config.UseMemoryStorage(); });
builder.Services.AddHangfireServer();

// Add DAL and BLL services
builder.Services.AddDataAccessLayer(builder.Configuration);
builder.Services.AddBusinessLogicLayer(builder.Configuration);
builder.Services.AddSignalR()
    .AddJsonProtocol(options => { options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()); });

builder.Services.AddControllers(options =>
    {
        options.Conventions.Add(
            new RouteTokenTransformerConvention(new SlugifyParameterTransformer())
        );
    })
    .AddJsonOptions(options => { options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()); });

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
// Connect MoMoAPI
builder.Services.Configure<MomoOption>(builder.Configuration.GetSection("MomoAPI"));
// Configure JWT authentication
var jwtSettings = builder.Configuration.GetSection("JWT");
var mobileSettings = builder.Configuration.GetSection("Mobile");
var webSecretKey = Encoding.UTF8.GetBytes(jwtSettings.GetValue<string>("SecretKey"));
var mobileSecretKey = Encoding.UTF8.GetBytes(mobileSettings.GetValue<string>("SecretKey"));

builder
    .Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuers = new[]
            {
                jwtSettings.GetValue<string>("ValidIssuer"),
                mobileSettings.GetValue<string>("ValidIssuer")
            },
            ValidAudiences = new[]
            {
                jwtSettings.GetValue<string>("ValidAudience"),
                mobileSettings.GetValue<string>("ValidAudience")
            },
            IssuerSigningKeys = new List<SecurityKey>
            {
                new SymmetricSecurityKey(webSecretKey),
                new SymmetricSecurityKey(mobileSecretKey)
            },
            RoleClaimType = "r",
            NameClaimType = "uid"
        };
    });
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Please enter your token with this format: ''Bearer YOUR_TOKEN''",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        BearerFormat = "JWT",
        Scheme = "bearer"
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Name = "Bearer",
                In = ParameterLocation.Header,
                Reference = new OpenApiReference
                {
                    Id = "Bearer",
                    Type = ReferenceType.SecurityScheme
                }
            },
            new List<string>()
        }
    });
    options.MapType<TimeSpan>(() => new OpenApiSchema
    {
        Type = "string",
        Example = new OpenApiString("00:00:00")
    });
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Smart AI Door API", Version = "v1" });
    options.OperationFilter<GenericResponseTypeOperationFilter>();
});

//FluentValidations
builder.Services.AddFluentValidationAutoValidation();

// Configure Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var env = builder.Environment.EnvironmentName;
    var connectionString = env.Equals("Production", StringComparison.OrdinalIgnoreCase)
        ? builder.Configuration.GetConnectionString("production")
        : builder.Configuration.GetConnectionString("local");

    Console.WriteLine($"Using database connection for environment: {env}");

    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 0, 21)),
        mySqlOptions => mySqlOptions
            .EnableRetryOnFailure(
                maxRetryCount: 10,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null)
            .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
    );
});

#region Config Cors

builder.Services.AddCors(p =>
    p.AddPolicy(
        "corspolicy",
        build =>
        {
            build.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    )
);

#endregion

// Redis
var redisServerConfig = builder.Configuration["RedisServer"];

builder.Services.AddSingleton<IConnectionMultiplexer>(provider =>
{
    var options = ConfigurationOptions.Parse(redisServerConfig);
    options.AbortOnConnectFail = false;
    options.ConnectTimeout = 10000;
    options.SyncTimeout = 10000;
    return ConnectionMultiplexer.Connect(options);
});
try
{
    var redis = ConnectionMultiplexer.Connect(redisServerConfig);
    Console.WriteLine("Redis connected successfully.");
}
catch (Exception ex)
{
    Console.WriteLine($"Error connecting to Redis: {ex.Message}");
}

var app = builder.Build();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new AllowAllConnectionsFilter() }
});

RecurringJob.AddOrUpdate<INotificationService>(
    "check-subscription-expirations",
    service => service.CheckSubscriptionExpirationsAsync(),
    Cron.Daily(1, 0)
);

app.UseExceptionHandlingMiddleware();

app.UseRouting();

// Cors
app.UseCors("corspolicy");

// SignalR
app.MapHub<AccessLogHub>("/accessLogHub");
app.MapHub<AITrainingHub>("/ai-training-hub");
app.MapHub<ModelUpdateHub>("/hubs/modelupdate");

// Configure the HTTP request pipeline.
app.UseSwagger();
app.UseSwaggerUI();

// Auth
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

#region AllowAllConnectionsFilter

public class AllowAllConnectionsFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        // In production, restrict access to admins only
        return true;
    }
}

#endregion