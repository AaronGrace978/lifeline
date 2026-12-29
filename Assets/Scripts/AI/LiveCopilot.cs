using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Lifeline
{
    // Network work is separate from the synchronous, already-ready ICopilot contract.
    public sealed class LiveCopilot : ICopilot
    {
        private readonly Plan first, second;
        public string Source => "LIVE / OPENAI";
        private LiveCopilot(Plan first, Plan second)
        {
            this.first = first;
            this.second = second;
        }

        public (Plan first, Plan second) Propose(Habitat state) => (first, second);

        private const string Instructions =
            "Return two distinct playable opening plans with specific costs, each tradeoff in 5-56 plain ASCII characters. " +
            "No scores. First prioritize survival. Second retain an amenity at a cost. 1-16 sequential actions per plan. " +
            "MoveModule to an empty dock 0-7, line Keep. SetPowerAllocation value 0-3, line Keep or new power line. " +
            "ToggleOperatingMode value 0 with Keep flips standby, or Main/Bypass/Off sets ONLY a bunk O2 duct. " +
            "Active non-Off allocations must sum to <=8, Bypass <=4 after EACH command. " +
            "Every second draw active power. Scrubber and Heater each yield 6 per unit at docks 0-3, 3 elsewhere. " +
            "Air and heat each cost crew count per second plus 1 heat per unpowered bunk. Both bunks need O2 routes. " +
            "Whiteout only: seconds 90-269 Main power and air fail, heat costs 2 extra. Use Bypass for both. " +
            "Power exhaustion stops production. Each 30s lose one crew if air or heat empty.";

        private static JObject Closed(JObject fields) => new JObject {
            ["type"] = "object", ["properties"] = fields, ["additionalProperties"] = false,
            ["required"] = new JArray(fields.Properties().Select(p => p.Name))
        };

        private static JObject Names(Type t) => new JObject {
            ["type"] = "string", ["enum"] = new JArray(Enum.GetNames(t))
        };

        private static JObject Request(Habitat h)
        {
            var command = Closed(new JObject {
                ["type"] = Names(typeof(ActionType)), ["module"] = Names(typeof(Module)),
                ["value"] = new JObject { ["type"] = "integer" }, ["line"] = Names(typeof(Line))
            });
            var plan = Closed(new JObject {
                ["tradeoff"] = new JObject { ["type"] = "string" },
                ["actions"] = new JObject { ["type"] = "array", ["items"] = command }
            });
            var state = new JObject {
                ["scenario"] = h.Scenario.ToString(), ["crew"] = h.Crew, ["power"] = h.Power,
                ["oxygen"] = h.Oxygen, ["heat"] = h.Heat, ["secondsRemaining"] = h.Duration - h.Seconds
            };
            foreach (Module m in Enum.GetValues(typeof(Module)))
                state[m.ToString()] = new JObject {
                    ["dock"] = h.Dock(m), ["allocation"] = h.Allocation(m), ["idle"] = h.Standby(m),
                    ["powerLine"] = h.Feed(m).ToString(), ["airLine"] = Habitat.IsBunk(m) ? h.Duct(m).ToString() : null
                };
            return new JObject {
                ["model"] = "gpt-4.1-mini", ["store"] = false, ["max_completion_tokens"] = 1800,
                ["messages"] = new JArray(
                    new JObject { ["role"] = "system", ["content"] = Instructions },
                    new JObject { ["role"] = "user", ["content"] = state.ToString(Formatting.None) }),
                ["response_format"] = new JObject {
                    ["type"] = "json_schema",
                    ["json_schema"] = new JObject {
                        ["name"] = "habitat_plans", ["strict"] = true,
                        ["schema"] = Closed(new JObject { ["first"] = plan, ["second"] = plan.DeepClone() })
                    }
                }
            };
        }

        private static JObject Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > 65536) throw new FormatException();
            using var reader = new JsonTextReader(new StringReader(json)) {
                MaxDepth = 16, DateParseHandling = DateParseHandling.None
            };
            var value = JObject.Load(reader, new JsonLoadSettings {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            if (reader.Read()) throw new FormatException();
            return value;
        }

        private static JObject Fields(JToken value, params string[] required)
        {
            if (!(value is JObject obj) || obj.Count != required.Length || required.Any(k => obj[k] == null))
                throw new FormatException();
            return obj;
        }

        private static T Exact<T>(JToken token) where T : struct, Enum
        {
            if (token.Type != JTokenType.String || !Enum.IsDefined(typeof(T), (string)token))
                throw new FormatException();
            return (T)Enum.Parse(typeof(T), (string)token);
        }

        private static Plan ParsePlan(JToken data)
        {
            var obj = Fields(data, "tradeoff", "actions");
            if (obj["tradeoff"].Type != JTokenType.String ||
                !(obj["actions"] is JArray actions) || actions.Count < 1 || actions.Count > 16)
                throw new FormatException();
            string text = ((string)obj["tradeoff"]).Trim();
            if (text.Length < 5 || text.Length > 56 || text.Any(c => c < 32 || c > 126))
                throw new FormatException();
            var plan = new Plan { tradeoff = text, actions = new Command[actions.Count] };
            for (int i = 0; i < actions.Count; i++)
            {
                var a = Fields(actions[i], "type", "module", "value", "line");
                if (a["value"].Type != JTokenType.Integer) throw new FormatException();
                plan.actions[i] = new Command(Exact<ActionType>(a["type"]), Exact<Module>(a["module"]),
                    (int)a["value"], Exact<Line>(a["line"]));
            }
            return plan;
        }

        // Json.NET intentionally accepts comments, unquoted keys and trailing commas.
        // Only allow the compact JSON representation plus insignificant whitespace.
        private static string Compact(string json)
        {
            var result = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (!quoted && " \t\n\r".IndexOf(c) >= 0) continue;
                result.Append(c);
                if (quoted && c == '\\') result.Append(json[++i]);
                else if (c == '"') quoted = !quoted;
            }
            return result.ToString();
        }

        private static LiveCopilot ParseResponse(string response, Habitat state)
        {
            var envelope = Read(response);
            if (!(envelope["choices"] is JArray choices) || choices.Count != 1 ||
                (string)choices[0]["finish_reason"] != "stop" ||
                !(choices[0]["message"] is JObject message) || message["content"]?.Type != JTokenType.String ||
                message["refusal"]?.Type == JTokenType.String) throw new FormatException();
            string content = (string)message["content"];
            var pair = Fields(Read(content), "first", "second");
            if (Compact(content) != pair.ToString(Formatting.None)) throw new FormatException();
            var a = ParsePlan(pair["first"]);
            var b = ParsePlan(pair["second"]);
            if (!a.TryPreview(state, out var startA, out _) || !b.TryPreview(state, out var startB, out _) ||
                Same(startA, startB) || Same(state, startA) || Same(state, startB))
                throw new FormatException();
            return new LiveCopilot(a, b);
        }

        private static bool Same(Habitat a, Habitat b)
        {
            foreach (Module m in Enum.GetValues(typeof(Module)))
                if (a.Dock(m) != b.Dock(m) || a.Allocation(m) != b.Allocation(m) || a.Feed(m) != b.Feed(m)
                    || a.Standby(m) != b.Standby(m) || (Habitat.IsBunk(m) && a.Duct(m) != b.Duct(m))) return false;
            return true;
        }

        public static async Task<ICopilot> FetchAsync(Habitat state, string key, CancellationToken cancel,
            HttpMessageHandler handler = null, int timeoutMs = 6000)
        {
            if (string.IsNullOrWhiteSpace(key)) return new CachedCopilot();
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
                using var client = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false });
                client.MaxResponseContentBufferSize = 65536;
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
                using var body = new StringContent(Request(state).ToString(Formatting.None), Encoding.UTF8, "application/json");
                var pending = client.PostAsync("https://api.openai.com/v1/chat/completions", body, timeout.Token);
                // The UI already has the cached pair. Bound the wait even for a stalled transport.
                if (await Task.WhenAny(pending, Task.Delay(timeoutMs, cancel)).ConfigureAwait(false) != pending)
                {
                    timeout.Cancel();
                    return new CachedCopilot("Timeout");
                }
                using var response = await pending.ConfigureAwait(false);
                if (!response.IsSuccessStatusCode) return new CachedCopilot("Provider unavailable");
                return ParseResponse(await response.Content.ReadAsStringAsync().ConfigureAwait(false), state);
            }
            catch (OperationCanceledException) { return new CachedCopilot("Timeout"); }
            catch (HttpRequestException) { return new CachedCopilot("Network unavailable"); }
            // No response text, credentials or provider exceptions go into Unity logs.
            catch (Exception) { return new CachedCopilot("Response rejected"); }
        }
    }
}
