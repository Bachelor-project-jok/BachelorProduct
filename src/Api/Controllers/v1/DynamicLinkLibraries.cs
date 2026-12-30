using BachelorProduct.Api.Services;
using BachelorProduct.Contracts.V1;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.WebSockets;

namespace BachelorProduct.Api.Controllers.v1
{
    [Route("api/[controller]")]
    [ApiController]
    public class DynamicLinkLibraries : ControllerBase
    {
        private readonly IWorkerClient _workerClient;

        public DynamicLinkLibraries(IWorkerClient workerClient)
        {
            _workerClient = workerClient;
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
}
