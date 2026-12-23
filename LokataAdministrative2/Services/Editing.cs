using System.Text.Json;
using LokataAdministrative2.Models;

namespace LokataAdministrative2.Services
{
    /// <summary>For editing a row in a pop-up: change a copy, and put it in the list once it is saved.</summary>
    public static class Editing
    {
        public static T Copy<T>(T row) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(row))!;

        /// <summary>Puts <paramref name="saved"/> in the place of the row with the same id.</summary>
        public static void ReplaceRow<T>(this List<T> rows, T saved) where T : BaseDto
        {
            var index = rows.FindIndex(row => row.Id == saved.Id);
            if (index >= 0)
                rows[index] = saved;
        }

        public static void RemoveRow<T>(this List<T> rows, T deleted) where T : BaseDto => rows.RemoveAll(row => row.Id == deleted.Id);
    }
}
