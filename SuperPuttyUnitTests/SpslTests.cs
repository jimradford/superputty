using NUnit.Framework;
using SuperPutty.Data;
using SuperPutty.Utils;
using SuperPuTTY.Scripting;

namespace SuperPuttyUnitTests
{
    [TestFixture]
    public class SpslTests
    {
        private static SessionData CreateSession(
            string name,
            string host = "10.0.0.1",
            int port = 22,
            ConnectionProtocol proto = ConnectionProtocol.SSH,
            string username = "admin",
            string sessionId = null,
            string puttySession = "Default Settings")
        {
            return new SessionData
            {
                SessionName = name,
                SessionId = sessionId ?? name,
                Host = host,
                Port = port,
                Proto = proto,
                Username = username,
                PuttySession = puttySession
            };
        }

        [Test]
        public void ResolveVariables_ResolvesSessionFieldsAndAliases()
        {
            SessionData session = CreateSession("xyz.oracle.com--oracle--db", host: "xyz.oracle.com", port: 2222, sessionId: "prod/db1");

            Assert.AreEqual("xyz.oracle.com--oracle--db", SPSL.ResolveVariables("<%Var(Session.Name)%>", session));
            Assert.AreEqual("prod/db1", SPSL.ResolveVariables("<%Var(Session.Id)%>", session));
            Assert.AreEqual("xyz.oracle.com", SPSL.ResolveVariables("<%Var(Session.Host)%>", session));
            Assert.AreEqual("xyz.oracle.com", SPSL.ResolveVariables("<%Var(Session.HostName)%>", session));
            Assert.AreEqual("2222", SPSL.ResolveVariables("<%Var(Session.Port)%>", session));
            Assert.AreEqual("SSH", SPSL.ResolveVariables("<%Var(Session.Proto)%>", session));
            Assert.AreEqual("SSH", SPSL.ResolveVariables("<%Var(Session.Protocol)%>", session));
            Assert.AreEqual("admin", SPSL.ResolveVariables("<%Var(Session.Username)%>", session));
            Assert.AreEqual("Default Settings", SPSL.ResolveVariables("<%Var(Session.PuttySession)%>", session));
            Assert.AreEqual("host=xyz.oracle.com", SPSL.ResolveVariables("host=<%= Var(session.host) %>", session));
        }

        [Test]
        public void ResolveVariables_SupportsSplitAndDelimiters()
        {
            SessionData session = CreateSession("xyz.oracle.com--oracle--db");
            Assert.AreEqual("xyz.oracle.com", SPSL.ResolveVariables("<%Var(Session.Name.Split(--)[0])%>", session));
            Assert.AreEqual("oracle", SPSL.ResolveVariables("<%Var(Session.Name.Split(--)[1])%>", session));
            Assert.AreEqual("db", SPSL.ResolveVariables("<%Var(Session.Name.Split(--)[2])%>", session));
            Assert.AreEqual(string.Empty, SPSL.ResolveVariables("<%Var(Session.Name.Split(--)[9])%>", session));

            SessionData underscore = CreateSession("app_prod_01");
            Assert.AreEqual("prod", SPSL.ResolveVariables("<%Var(Session.Name.Split(_)[1])%>", underscore));
        }

        [Test]
        public void ResolveVariables_HandlesNullAndUnknownKeys()
        {
            SessionData session = CreateSession("web01");
            Assert.IsNull(SPSL.ResolveVariables(null, session));
            Assert.AreEqual(string.Empty, SPSL.ResolveVariables(string.Empty, session));
            Assert.AreEqual("<%Var(Session.Name)%>", SPSL.ResolveVariables("<%Var(Session.Name)%>", null));
            Assert.AreEqual("<%Var(Session.Unknown)%>", SPSL.ResolveVariables("<%Var(Session.Unknown)%>", session));
            Assert.AreEqual("<%Var(Session.Unknown.Split(--)[0])%>", SPSL.ResolveVariables("<%Var(Session.Unknown.Split(--)[0])%>", session));
        }

        [Test]
        public void CommandData_WithResolvedVariables_ReturnsSameInstanceWhenUnchanged()
        {
            SessionData session = CreateSession("db01", host: "10.0.0.5");
            CommandData plain = new CommandData("ls -la");
            Assert.AreSame(plain, plain.WithResolvedVariables(session));
            Assert.AreSame(plain, plain.WithResolvedVariables(null));

            CommandData templated = new CommandData("echo <%Var(Session.Host)%>");
            CommandData resolved = templated.WithResolvedVariables(session);
            Assert.AreNotSame(templated, resolved);
            Assert.AreEqual("echo 10.0.0.5", resolved.Command);
            Assert.AreEqual("echo <%Var(Session.Host)%>", templated.Command);
        }
    }
}
