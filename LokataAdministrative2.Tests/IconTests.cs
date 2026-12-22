using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using LokataAdministrative2.Pages.Components;
using LokataAdministrative2.Shared;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class IconTests
    {
        private static string SiteFolder([CallerFilePath] string thisFile = "")
            => Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "LokataAdministrative2");

        /// <summary>A missing icon crashes the page that uses it, and the compiler can't catch it.</summary>
        [Test]
        public void Every_icon_used_in_the_site_exists()
        {
            var used = new[] { "Pages", "Shared" }
                .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(SiteFolder(), folder), "*.razor*", SearchOption.AllDirectories))
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), "(?:<Icon Name=|\\bIcon = )\"([a-z]+)\""))
                .Select(match => match.Groups[1].Value)
                .Concat(MenuItems.All.Select(item => item.Icon))
                .Distinct().ToList();

            Assert.That(used, Has.Count.GreaterThan(10));
            Assert.That(used.Except(Icon.Shapes.Keys), Is.Empty);
        }
    }
}
