using NUnit.Framework;
using SuperPutty;
using SuperPutty.Data;

namespace SuperPuttyUnitTests
{
    [TestFixture]
    public class SessionTreeviewSearchTests
    {
        private static SessionData MakeSession(string name, string host, string id)
        {
            return new SessionData
            {
                SessionName = name,
                Host = host,
                SessionId = id
            };
        }

        [Test]
        public void MatchesFolderPath()
        {
            SessionTreeview.SearchFilter filter = new SessionTreeview.SearchFilter("CaseInSensitive", "prod/web");
            Assert.IsTrue(filter.IsMatch(MakeSession("db", "db.example.com", "Prod/Web/db")));
        }

        [Test]
        public void CaseSensitiveFolderMatch()
        {
            SessionTreeview.SearchFilter filter = new SessionTreeview.SearchFilter("CaseSensitive", "Prod");
            Assert.IsTrue(filter.IsMatch(MakeSession("db", "host", "Prod/Web/db")));
            Assert.IsFalse(filter.IsMatch(MakeSession("db", "host", "prod/web/db")));
        }

        [Test]
        public void CaseInsensitiveHandlesNullFields()
        {
            SessionTreeview.SearchFilter filter = new SessionTreeview.SearchFilter("CaseInSensitive", "db");
            Assert.IsTrue(filter.IsMatch(MakeSession(null, null, "Prod/Web/db")));
        }

        [Test]
        public void RegexMatchesFolderPathAndHost()
        {
            SessionTreeview.SearchFilter filter = new SessionTreeview.SearchFilter("Regex", @"^Prod/.*/db$");
            Assert.IsTrue(filter.IsMatch(MakeSession("db", "host", "Prod/Web/db")));

            filter = new SessionTreeview.SearchFilter("Regex", @"example\.com$");
            Assert.IsTrue(filter.IsMatch(MakeSession("db", "db.example.com", "Prod/Web/db")));
        }

        [Test]
        public void InvalidRegexDoesNotMatchEverything()
        {
            SessionTreeview.SearchFilter filter = new SessionTreeview.SearchFilter("Regex", "[");
            Assert.IsFalse(filter.IsMatch(MakeSession("db", "host", "Prod/Web/db")));
        }

        [Test]
        public void EmptyFilterMatchesEverything()
        {
            SessionTreeview.SearchFilter filter = new SessionTreeview.SearchFilter("CaseInSensitive", "");
            Assert.IsTrue(filter.IsMatch(MakeSession("db", "host", "Prod/Web/db")));
        }
    }
}
