using System.Collections;
using System.Net;
using System.Reflection;
using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Authentication;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;
using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Pages.SuperAdminPage;
using LokataAdministrative2.Services;
using LokataAdministrative2.Services.ViolationsClient;
using Microsoft.AspNetCore.Components;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    /// <summary>The lists on the settings pages show what is saved, not what is being typed.</summary>
    public class SettingsPagesTests
    {
        /// <summary>How to work one settings page: its list, the record in its pop-up, and its View, Update and Delete buttons.</summary>
        public record Settings(ComponentBase Page, string List, string Open, string Name, BaseDto Row, Func<HttpClient, object> Client);

        private static readonly Func<Settings>[] Pages =
        {
            () => new(new StorageRates(), "storageRates", "StorageRate", "VehicleType", new StorageRateDto { VehicleType = "Old" }, c => new StorageRateClient(c)),
            () => new(new TowingRates(), "towingRates", "TowingRate", "VehicleType", new TowingRateDto { VehicleType = "Old" }, c => new TowingRatesClient(c)),
            () => new(new PaymentChannel(), "PaymentChannels", "Channel", "AccountName", new PaymentChannelDto { AccountName = "Old" }, c => new PaymentChannelClient(c)),
            () => new(new Requirements(), "RequirementList", "Requirement", "Name", new Requirement { Name = "Old" }, c => new RequirementClient(c)),
            () => new(new Violations(), "ViolationList", "Violation", "Name", new ViolationDto { Name = "Old" }, c => new ViolationClient(c)),
            () => new(new ImpoundedAreas(), "ImpoundAreas", "Area", "ImpoundingArea", new ImpoundedAreaDto { ImpoundingArea = "Old" }, c => new ImpoundingAreaClient(c)),
        };

        private static IEnumerable<TestCaseData> AllPages() => Pages.Select(create => new TestCaseData(create).SetArgDisplayNames(create().Page.GetType().Name));

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static IList List(Settings s) => (IList)s.Page.GetType().GetProperty(s.List, Any)!.GetValue(s.Page)!;
        private static string[] Names(Settings s) => List(s).Cast<object>().Select(row => (string)row.GetType().GetProperty(s.Name)!.GetValue(row)!).ToArray();

        private static async Task Press(Settings s, string button, params object[] arguments)
        {
            if (s.Page.GetType().GetMethod(button + s.Open, Any)!.Invoke(s.Page, arguments) is Task work)
                await work.WaitAsync(TimeSpan.FromSeconds(5));
        }

        /// <summary>Opens the second of three rows and types a new name.</summary>
        private static async Task<Settings> Edit(Func<Settings> create, HttpStatusCode answer = HttpStatusCode.OK)
        {
            var s = create();
            var browser = new Browser();
            var services = new object[] { new SweetAlertService(browser), new TokenAuthenticationStateProvider(browser), s.Client(new FakeHandler(answer).CreateClient()) };
            foreach (var property in s.Page.GetType().GetProperties(Any).Where(p => p.IsDefined(typeof(InjectAttribute))))
                if (services.FirstOrDefault(property.PropertyType.IsInstanceOfType) is { } service)
                    property.SetValue(s.Page, service);

            s.Row.Id = "2";
            foreach (var row in new[] { Other(s, "1"), s.Row, Other(s, "3") })
                List(s).Add(row);

            await Press(s, "View", s.Row);
            var open = s.Page.GetType().GetProperty(s.Open, Any)!.GetValue(s.Page)!;
            open.GetType().GetProperty(s.Name)!.SetValue(open, "New");
            return s;
        }

        private static BaseDto Other(Settings s, string id)
        {
            var row = (BaseDto)Activator.CreateInstance(s.Row.GetType())!;
            row.Id = id;
            row.GetType().GetProperty(s.Name)!.SetValue(row, "Other");
            return row;
        }

        [TestCaseSource(nameof(AllPages))]
        public async Task Typing_does_not_change_the_list(Func<Settings> create)
            => Assert.That(Names(await Edit(create)), Is.EqualTo(new[] { "Other", "Old", "Other" }));

        [TestCaseSource(nameof(AllPages))]
        public async Task A_saved_edit_shows_in_the_list(Func<Settings> create)
        {
            var s = await Edit(create);
            await Press(s, "Update");
            Assert.That(Names(s), Is.EqualTo(new[] { "Other", "New", "Other" }));
        }

        [TestCaseSource(nameof(AllPages))]
        public async Task A_refused_edit_does_not_show_in_the_list(Func<Settings> create)
        {
            var s = await Edit(create, HttpStatusCode.InternalServerError);
            await Press(s, "Update");
            Assert.That(Names(s), Is.EqualTo(new[] { "Other", "Old", "Other" }));
        }

        [TestCaseSource(nameof(AllPages))]
        public async Task A_deleted_row_leaves_the_list(Func<Settings> create)
        {
            var s = await Edit(create);
            await Press(s, "Delete");
            Assert.That(Names(s), Is.EqualTo(new[] { "Other", "Other" }));
        }
    }
}
