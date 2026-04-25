using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.Models;

namespace UserManagementAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        public class UserPatchRequest
        {
            public string? Name { get; set; }
            public string? Email { get; set; }
            public string? AccessLevel { get; set; }
        }

        private static readonly List<User> _users = new()
        {
            new User { Id = 1, Name = "John Doe", Email = "admin@gmail.com", AccessLevel = "Admin" },
            new User { Id = 2, Name = "Jane Smith", Email = "jane@example.com", AccessLevel = "User" }
        };

        private static readonly EmailAddressAttribute EmailValidator = new();

        // =========================
        // JWT HELPERS
        // =========================
        private int? CurrentUserId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : null;

        private string CurrentRole =>
            User.FindFirstValue(ClaimTypes.Role) ?? "User";

        private bool IsAdmin =>
            User.IsInRole("Admin");

        // =========================
        // GET ALL USERS
        // =========================
        [HttpGet]
        public IActionResult GetUsers()
        {
            if (IsAdmin)
                return Ok(_users);

            var user = _users.FirstOrDefault(u => u.Id == CurrentUserId);
            return user == null ? NotFound() : Ok(new[] { user });
        }

        // =========================
        // GET USER BY ID
        // =========================
        [HttpGet("{id}")]
        public IActionResult GetUser(int id)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            if (!IsAdmin && CurrentUserId != id)
                return Forbid();

            return Ok(user);
        }

        // =========================
        // CREATE USER
        // =========================
        [AllowAnonymous]
        [HttpPost]
        public IActionResult PostUser(User user)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (_users.Any(u => u.Email.Equals(user.Email, StringComparison.OrdinalIgnoreCase)))
                return BadRequest("User already exists");

            user.Id = _users.Count + 1;
            user.AccessLevel = "User";

            _users.Add(user);

            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
        }

        // =========================
        // PATCH USER (FINAL LOGIC)
        // =========================
        [HttpPatch("{id}")]
        public IActionResult PatchUser(int id, UserPatchRequest updatedUser)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            if (updatedUser == null)
                return BadRequest("Request body required");

            bool hasName = !string.IsNullOrWhiteSpace(updatedUser.Name);
            bool hasEmail = !string.IsNullOrWhiteSpace(updatedUser.Email);
            bool hasAccess = !string.IsNullOrWhiteSpace(updatedUser.AccessLevel);

            // =========================
            // ADMIN LOGIC
            // =========================
            if (IsAdmin)
            {
                // Admin CAN update name/email for anyone
                if (hasName)
                    user.Name = updatedUser.Name;

                if (hasEmail)
                {
                    if (!EmailValidator.IsValid(updatedUser.Email))
                        return BadRequest("Invalid email");

                    user.Email = updatedUser.Email;
                }

                // Role update rules
                if (hasAccess)
                {
                    var newRole = updatedUser.AccessLevel!.Trim();

                    if (newRole != "Admin" && newRole != "User")
                        return BadRequest("AccessLevel must be Admin or User.");

                    //  cannot change own role
                    if (user.Id == CurrentUserId)
                        return BadRequest("Admin cannot change their own role.");

                    //  cannot demote other admins
                    if (user.AccessLevel == "Admin" && newRole != "Admin")
                        return BadRequest("Admin users cannot be demoted.");

                    user.AccessLevel = newRole;
                }

                return NoContent();
            }

            // =========================
            // USER LOGIC
            // =========================

            if (user.Id != CurrentUserId)
                return Forbid("Users cannot modify AccessLevel.");

            if (hasAccess)
                return BadRequest("Users cannot modify AccessLevel.");

            if (!hasName && !hasEmail)
                return BadRequest("At least one field must be provided.");

            if (hasEmail && !EmailValidator.IsValid(updatedUser.Email))
                return BadRequest("Invalid email");

            if (hasName)
                user.Name = updatedUser.Name;

            if (hasEmail)
                user.Email = updatedUser.Email;

            return NoContent();
        }

        // =========================
        // DELETE USER
        // =========================
        [HttpDelete("{id}")]
        public IActionResult DeleteUser(int id)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user == null) return NotFound();

            if (user.Id == CurrentUserId)
                _users.Remove(user);
            return BadRequest("Users can Only delete themselves.");
        }
    }
}