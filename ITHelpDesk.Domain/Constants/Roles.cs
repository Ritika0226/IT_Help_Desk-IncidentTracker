namespace ITHelpDesk.Domain.Constants;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string ITAdmin = "ITAdmin";
    public const string SupportManager = "SupportManager";
    public const string SupportAgent = "SupportAgent";
    public const string Employee = "Employee";

    public static readonly string[] All =
    [
        SuperAdmin,
        ITAdmin,
        SupportManager,
        SupportAgent,
        Employee
    ];
}
