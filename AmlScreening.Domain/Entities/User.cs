namespace AmlScreening.Domain.Entities;

public sealed class User
{
    public long UserId { get; set; }

    public int PartnerId { get; set; }

    public int BranchId { get; set; }

    public string Username { get; set; }
        = string.Empty;

    public string PasswordHash { get; set; }
        = string.Empty;

    public string? Address { get; set; }

    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; }

    public DateTime? LastLoginDate { get; set; }

    public string? LastLoginIp { get; set; }

    public int FailedLoginCount { get; set; }

    public DateTime CreatedDate { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public string? UpdatedBy { get; set; }
    public string? ApiUserName { get; set; }
    public string? ApiSecretHash { get; set; }
}