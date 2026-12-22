using System.Security.Claims;

namespace LokataAdministrative2.Shared
{
    /// <param name="Roles">Must match the roles allowed on the page itself.</param>
    public record MenuItem(string Label, string Href, string Icon, string Group, params string[] Roles);

    /// <summary>The site's menu. The sidebar and the dashboard shortcuts both come from this list.</summary>
    public static class MenuItems
    {
        private const string Admin = "Admin";
        private const string SuperAdmin = "SuperAdmin";

        public static readonly MenuItem Dashboard = new("Dashboard", "index", "grid", "", SuperAdmin, Admin);

        public static readonly IReadOnlyList<MenuItem> All = new MenuItem[]
        {
            Dashboard,
            new("Tickets", "issuedticket", "ticket", "Records", SuperAdmin, Admin),
            new("Impounded Vehicles", "impoundVehicle", "car", "Records", SuperAdmin, Admin),
            new("Submitted Requirements", "userrequirements", "file", "Reviews", Admin),
            new("Submitted Receipts", "userreceipts", "receipt", "Reviews", Admin),
            new("Impounding Areas", "impoundedareas", "pin", "Settings", SuperAdmin),
            new("Requirements", "requirements", "list", "Settings", SuperAdmin),
            new("Payment Channels", "paymentchannels", "card", "Settings", SuperAdmin),
            new("Violations", "violations", "alert", "Settings", SuperAdmin),
            new("Storage Rates", "storagerates", "box", "Rates", SuperAdmin),
            new("Towing Rates", "towingrates", "truck", "Rates", SuperAdmin),
            new("Pending Accounts", "pendingaccounts", "clock", "Accounts", SuperAdmin),
            new("Approved Accounts", "approvedaccounts", "users", "Accounts", SuperAdmin)
        };

        public static IEnumerable<MenuItem> For(ClaimsPrincipal user) => All.Where(item => item.Roles.Any(user.IsInRole));
    }
}
