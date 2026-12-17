namespace TireCo.Api.Auth;

// Values equal Role.RoleName in the database.
public static class Roles
{
    public const string Admin = "Administrator";
    public const string Manager = "Inventory Manager";
    public const string Storekeeper = "Storekeeper";

    public const string AdminOrManager = Admin + "," + Manager;
    public const string ManagerOrStorekeeper = Manager + "," + Storekeeper;
}
