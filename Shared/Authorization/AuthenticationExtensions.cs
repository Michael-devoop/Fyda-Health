using System.Text;
using FaydHealth.Api.Configuration;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PharmServices = FaydaHealth.Pharmacy.Services;
using RxServices = FaydaHealth.Prescriptions.Services;

namespace FaydHealth.Api.Shared.Authorization;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddFydaHealthAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtIssuer = configuration["Jwt:Issuer"];
        var jwtAudience = configuration["Jwt:Audience"];
        var jwtSigningKey = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(jwtIssuer) ||
            string.IsNullOrWhiteSpace(jwtAudience) ||
            string.IsNullOrWhiteSpace(jwtSigningKey) ||
            Encoding.UTF8.GetByteCount(jwtSigningKey) < 32)
        {
            throw new InvalidOperationException("Configure Jwt:Issuer, Jwt:Audience, and a Jwt:SigningKey of at least 32 bytes using environment variables or user secrets.");
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtIssuer,
                    ValidateAudience = true,
                    ValidAudience = jwtAudience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey)),
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = "sub",
                    RoleClaimType = "role"
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        if (string.Equals(
                                context.Principal?.FindFirst("token_type")?.Value,
                                "refresh",
                                StringComparison.Ordinal))
                        {
                            context.Fail("Refresh tokens cannot be used as access tokens.");
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddFydaHealthAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.Staff, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Staff));
            options.AddPolicy(AuthorizationPolicies.Patient, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Patient));

            // Pharmacy module permission policies (registered here because the module's
            // route attributes reference them by name).
            options.AddPolicy(PharmServices.PharmacyPermissions.DrugsRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Doctor, AuthorizationRoles.Pharmacist, AuthorizationRoles.Admin));
            options.AddPolicy(PharmServices.PharmacyPermissions.DrugsManage, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Admin));
            options.AddPolicy(PharmServices.PharmacyPermissions.DrugsStock, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Pharmacist, AuthorizationRoles.Admin));

            // Prescription module permission policies (route attributes reference them by name).
            options.AddPolicy(RxServices.PrescriptionPermissions.PrescriptionsWrite, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Doctor));
            options.AddPolicy(RxServices.PrescriptionPermissions.PrescriptionsRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Doctor, AuthorizationRoles.Pharmacist));
            options.AddPolicy(RxServices.PrescriptionPermissions.PrescriptionsCancel, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Doctor));
            options.AddPolicy(RxServices.PrescriptionPermissions.WorklistRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Pharmacist));
            options.AddPolicy(RxServices.PrescriptionPermissions.DispenseCreate, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Pharmacist));
            options.AddPolicy(RxServices.PrescriptionPermissions.DispenseRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Pharmacist, AuthorizationRoles.Doctor));
            options.AddPolicy(RxServices.PrescriptionPermissions.ScheduleWrite, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationRoles.Pharmacist, AuthorizationRoles.Doctor));
        });

        return services;
    }
}
