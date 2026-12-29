using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Lifeline.Tests
{
    public class CopilotTests
    {
        private sealed class Provider : HttpMessageHandler
        {
            public string Payload;
            public HttpStatusCode Code = HttpStatusCode.OK;
            public bool Stall, Fail;
            public JObject Request;
            public Uri Endpoint;

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            {
                Endpoint = request.RequestUri;
                Request = JObject.Parse(await request.Content.ReadAsStringAsync());
                if (Fail) throw new HttpRequestException();
                if (Stall) await Task.Delay(Timeout.Infinite, token);
                return new HttpResponseMessage(Code) { Content = new StringContent(Payload ?? "") };
            }
        }

        private static JObject Pair()
        {
            JObject Plan(string module) => new JObject {
                ["tradeoff"] = "Idle " + module + " to save power",
                ["actions"] = new JArray(new JObject {
                    ["type"] = "ToggleOperatingMode", ["module"] = module, ["value"] = 0, ["line"] = "Keep"
                })
            };
            return new JObject { ["first"] = Plan("Lab"), ["second"] = Plan("Relay") };
        }

        private static string Envelope(string content) => new JObject {
            ["choices"] = new JArray(new JObject {
                ["finish_reason"] = "stop", ["message"] = new JObject { ["content"] = content }
            })
        }.ToString(Formatting.None);

        private static Task<ICopilot> Ask(Provider p) =>
            LiveCopilot.FetchAsync(new Habitat(), "test-only", CancellationToken.None, p, p.Stall ? 20 : 2000);

        [Test]
        public async Task SendsStrictSchemaAndStagesValidatedReply()
        {
            var p = new Provider { Payload = Envelope(Pair().ToString()) };
            var pilot = await Ask(p);
            Assert.IsInstanceOf<LiveCopilot>(pilot);
            Assert.AreEqual("api.openai.com", p.Endpoint.Host);
            var schema = p.Request["response_format"]["json_schema"];
            Assert.IsTrue((bool)schema["strict"]);
            var action = schema["schema"]["properties"]["first"]["properties"]["actions"]["items"];
            Assert.IsFalse((bool)action["additionalProperties"]);
            Assert.AreEqual(3, ((JArray)action["properties"]["type"]["enum"]).Count);
            StringAssert.Contains("2400", (string)p.Request["messages"][1]["content"]);
            var m = new Mission(Crisis.Dawn);
            Assert.IsTrue(m.Offer(pilot));
            Assert.AreEqual(8, m.Board.Draw);
            m.Stage(0);
            Assert.AreEqual(7, m.Board.Draw);
            Assert.IsFalse(m.Offer(new CachedCopilot()));
        }

        [TestCase("missing")]
        [TestCase("type")]
        [TestCase("extra")]
        [TestCase("impossible")]
        [TestCase("same")]
        [TestCase("unknown")]
        [TestCase("duplicate")]
        [TestCase("junk")]
        [TestCase("trailing")]
        [TestCase("overlong")]
        public async Task BadSecondPlanRejectsEntirePair(string problem)
        {
            var data = Pair();
            var a = (JObject)data["second"]["actions"][0];
            switch (problem)
            {
                case "missing": a.Remove("line"); break;
                case "type": a["value"] = "0"; break;
                case "extra": a["cost"] = 0; break;
                case "impossible": a["type"] = "MoveModule"; a["value"] = 4; break;
                case "same": a["module"] = "Lab"; break;
                case "unknown": a["type"] = "Route"; break;
                case "overlong": data["second"]["tradeoff"] = new string('x', 57); break;
            }
            string content = data.ToString();
            if (problem == "duplicate") content = content.Replace("\"value\":", "\"value\": 0, \"value\":");
            if (problem == "trailing") content = content.TrimEnd('}') + ",}";
            if (problem == "junk") content = "not JSON";
            var pilot = await Ask(new Provider { Payload = Envelope(content) });
            Assert.IsInstanceOf<CachedCopilot>(pilot);
            var m = new Mission(Crisis.Dawn);
            Assert.IsTrue(m.Offer(pilot));
            m.Stage(0);
            Assert.AreEqual(6, m.Forecast.Crew);
        }

        [Test]
        public async Task NoKeySkipsTransportAndCacheWorksOnEveryFailure()
        {
            var unused = new Provider();
            Assert.IsInstanceOf<CachedCopilot>(await LiveCopilot.FetchAsync(new Habitat(), "", default, unused));
            Assert.IsNull(unused.Endpoint);
            foreach (var p in new[] {
                new Provider { Code = (HttpStatusCode)429 }, new Provider { Stall = true },
                new Provider { Fail = true }, new Provider { Payload = "{}" }
            })
            {
                var fallback = await Ask(p);
                StringAssert.Contains("OFFLINE", fallback.Source);
                var m = new Mission(Crisis.Dawn);
                Assert.IsTrue(m.Offer(fallback));
                m.Stage(0);
                m.Commit();
                while (!m.Board.Finished) m.Tick();
                Assert.AreEqual(100, m.Board.Score);
            }
        }
    }
}
