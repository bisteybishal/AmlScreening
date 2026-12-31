using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using AmlScreening.Infrastructure.Persistence;
using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;

namespace AmlScreening.Portal.Api;

internal static class TransactionApi
{
    private const string Scheme = "TransactionBearer";

    public static void AddAuthentication(AuthenticationBuilder authentication, IConfiguration configuration)
    {
        authentication.AddJwtBearer(Scheme, options =>
        {
            options.Authority = configuration["TransactionApi:Authority"];
            options.Audience = configuration["TransactionApi:Audience"];
            options.MapInboundClaims = false;
            options.TokenValidationParameters.RequireSignedTokens = true;
            options.TokenValidationParameters.ValidateIssuer = true;
            options.TokenValidationParameters.ValidateAudience = true;
            options.TokenValidationParameters.ValidateLifetime = true;
        });
    }

    public static void MapTransactionApi(this WebApplication app)
    {
        app.MapPost("/api/transactions", ScreenAsync)
            .RequireAuthorization(policy => policy
                .AddAuthenticationSchemes(Scheme)
                .RequireAuthenticatedUser()
                .RequireClaim("client_id"));
    }

    private static async Task<IResult> ScreenAsync(
        TransactionRequest request,
        ClaimsPrincipal user,
        IDBConnectionFactory connections,
        ILogger<TransactionRequest> logger,
        CancellationToken cancellationToken)
    {
        var clientIds = user.FindAll("client_id").ToArray();
        if (clientIds.Length != 1 || string.IsNullOrWhiteSpace(clientIds[0].Value)
            || clientIds[0].Value.Length > 100)
        {
            return Results.Forbid(authenticationSchemes: [Scheme]);
        }

        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), errors, validateAllProperties: true);
        if (request.Amount <= 0 || request.Amount > 9999999999999999.99m || decimal.Round(request.Amount, 2) != request.Amount)
            errors.Add(new ValidationResult("Amount must be positive and fit decimal(18,2).", [nameof(request.Amount)]));
        if (!string.Equals(request.Currency, "NPR", StringComparison.OrdinalIgnoreCase))
            errors.Add(new ValidationResult("Currency must be NPR.", [nameof(request.Currency)]));
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors
                .SelectMany(error => error.MemberNames.Select(name => (name, error.ErrorMessage!)))
                .GroupBy(error => error.name)
                .ToDictionary(group => group.Key, group => group.Select(error => error.Item2).ToArray()));
        }

        try
        {
            await using var connection = connections.CreateConnection();
            var response = await connection.QuerySingleAsync<TransactionResponse>(new CommandDefinition(
                "dbo.spa_ApiTransaction_ScreenAndSave",
                new
                {
                    ApiUsername = clientIds[0].Value,
                    request.TransactionReference,
                    request.SenderName,
                    request.ReceiverName,
                    request.Amount,
                    request.Currency,
                    request.SenderCountry,
                    request.ReceiverCountry,
                    request.SenderAgent,
                    SenderDateOfBirth = request.SenderDateOfBirth?.ToDateTime(TimeOnly.MinValue),
                    ReceiverDateOfBirth = request.ReceiverDateOfBirth?.ToDateTime(TimeOnly.MinValue),
                    request.SenderAddress,
                    request.ReceiverAddress,
                    request.SenderIdentificationNumber,
                    request.PurposeOfRemittance
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

            var status = response.ResponseCode switch
            {
                "00" => StatusCodes.Status200OK,
                "01" => StatusCodes.Status400BadRequest,
                "02" => StatusCodes.Status409Conflict,
                "04" => StatusCodes.Status403Forbidden,
                "03" or "05" or "06" => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status500InternalServerError
            };
            return Results.Json(response, statusCode: status);
        }
        catch (SqlException exception)
        {
            logger.LogError("Transaction screening database operation failed with SQL error {SqlErrorNumber}.", exception.Number);
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}

internal sealed class TransactionRequest
{
    [Required, StringLength(100)] public string? TransactionReference { get; init; }
    [Required, StringLength(200)] public string? SenderName { get; init; }
    [Required, StringLength(200)] public string? ReceiverName { get; init; }
    public decimal Amount { get; init; }
    [Required, StringLength(3)] public string? Currency { get; init; }
    [Required, StringLength(100)] public string? SenderCountry { get; init; }
    [Required, StringLength(100)] public string? ReceiverCountry { get; init; }
    [Required, StringLength(100)] public string? SenderAgent { get; init; }
    public DateOnly? SenderDateOfBirth { get; init; }
    public DateOnly? ReceiverDateOfBirth { get; init; }
    [StringLength(300)] public string? SenderAddress { get; init; }
    [StringLength(300)] public string? ReceiverAddress { get; init; }
    [StringLength(100)] public string? SenderIdentificationNumber { get; init; }
    [Required, StringLength(200)] public string? PurposeOfRemittance { get; init; }
}

internal sealed class TransactionResponse
{
    public bool Success { get; set; }
    public string ResponseCode { get; set; } = "";
    public string Message { get; set; } = "";
    public string? TransactionReference { get; set; }
    public DateTime BusinessDate { get; set; }
    public decimal? Amount { get; set; }
    public decimal? SenderDailyTotal { get; set; }
    public decimal? ReceiverDailyTotal { get; set; }
    public int? ReceiverDistinctSenders { get; set; }
    public bool? SingleTtrMatched { get; set; }
    public bool? SenderDailyTtrMatched { get; set; }
    public bool? ReceiverDailyTtrMatched { get; set; }
    public bool? TtrMatched { get; set; }
    public bool? PossibleStructuring { get; set; }
    public bool? OfacMatched { get; set; }
    public int? OfacMatchCount { get; set; }
    public string ScreeningStatus { get; set; } = "";
}
