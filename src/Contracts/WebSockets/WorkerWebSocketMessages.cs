namespace BachelorProduct.Contracts.WebSockets;

public sealed class WorkerWebSocketRequest
{
    public string Operation { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class WorkerWebSocketResponse
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public bool Authenticated { get; set; }
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<WorkerWebSocketCar> Cars { get; set; } = [];
    public List<WorkerWebSocketUser> Users { get; set; } = [];
}

public sealed class WorkerWebSocketCar
{
    public int Id { get; set; }
    public string Manufacturer { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Price { get; set; }
    public int Year { get; set; }
}

public sealed class WorkerWebSocketUser
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
