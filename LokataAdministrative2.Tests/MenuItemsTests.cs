using System.Reflection;
using System.Security.Claims;
using LokataAdministrative2.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class MenuItemsTests
    {
        private static ClaimsPrincipal SignedInAs(string role)
            => new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, role) }, "test"));

        private static IEnumerable<string> LinksFor(string role) => MenuItems.For(SignedInAs(role)).Select(item => item.Href);

        private static readonly Dictionary<string, Type> Pages = typeof(MenuItems).Assembly.GetTypes()
            .SelectMany(type => type.GetCustomAttributes<RouteAttribute>().Select(route => (route.Template, type)))
            .ToDictionary(page => page.Template.Trim('/'), page => page.type, StringComparer.OrdinalIgnoreCase);

        [TestCaseSource(typeof(MenuItems), nameof(MenuItems.All))]
        public void Links_are_shown_to_exactly_the_roles_that_can_open_the_page(MenuItem item)
        {
            Assert.That(Pages, Contains.Key(item.Href));

            var roles = Pages[item.Href].GetCustomAttribute<AuthorizeAttribute>()!.Roles!.Split(',', StringSplitOptions.TrimEntries);
            Assert.That(item.Roles, Is.EquivalentTo(roles));
        }

        [Test]
        public void Admins_get_reviews_but_not_settings()
            => Assert.That(LinksFor("Admin"), Is.EquivalentTo(new[]
                { "dashboard", "issuedticket", "impoundVehicle", "userrequirements", "userreceipts" }));

        [Test]
        public void Super_admins_get_settings_but_not_reviews()
            => Assert.That(LinksFor("SuperAdmin"), Is.EquivalentTo(new[]
                { "dashboard", "issuedticket", "impoundVehicle", "impoundedareas", "requirements", "paymentchannels",
                  "storagerates", "towingrates", "violations", "pendingaccounts", "approvedaccounts" }));

        [Test]
        public void Nobody_signed_in_gets_no_links()
            => Assert.That(MenuItems.For(new ClaimsPrincipal(new ClaimsIdentity())), Is.Empty);
    }
}
