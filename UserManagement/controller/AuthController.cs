using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using UserManagementAPI.Models;
using UserManagementAPI.Services;

namespace UserManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;

        public AuthController(IConfiguration config)
        {
            _config = config;
        }

        // =========================
        // LOGIN
        // =========================
        [AllowAnonymous]
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email))
                return BadRequest(new { error = "Email is required" });

            var user = GetUserByEmail(request.Email);

            if (user == null)
                return Unauthorized(new { error = "Invalid credentials" });

            var jwtKey = _config["Jwt:Key"]!;
            var jwtIssuer = _config["Jwt:Issuer"]!;
            var jwtAudience = _config["Jwt:Audience"]!;

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Name ?? string.Empty),
                new Claim(ClaimTypes.Role, user.AccessLevel),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expires = DateTime.UtcNow.AddHours(1);

            var token = new JwtSecurityToken(
                issuer: jwtIssuer,
                audience: jwtAudience,
                claims: claims,
                expires: expires,
                signingCredentials: creds
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            return Ok(new
            {
                token = tokenString,
                expires
            });
        }

        // =========================
        // LOGOUT (BLACKLIST TOKEN)
        // =========================
        [Authorize]
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            var authHeader = Request.Headers["Authorization"].ToString();

            if (string.IsNullOrWhiteSpace(authHeader) ||
                !authHeader.StartsWith("Bearer "))
                return BadRequest("Token missing");

            var token = authHeader["Bearer ".Length..].Trim();

            var handler = new JwtSecurityTokenHandler();

            if (!handler.CanReadToken(token))
                return BadRequest("Invalid token format");

            TokenBlacklistService.Revoke(token);

            return Ok(new { message = "Logged out successfully" });
        }

        // =========================
        // USER LOOKUP (IN-MEMORY)
        // =========================
        private User? GetUserByEmail(string email)
        {
            var usersField = typeof(UsersController)
                .GetField("_users",
                    BindingFlags.NonPublic |
                    BindingFlags.Static);

            if (usersField == null)
                return null;

            var users = usersField.GetValue(null) as List<User>;

            return users?.Find(u =>
                string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
        }

        public class LoginRequest
        {
            public string Email { get; set; } = string.Empty;
        }
    }
}