using HospitalManagement.Data;
using HospitalManagement.GraphQL.Mutations;
using HospitalManagement.GraphQL.Queries;
using HospitalManagement.GraphQL.Subscriptions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// HttpContextAccessor
builder.Services.AddHttpContextAccessor();

// Database
builder.Services.AddDbContext<HospitalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServerConnection")));

builder.Services.AddDbContextFactory<HospitalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServerConnection")),
    ServiceLifetime.Scoped);

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// GraphQL
builder.Services
    .AddGraphQLServer()
    .AddAuthorization()
    .AddQueryType<Query>()
    .AddMutationType<Mutation>()
    .AddSubscriptionType<Subscription>()
    .AddInMemorySubscriptions()
    .AddFiltering()
    .AddSorting();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();
app.MapGraphQL();
// Seed Data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();

    if (!db.Users.Any())
    {
        // Admin user
        db.Users.Add(new HospitalManagement.Models.User
        {
            Username = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            Role = HospitalManagement.Models.UserRole.Admin
        });

        // Doctors
        var doctor1 = new HospitalManagement.Models.Doctor
        {
            FullName = "Dr. John Smith",
            Speciality = HospitalManagement.Models.Speciality.Cardiology,
            LicenseNumber = "LIC001"
        };
        var doctor2 = new HospitalManagement.Models.Doctor
        {
            FullName = "Dr. Sarah Johnson",
            Speciality = HospitalManagement.Models.Speciality.Neurology,
            LicenseNumber = "LIC002"
        };
        var doctor3 = new HospitalManagement.Models.Doctor
        {
            FullName = "Dr. Michael Brown",
            Speciality = HospitalManagement.Models.Speciality.GeneralPractice,
            LicenseNumber = "LIC003"
        };

        db.Doctors.AddRange(doctor1, doctor2, doctor3);
        await db.SaveChangesAsync();

        // Doctor users
        db.Users.AddRange(
            new HospitalManagement.Models.User
            {
                Username = "doctor1",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Doctor123!"),
                Role = HospitalManagement.Models.UserRole.Doctor,
                DoctorId = doctor1.Id
            },
            new HospitalManagement.Models.User
            {
                Username = "receptionist1",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Recept123!"),
                Role = HospitalManagement.Models.UserRole.Receptionist
            }
        );

        await db.SaveChangesAsync();
    }
}
app.Run();