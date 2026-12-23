namespace BachelorProduct.Contracts.NamedPipes;

public sealed class WorkerPipeRequest
{
    public string Operation { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class WorkerPipeResponse
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public bool Authenticated { get; set; }
    public int UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<WorkerPipeCar> Cars { get; set; } = [];
    public List<WorkerPipeUser> Users { get; set; } = [];
}

public sealed class WorkerPipeCar
{
    public int Id { get; set; }
    public string Manufacturer { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Price { get; set; }
    public int Year { get; set; }
}

public sealed class WorkerPipeUser
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
