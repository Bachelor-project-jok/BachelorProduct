using BachelorProduct.Contracts.V1;
using BachelorProduct.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;


namespace BachelorProduct.Api.Controllers.v1
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class AuthencationsController : ControllerBase
    {
        private readonly IWorkerGrpcClient _workerGrpcClient;


        public AuthencationsController(IWorkerGrpcClient workerGrpcClient)
        {
            _workerGrpcClient = workerGrpcClient;
        }


        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [ResponseCache(NoStore = true)]
        public async Task<IActionResult> Post(
            [FromBody] LoginRequest request,
            CancellationToken cancellationToken)
        {
            var reply = await _workerGrpcClient.LoginAsync(
                request.Username,
                request.Password,
                cancellationToken);


            return reply.Authenticated
                ? Ok(reply)
                : Unauthorized(reply);
        }
    }
}








