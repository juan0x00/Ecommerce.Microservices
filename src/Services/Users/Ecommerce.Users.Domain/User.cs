using Ecommerce.SharedKernel;

namespace Ecommerce.Users.Domain;

/// <summary>Usuario de la plataforma. Guarda solo el hash de la contraseña, nunca el texto plano.</summary>
public class User
{
    private User()
    {
        // Constructor para Entity Framework Core.
    }

    private User(Guid id, string fullName, string email, string passwordHash, string role)
    {
        Id = id;
        FullName = fullName;
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public Guid Id { get; private set; }

    public string FullName { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public string Role { get; private set; } = null!;

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public static User Create(string fullName, string email, string passwordHash, string role = "Customer")
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainException("El nombre completo es obligatorio.");
        }

        if (!IsValidEmail(email))
        {
            throw new DomainException("El correo electrónico no tiene un formato válido.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("La contraseña no puede estar vacía.");
        }

        return new User(
            Guid.NewGuid(),
            fullName.Trim(),
            NormalizeEmail(email),
            passwordHash,
            string.IsNullOrWhiteSpace(role) ? "Customer" : role.Trim());
    }

    public void UpdateProfile(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainException("El nombre completo es obligatorio.");
        }

        FullName = fullName.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("La contraseña no puede estar vacía.");
        }

        PasswordHash = passwordHash;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static bool IsValidEmail(string email) =>
        !string.IsNullOrWhiteSpace(email) && email.Contains('@') && email.Contains('.') && email.Length <= 256;
}
