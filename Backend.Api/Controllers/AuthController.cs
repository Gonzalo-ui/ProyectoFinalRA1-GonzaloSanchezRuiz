using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace Backend.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly string _usersFile = "users_memory.json";

        public AuthController(IConfiguration config)
        {
            _config = config;
        }

        public class LoginRequest
        {
            public string? Usuario { get; set; }
            public string? Username { get; set; }
            public string Password { get; set; } = string.Empty;
        }

        public class UserRecord
        {
            public string Username { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string Role { get; set; } = "User";
        }

        private List<UserRecord> LoadUsers()
        {
            if (!System.IO.File.Exists(_usersFile)) return new List<UserRecord>();
            var json = System.IO.File.ReadAllText(_usersFile);
            return JsonSerializer.Deserialize<List<UserRecord>>(json) ?? new List<UserRecord>();
        }

        private void SaveUsers(List<UserRecord> users)
        {
            var json = JsonSerializer.Serialize(users, new JsonSerializerOptions { WriteIndented = true });
            System.IO.File.WriteAllText(_usersFile, json);
        }

        [HttpPost("register")]
        public IActionResult Register([FromBody] LoginRequest request)
        {
            var username = (request.Usuario ?? request.Username)?.Trim();
            var adminUser = _config["AdminCredentials:Username"] ?? "admin";

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Debes introducir usuario y contraseña.");

            if (username.Equals(adminUser, StringComparison.OrdinalIgnoreCase))
                return BadRequest("Ese nombre de usuario está reservado.");

            var users = LoadUsers();
            if (users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
                return BadRequest("El usuario ya existe.");

            users.Add(new UserRecord
            {
                Username = username,
                Password = request.Password,
                Role = "User"
            });
            SaveUsers(users);

            return Ok(new { message = "Usuario registrado correctamente." });
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest login)
        {
            var user = (login.Usuario ?? login.Username)?.Trim();
            var adminUser = _config["AdminCredentials:Username"];
            var adminPass = _config["AdminCredentials:Password"];
            string? role = null;

            if (!string.IsNullOrEmpty(adminUser) && user == adminUser && login.Password == adminPass)
            {
                role = "Admin";
            }
            else
            {
                var users = LoadUsers();
                var found = users.FirstOrDefault(u => u.Username == user && u.Password == login.Password);
                if (found != null) role = found.Role;
            }

            if (role == null)
                return Unauthorized("Usuario o contraseña incorrectos.");

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? ""));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user!),
                new Claim(ClaimTypes.Role, role)
            };

            var token = new JwtSecurityToken(
                _config["Jwt:Issuer"],
                _config["Jwt:Audience"],
                claims,
                expires: DateTime.Now.AddHours(2),
                signingCredentials: credentials);

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                role = role
            });
        }

        [HttpGet("users")]
        [Authorize(Roles = "Admin")]
        public IActionResult GetUsers()
        {
            var users = LoadUsers().Select(u => new { username = u.Username, role = u.Role });
            return Ok(users);
        }

        [HttpDelete("users/{username}")]
        [Authorize(Roles = "Admin")]
        public IActionResult DeleteUser(string username)
        {
            var adminUser = _config["AdminCredentials:Username"] ?? "admin";
            if (username.Equals(adminUser, StringComparison.OrdinalIgnoreCase))
                return BadRequest("No puedes eliminar al administrador principal.");

            var users = LoadUsers();
            var user = users.FirstOrDefault(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
            if (user == null) return NotFound("Usuario no encontrado.");

            users.Remove(user);
            SaveUsers(users);
            return NoContent();
        }
    }
}