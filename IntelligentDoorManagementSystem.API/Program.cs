using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using SEP490.SmartGuardAIOfficeAccess.BusinessLogicLayer;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer;
using IntelligentDoorManagementSystem.API.Middlewares;
using Microsoft.EntityFrameworkCore;
using SEP490.SmartGuardAIOfficeAccess.DataAccessLayer.Context;

var builder = WebApplication.CreateBuilder(args);
// Configure Firebase Admin SDK
//var firebaseConfig = builder.Configuration.GetSection("Firebase");
//var serviceAccountFile = firebaseConfig["ServiceAccountFile"];
// Initialize Firebase
//FirebaseApp.Create(new AppOptions()
//{
//    Credential = GoogleCredential.FromFile(serviceAccountFile),
//    ProjectId = firebaseConfig["ProjectId"]
//});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("local"),
        new MySqlServerVersion(new Version(8, 0, 21)),
        mySqlOptions => mySqlOptions
            .EnableRetryOnFailure(
                maxRetryCount: 10,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null)
    )
);

// Add DAL and BLL services
builder.Services.AddDataAccessLayer(builder.Configuration);
builder.Services.AddBusinessLogicLayer(builder.Configuration);

builder.Services.AddControllers();

// Add services to the container.

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandlingMiddleware();

app.UseRouting();

// Cors
app.UseCors();

// Configure the HTTP request pipeline.
app.UseSwagger();
app.UseSwaggerUI();

// Auth
app.UseHttpsRedirection();
app.UseAuthorization();
app.UseAuthentication();

app.MapControllers();

app.Run();