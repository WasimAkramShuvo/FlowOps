using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.Authentication;
using FlowOps.Infrastructure.Authentication;
using FlowOps.Integration.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace FlowOps.Integration.Tests.Controllers;

public class AuthControllerTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private const string ValidPassword = "FlowOpsTest123!";

    public AuthControllerTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static RegisterRequest CreateRegisterRequest()
    {
        return new RegisterRequest
        {
            Email = $"member-{Guid.NewGuid():N}@flowops.local",
            Password = ValidPassword,
            ConfirmPassword = ValidPassword
        };
    }

    [Fact]
    public async Task Register_Should_Return_Ok_When_Request_Is_Valid()
    {
        // Arrange
        var request = CreateRegisterRequest();

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.UserId);
        Assert.Equal(request.Email, result.Email);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.True(result.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Register_Should_Return_BadRequest_When_Email_Already_Exists()
    {
        // Arrange
        var request = CreateRegisterRequest();

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_Should_Return_BadRequest_When_Password_Is_Invalid()
    {
        // Arrange
        var request = CreateRegisterRequest();

        request.Password = "123";
        request.ConfirmPassword = "123";

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_Should_Return_BadRequest_When_Passwords_Do_Not_Match()
    {
        // Arrange
        var request = CreateRegisterRequest();

        request.ConfirmPassword = "DifferentPassword123!";

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_Should_Assign_Default_Member_Role()
    {
        // Arrange
        var request = CreateRegisterRequest();

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(result);
        Assert.Contains(RoleNames.Member, result.Roles);
        Assert.Single(result.Roles);
    }

    [Fact]
    public async Task Login_Should_Return_Ok_When_Credentials_Are_Valid()
    {
        // Arrange
        var request = CreateRegisterRequest();

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        Assert.Equal(
            HttpStatusCode.OK,
            registerResponse.StatusCode);

        var registeredUser = await registerResponse.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(registeredUser);

        var loginRequest = new
        {
            Email = request.Email,
            Password = request.Password
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login", loginRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(result);
        Assert.Equal(registeredUser.UserId, result.UserId);
        Assert.Equal(request.Email, result.Email);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Contains(RoleNames.Member, result.Roles);
    }

    [Fact]
    public async Task Login_Should_Return_Unauthorized_When_Password_Is_Incorrect()
    {
        // Arrange
        var request = CreateRegisterRequest();

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        Assert.Equal(
            HttpStatusCode.OK,
            registerResponse.StatusCode);

        var loginRequest = new
        {
            Email = request.Email,
            Password = "WrongPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login", loginRequest);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_Should_Return_Unauthorized_When_User_Does_Not_Exist()
    {
        // Arrange
        var loginRequest = new
        {
            Email = $"unknown-{Guid.NewGuid():N}@flowops.local",
            Password = ValidPassword
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login", loginRequest);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Register_Should_Return_Valid_Jwt_Token()
    {
        // Arrange
        var request = CreateRegisterRequest();

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(result);

        var settings = _factory.Services
            .GetRequiredService<IOptions<JwtSettings>>()
            .Value;

        var tokenHandler = new JwtSecurityTokenHandler();

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,

            ValidateAudience = true,
            ValidAudience = settings.Audience,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(settings.SecretKey)),

            RequireSignedTokens = true,
            RequireExpirationTime = true,

            ValidAlgorithms = new[]
            {
                SecurityAlgorithms.HmacSha256
            },

            ClockSkew = TimeSpan.Zero
        };

        var principal = tokenHandler.ValidateToken(
            result.AccessToken,
            validationParameters,
            out var validatedToken);

        Assert.NotNull(validatedToken);
        Assert.True(principal.Identity?.IsAuthenticated == true);
        Assert.True(principal.IsInRole(RoleNames.Member));
    }
}