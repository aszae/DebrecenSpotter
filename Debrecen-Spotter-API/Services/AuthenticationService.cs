using DebrecenSpotter.Api.Services.Interfaces;
using DebrecenSpotter.Api.Mappings;
using DebrecenSpotter.Api.Repositories.Interfaces;
using DebrecenSpotter.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using DebrecenSpotter.Api.Data.Models;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DebrecenSpotter.Api.Exceptions;

namespace DebrecenSpotter.Api.Services
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IUserRepository _userRepository;
        private readonly IConfiguration _configuration;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly AuthenticationMapper _authenticationMapper;

        public AuthenticationService(IUserRepository userRepository,
            IConfiguration configuration,
            IPasswordHasher<User> passwordHasher,
            AuthenticationMapper authenticationMapper)
        {
            _userRepository = userRepository;
            _configuration = configuration;
            _passwordHasher = passwordHasher;
            _authenticationMapper = authenticationMapper;
        }

        public async Task<AuthenticationResponseDto> RegisterAsync(RegisterRequestDto registerRequestDto)
        {
            var existingUser = await _userRepository.FindUserByNameAsync(registerRequestDto.UserName);
            if (existingUser is not null)
            {
                throw new ConflictException($"Username {registerRequestDto.UserName} is already taken.");
            }
            var user = _authenticationMapper.ToUser(registerRequestDto);
            user.Password = _passwordHasher.HashPassword(user, registerRequestDto.Password);
            await _userRepository.CreateUserAsync(user);

            return _authenticationMapper.ToAuthenticationResponseDto(user, GenerateJwtToken(user), DateTime.UtcNow.AddMinutes(
                int.Parse(_configuration.GetSection("Jwt:ExpirationInMinutes").Value ?? "60")));
        }

        public async Task<AuthenticationResponseDto> LoginAsync(LoginRequestDto loginRequestDto)
        {
            var existingUser = await _userRepository.FindUserByNameAsync(loginRequestDto.UserName);
            if (existingUser is null)
            {
                throw new UnauthorizedAccessException($"Incorrect username or password.");
            }

            var passwordVerificationResult = _passwordHasher.VerifyHashedPassword(existingUser, existingUser.Password, loginRequestDto.Password);
            if (passwordVerificationResult == PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedAccessException("Incorrect username or password.");
            }

            return _authenticationMapper.ToAuthenticationResponseDto(existingUser, GenerateJwtToken(existingUser), DateTime.UtcNow.AddMinutes(
                int.Parse(_configuration.GetSection("Jwt:ExpirationInMinutes").Value ?? "60")));
        }

        private string GenerateJwtToken(User user)
        {
            
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwtSettings["Key"] ?? throw new InvalidOperationException("JWT Key is not configured.")));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new Claim[]
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.UserName),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(int.Parse(jwtSettings["ExpirationInMinutes"] ?? "60")),
                signingCredentials: creds
            );
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}