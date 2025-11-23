using ChatApp.Application.DTOs;
using FluentValidation;

namespace ChatApp.Application.Validators;

public class SendMessageDtoValidator : AbstractValidator<SendMessageDto>
{
    public SendMessageDtoValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Message content is required")
            .MaximumLength(1000).WithMessage("Message must not exceed 1000 characters");

        RuleFor(x => x.RoomId)
            .NotEmpty().WithMessage("Room ID is required");
    }
}