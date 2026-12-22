using LokataAdministrative2.Services;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class PagingTests
    {
        private static List<int> List(int count) => Enumerable.Range(1, count).ToList();

        [Test]
        public void Starts_with_the_first_ten_rows()
            => Assert.That(new Paging().Rows(List(22)), Is.EqualTo(Enumerable.Range(1, 10)));

        [Test]
        public void The_last_page_has_the_rows_that_are_left()
        {
            var paging = new Paging();
            paging.GoTo(3, 22);

            Assert.That(paging.Rows(List(22)), Is.EqualTo(new[] { 21, 22 }));
        }

        [TestCase(0, 1)]
        [TestCase(10, 1)]
        [TestCase(11, 2)]
        [TestCase(20, 2)]
        public void Counts_the_pages(int total, int pages) => Assert.That(new Paging().PageCount(total), Is.EqualTo(pages));

        [TestCase(0, 1)]
        [TestCase(9, 3)]
        public void Cannot_go_past_the_first_or_last_page(int page, int shown)
        {
            var paging = new Paging();
            paging.GoTo(page, 22);

            Assert.That(paging.Page(22), Is.EqualTo(shown));
        }

        [Test]
        public void Shows_the_last_page_when_the_list_gets_shorter()
        {
            var paging = new Paging();
            paging.GoTo(3, 21);

            Assert.That(paging.Rows(List(20)), Is.EqualTo(Enumerable.Range(11, 10)));
        }

        [Test]
        public void Changing_the_size_keeps_the_top_row_in_view()
        {
            var paging = new Paging();
            paging.GoTo(3, 40);
            paging.Resize(15, 40);

            Assert.That(paging.Page(40), Is.EqualTo(2));
            Assert.That(paging.Rows(List(40)), Does.Contain(21).And.Exactly(15).Items);
        }

        [Test]
        public void Only_ten_or_fifteen_rows_can_be_chosen()
        {
            var paging = new Paging();
            paging.Resize(50, 22);

            Assert.That(Paging.Sizes, Is.EqualTo(new[] { 10, 15 }));
            Assert.That(paging.Size, Is.EqualTo(10));
        }
    }
}
