using System.Text.Json.Serialization;

namespace zbeubarium_app.Models;

public class User
{
    public int Id { get; set; }  // Alias pour compatibilité
    public int IdUser { get => Id; set => Id = value; }
    public int Id_User { get => Id; set => Id = value; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreationDate { get; set; }
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public User? User { get; set; }
    public string? Token { get; set; }
}

public class RegisterRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RegisterResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public User? User { get; set; }
}

// Modèles pour l'API
public class ApiUser
{
    [JsonPropertyName("id_user")]
    public int Id_User { get; set; }
    
    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;
    
    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;
    
    [JsonPropertyName("email")]
    public string? Email { get; set; }
}

public class AdminLoginResponse
{
    [JsonPropertyName("token")]
    public string? Token { get; set; }
}

public class RegisterApiResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }
}

public class ApiLoginResponse
{
    [JsonPropertyName("token")]
    public string Token { get; set; } = string.Empty;
    
    [JsonPropertyName("message")]
    public string? Message { get; set; }
}
