using BachelorProduct.Api.Services;
using BachelorProduct.Contracts.V1;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Route("api/v1/grpc")]
public class AuthencationsController : ControllerBase
{
    private readonly IWorkerClient _workerGrpcClient;

    public AuthencationsController(IWorkerClient workerGrpcClient)
    {
        _workerGrpcClient = workerGrpcClient;
    }

    [HttpGet("items")]
    [ProducesResponseType(typeof(GetItemsReply), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> GetItems(CancellationToken cancellationToken)
    {
        try
        {
            var reply = await _workerGrpcClient.GetItemsAsync(cancellationToken);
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
            var reply = await _workerGrpcClient.LoginAsync(
                request.Username,
                request.Password,
                cancellationToken);

            return reply.Authenticated
                ? Ok(reply)
                : Unauthorized(reply);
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
