using ChatApp.Application.Commands;
using ChatApp.Application.DTOs;
using ChatApp.Application.Interfaces;
using ChatApp.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ChatApp.Application.Handlers;

public class LoginCommandHandler : IRequestHandler<LoginCommand, AuthResponseDto?>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly ILogger<LoginCommandHandler> _logger;

    public LoginCommandHandler(UserManager<ApplicationUser> userManager,
                               SignInManager<ApplicationUser> signInManager,
                               ITokenService tokenService,
                               ILogger<LoginCommandHandler> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _logger = logger;
    }

    public async Task<AuthResponseDto?> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;

        var user = await _userManager.FindByNameAsync(dto.UserName);
        if (user == null)
        {
            _logger.LogWarning("Login attempt with invalid username: {UserName}", dto.UserName);
            return null;
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            _logger.LogWarning("Login attempt failed for user: {UserName}, Result: {Result}", dto.UserName, result);
            return null;
        }

        var token = _tokenService.GenerateToken(user.Id, user.UserName!);

        _logger.LogInformation("User logged in: {UserName}", user.UserName);

        return new AuthResponseDto(token, user.Id, user.UserName!);
    }
}