using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Commands;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Models;
using Nullref.ShiftMarketplace.DataStorage.Services.Core.Features.User.Queries;

namespace Nullref.ShiftMarketplace.WebsiteApi.Controllers;

[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Staff, clinician and approver accounts")]
public class UserController : AppControllerBase
{
    public UserController(ILoggerFactory loggerFactory, IMediator mediator)
        : base(loggerFactory, mediator)
    {
    }

    internal const string ControllerMainPath = "user";

    [HttpGet]
    [HasPermission(PermissionConstants.UserView)]
    [SwaggerOperation(Summary = "List accounts")]
    public async Task<ActionResult<List<UserModel>>> GetUsers()
        => Ok(await _mediator.Send(new ListUserQuery()));

    [HttpPost]
    [HasPermission(PermissionConstants.UserManage)]
    [SwaggerOperation(Summary = "Create an account")]
    public async Task<ActionResult<UserModel>> CreateUser([FromBody, Required] CreateUserModel model)
        => CreatedModel(await _mediator.Send(new CreateUserCommand(model)));

    [HttpPut($"{{{nameof(userId)}:guid}}")]
    [HasPermission(PermissionConstants.UserManage)]
    [SwaggerOperation(Summary = "Update an account (name, role, active, or a new password)")]
    public async Task<ActionResult<UserModel>> UpdateUser([FromRoute, Required] Guid userId, [FromBody, Required] UpdateUserModel model)
        => Ok(await _mediator.Send(new UpdateUserCommand(userId, model)));
}
