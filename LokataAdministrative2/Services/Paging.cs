namespace LokataAdministrative2.Services
{
    /// <summary>Which part of a list a table shows.</summary>
    public class Paging
    {
        /// <summary>The rows per page that can be chosen.</summary>
        public static readonly IReadOnlyList<int> Sizes = new[] { 10, 15 };

        private int page = 1;

        public int Size { get; private set; } = Sizes[0];

        public int PageCount(int total) => Math.Max(1, (total + Size - 1) / Size);

        /// <summary>The page being shown, starting at 1. Falls back to the last page when the list got shorter.</summary>
        public int Page(int total) => Math.Min(page, PageCount(total));

        /// <summary>How many rows come before the page being shown.</summary>
        public int Skipped(int total) => (Page(total) - 1) * Size;

        public IEnumerable<T> Rows<T>(IReadOnlyCollection<T> items) => items.Skip(Skipped(items.Count)).Take(Size);

        public void GoTo(int newPage, int total) => page = Math.Clamp(newPage, 1, PageCount(total));

        public void Restart() => page = 1;

        /// <summary>Changes the rows per page, staying on the page that has the row that was at the top.</summary>
        public void Resize(int size, int total)
        {
            if (!Sizes.Contains(size))
                return;

            var firstRow = Skipped(total);
            Size = size;
            page = firstRow / size + 1;
        }
    }
}
