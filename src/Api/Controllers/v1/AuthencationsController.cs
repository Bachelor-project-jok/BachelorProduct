using BachelorProduct.Api.Services;
using BachelorProduct.Contracts.V1;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Route("api/v1")]
public class AuthencationsController : ControllerBase
{
    private readonly IWorkerClient _workerClient;
    private readonly JwtService _jwtService;
    private readonly UserService _userService;

    public AuthencationsController(
        IWorkerClient workerGrpcClient,
        JwtService jwtService,
        UserService userService)
    {
        _workerClient = workerGrpcClient;
        _jwtService = jwtService;
        _userService = userService;
    }

    [HttpGet("items")]
    //[Authorize]
    [ProducesResponseType(typeof(GetItemsReply), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> GetItems(CancellationToken cancellationToken)
    {
        try
        {
            var reply = await _workerClient.GetItemsAsync(cancellationToken);
            return Ok(reply);
        }
        catch (RpcException exception) when (exception.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            return WorkerUnavailable(exception);
        }
    }

    [HttpPost("authencations")]
    [ProducesResponseType(typeof(LoginReply), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(LoginReply), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Authencations(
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
                await _userService.SaveUserIfNewAsync(
                    reply.UserId,
                    request.Username,
                    reply.Email,
                    cancellationToken);

                string token = _jwtService.GenerateJwtToken(reply.UserId, request.Username);
                return Ok(new { reply, token });
            }
            return Unauthorized(reply);
        }
        catch (RpcException exception) when (exception.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            return WorkerUnavailable(exception);
        }
    }

    private ObjectResult WorkerUnavailable(Exception exception) =>
        StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            title = "Worker unavailable",
            detail = exception.Message,
            status = StatusCodes.Status503ServiceUnavailable
        });
}
