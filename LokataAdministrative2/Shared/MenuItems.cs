using System.Security.Claims;

namespace LokataAdministrative2.Shared
{
    /// <param name="Roles">Must match the roles allowed on the page itself.</param>
    public record MenuItem(string Label, string Href, string Icon, string Group, params string[] Roles);

    /// <summary>The site's menu. The sidebar comes from this list.</summary>
    public static class MenuItems
    {
        private const string Admin = "Admin";
        private const string SuperAdmin = "SuperAdmin";

        public static readonly MenuItem Dashboard = new("Dashboard", "dashboard", "grid", "", SuperAdmin, Admin);

        public static readonly IReadOnlyList<MenuItem> All = new MenuItem[]
        {
            Dashboard,
            new("Tickets", "issuedticket", "ticket", "Records", SuperAdmin, Admin),
            new("Impounded vehicles", "impoundVehicle", "car", "Records", SuperAdmin, Admin),
            new("Submitted requirements", "userrequirements", "file", "Reviews", Admin),
            new("Submitted receipts", "userreceipts", "receipt", "Reviews", Admin),
            new("Impounding areas", "impoundedareas", "pin", "Settings", SuperAdmin),
            new("Requirements", "requirements", "list", "Settings", SuperAdmin),
            new("Payment channels", "paymentchannels", "card", "Settings", SuperAdmin),
            new("Violations", "violations", "alert", "Settings", SuperAdmin),
            new("Storage rates", "storagerates", "box", "Rates", SuperAdmin),
            new("Towing rates", "towingrates", "truck", "Rates", SuperAdmin),
            new("Pending accounts", "pendingaccounts", "clock", "Accounts", SuperAdmin),
            new("Approved accounts", "approvedaccounts", "users", "Accounts", SuperAdmin)
        };

        public static IEnumerable<MenuItem> For(ClaimsPrincipal user) => All.Where(item => item.Roles.Any(user.IsInRole));
    }
}
