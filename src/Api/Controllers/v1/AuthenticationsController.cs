using BachelorProduct.Api.Services;
using BachelorProduct.Api.Services.TokenServices;
using BachelorProduct.Contracts.V1;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.WebSockets;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthenticationsController : ControllerBase
{
    private readonly IWorkerClient _workerClient;
    private readonly JwtService _jwtService;
    private readonly ITokenBlacklist _tokenBlacklist;
    private readonly IConfiguration _configuration;

    public AuthenticationsController(
        IWorkerClient workerGrpcClient,
        JwtService jwtService,
        ITokenBlacklist tokenBlacklist,
        IConfiguration configuration)
    {
        _workerClient = workerGrpcClient;
        _jwtService = jwtService;
        _tokenBlacklist = tokenBlacklist;
        _configuration = configuration;
    }

    [HttpGet("cars")]
    [Authorize]
    [ProducesResponseType(typeof(GetCarsReply), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetCars(CancellationToken cancellationToken)
    {
        try
        {
            var reply = await _workerClient.GetCarsAsync(cancellationToken);
            return Ok(reply);
        }
        catch (Exception exception) when (IsWorkerUnavailable(exception))
        {
            return WorkerUnavailable(exception);
        }
    }
    [HttpGet("users")]
    [Authorize]
    [ProducesResponseType(typeof(GetUsersReply), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        try
        {
            var reply = await _workerClient.GetUsersAsync(cancellationToken);
            return Ok(reply);
        }
        catch (Exception exception) when (IsWorkerUnavailable(exception))
        {
            return WorkerUnavailable(exception);
        }
    }

    [HttpPost("tokens")]
    [ProducesResponseType(typeof(LoginReply), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(LoginReply), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var reply = await _workerClient.LoginAsync(
                request.Username,
                request.Password,
                cancellationToken);
            bool isAuthenticated = reply.Authenticated;
            if (isAuthenticated)
            {
                bool isAdmin = reply.UserId == _configuration.GetValue<int>("Admin:UserId");
                string token = _jwtService.GenerateJwtToken(reply.UserId, request.Username, isAdmin);
                return Ok(new { reply, token });
            }
            return Unauthorized(reply);
        }
        catch (Exception exception) when (IsWorkerUnavailable(exception))
        {
            return WorkerUnavailable(exception);
        }
    }

    // Having JWT id as url parameter seems waistfull. howerver using /auth/logout contravene REST naming conventions by expressing operations/processes rather than resources
    [Authorize]
    [HttpPost("tokens/{jwtId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Logout(string jwtId)
    {
        // Get ID from token jti claim
        var tokenJti = User.FindFirst("jti")?.Value;

        // Ensure URL parameter Id matched Id in token
        if (tokenJti == null || tokenJti != jwtId)
            return Forbid();

        var expiryClaim = User.FindFirst("exp")?.Value;
        if (expiryClaim == null || !long.TryParse(expiryClaim, out var exp))
            return BadRequest(new { message = "Token expiry claim is missing or invalid." });

        var expiry = DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime;
        await _tokenBlacklist.RevokeAsync(tokenJti, expiry);

        return Ok(new { message = "Logged out successfully." });
    }

    private ObjectResult WorkerUnavailable(Exception exception) =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            title = "Worker unavailable",
            detail = exception.Message,
            status = StatusCodes.Status503ServiceUnavailable
        });

    private static bool IsWorkerUnavailable(Exception exception) =>
        exception is RpcException { StatusCode: Grpc.Core.StatusCode.Unavailable }
            or WebSocketException
            or TimeoutException
            or IOException;
}
