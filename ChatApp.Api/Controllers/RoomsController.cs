using ChatApp.Application.Commands;
using ChatApp.Application.DTOs;
using ChatApp.Application.Queries;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RoomsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IValidator<CreateRoomDto> _roomValidator;

    public RoomsController(
        IMediator mediator,
        IValidator<CreateRoomDto> roomValidator)
    {
        _mediator = mediator;
        _roomValidator = roomValidator;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<RoomDto>>> GetRooms()
    {
        var rooms = await _mediator.Send(new GetRoomsQuery());
        return Ok(rooms);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<RoomDto>> GetRoomById(Guid id)
    {
        var room = await _mediator.Send(new GetRoomByIdQuery(id));
        if (room == null)
        {
            return NotFound();
        }
        return Ok(room);
    }

    [HttpPost]
    public async Task<ActionResult<RoomDto>> CreateRoom([FromBody] CreateRoomDto dto)
    {
        var validationResult = await _roomValidator.ValidateAsync(dto);
        if (!validationResult.IsValid)
        {
            return BadRequest(validationResult.Errors);
        }

        try
        {
            var result = await _mediator.Send(new CreateRoomCommand(dto));
            return CreatedAtAction(nameof(GetRoomById), new { id = result.Id }, result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}