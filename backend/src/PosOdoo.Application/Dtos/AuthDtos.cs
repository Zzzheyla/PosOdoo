namespace PosOdoo.Application.Dtos;

public record LoginDto(string? Login, string? Password);

public record CashierDto(int UserId, string Name, string Role);
