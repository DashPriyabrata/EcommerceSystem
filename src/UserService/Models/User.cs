using System.ComponentModel.DataAnnotations;

namespace UserService.Models;

public sealed class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    [Editable(false)]
    public int TotalOrders { get; set; } = 0;
}
