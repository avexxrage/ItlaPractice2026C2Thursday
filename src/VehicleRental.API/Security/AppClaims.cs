namespace VehicleRental.API.Security;

public static class AppClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
    public const string Name = "name";
    public const string Email = "email";
}

public static class AppRoles
{
    public const string Customer = "Customer";
    public const string Admin = "Admin";
}
