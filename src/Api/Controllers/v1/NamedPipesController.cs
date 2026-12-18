using BachelorProduct.Contracts.NamedPipes;
using BachelorProduct.Contracts.V1;
using Microsoft.AspNetCore.Mvc;

namespace BachelorProduct.Api.Controllers.v1;

[ApiController]
[Route("api/v1/named-pipes")]
public class NamedPipesController : ControllerBase
{
    private readonly NamedPipeWorkerClient _namedPipeWorkerClient;

    public NamedPipesController(NamedPipeWorkerClient namedPipeWorkerClient)
    {
        _namedPipeWorkerClient = namedPipeWorkerClient;
    }

    [HttpGet("items")]
    [ProducesResponseType(typeof(GetItemsReply), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> GetItems(CancellationToken cancellationToken)
    {
        try
        {
            var reply = await _namedPipeWorkerClient.GetItemsAsync(cancellationToken);
            return Ok(reply);
        }
        catch (Exception exception) when (exception is IOException or TimeoutException)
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
            var reply = await _namedPipeWorkerClient.LoginAsync(
                request.Username,
                request.Password,
                cancellationToken);

            return reply.Authenticated
                ? Ok(reply)
                : Unauthorized(reply);
        }
        catch (Exception exception) when (exception is IOException or TimeoutException)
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
