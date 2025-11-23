using ChatApp.Application.Commands;
using ChatApp.Application.DTOs;
using ChatApp.Application.Queries;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ChatApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<SendMessageDto> _messageValidator;

    public MessagesController(
        IMediator mediator,
        IValidator<SendMessageDto> messageValidator)
    {
        _mediator = mediator;
        _messageValidator = messageValidator;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MessageDto>>> GetMessages([FromQuery] Guid roomId)
    {
        if (roomId == Guid.Empty)
        {
            return BadRequest(new { error = "Room ID is required" });
        }

        var messages = await _mediator.Send(new GetMessagesQuery(roomId));
        return Ok(messages);
    }

    [HttpPost]
    public async Task<ActionResult<MessageDto>> SendMessage([FromBody] SendMessageDto dto)
    {
        var validationResult = await _messageValidator.ValidateAsync(dto);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.Errors);
        }

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var result = await _mediator.Send(new SendMessageCommand(userId, dto));
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("asynchronously"))
            {
                return Accepted(new { message = "Stock command is being processed" });
            }
            return BadRequest(new { error = ex.Message });
        }
    }
}