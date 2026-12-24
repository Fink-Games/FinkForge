using System.Globalization;
using Cysharp.Threading.Tasks;
using FinkForge.Config;
using FinkForge.Players;
using FinkForge.TableLights;
using FinkForge.Transport;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FinkForge.Tests
{
    public sealed class TableLightEffectTests
    {
        [Test]
        public void PlayEffectSendsJsonToLightEffectEndpoint()
        {
            var transport = new RecordingTransport();
            var service = new TableLightService(transport);
            TableLightResponse response = null;
            service.ResponseReceived += result => response = result;
            var effect = new TableLightEffect(TableLightEffectType.Pulse)
            {
                Colors = new[] { "#8B5CF6" },
                Seat = 2,
                DurationMs = 1500
            };

            service.PlayEffect(effect);

            Assert.AreEqual(1, transport.SendCount);
            Assert.AreEqual("POST", transport.Method);
            Assert.AreEqual("/v1/lights/effect", transport.Path);
            Assert.AreEqual("{\"effect\":\"pulse\",\"colors\":[\"#8B5CF6\"],\"durationMs\":1500,\"seat\":2}", transport.Json);
            Assert.IsNotNull(response);
            Assert.AreEqual(200, response.StatusCode);
            Assert.IsTrue(response.Success);
            Assert.AreEqual(true, response.Applied);
        }

        [TestCase("{\"success\":true,\"applied\":false}", false)]
        [TestCase("{\"success\":true,\"applied\":true}", true)]
        public void ResponseReadsAppliedValue(string body, bool expected)
        {
            var response = TableLightService.CreateLightResponse("POST", "/v1/lights/effect", new FinkResponse(200, true, body, null));
            Assert.AreEqual(expected, response.Applied);
        }

        [Test]
        public void HttpFailureAndMissingAppliedStayDistinct()
        {
            var response = TableLightService.CreateLightResponse("POST", "/v1/lights/effect", new FinkResponse(404, false, "{}", "Not Found"));
            Assert.AreEqual(404, response.StatusCode);
            Assert.IsFalse(response.Success);
            Assert.IsNull(response.Applied);
        }

        [Test]
        public void PlayEffectDoesNotSendInvalidModel()
        {
            var transport = new RecordingTransport();
            var service = new TableLightService(transport);
            var effect = new TableLightEffect(TableLightEffectType.Pulse) { Seat = 4 };
            LogAssert.Expect(LogType.Warning, "[Fink Forge] Table light effect was not sent: Seat must be between 0 and 3.");

            service.PlayEffect(effect);

            Assert.AreEqual(0, transport.SendCount);
        }

        [Test]
        public void MinimalEffectOmitsOptionalFields()
        {
            var effect = new TableLightEffect(TableLightEffectType.Pulse);
            Assert.IsTrue(TableLightService.ValidateEffect(effect, out var error));
            Assert.IsNull(error);
            var json = TableLightService.BuildEffectJson(effect);
            Assert.AreEqual("{\"effect\":\"pulse\"}", json);
        }

        [Test]
        public void EffectUsesJsonDecimalAndPreservesSeatZero()
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
                var effect = new TableLightEffect(TableLightEffectType.Wave)
                {
                    Colors = new[] { "#FFD400", "#8b5cf6" }, Speed = 0.25f, DurationMs = 10000, Seat = 0
                };
                Assert.IsTrue(TableLightService.ValidateEffect(effect, out _));
                var json = TableLightService.BuildEffectJson(effect);
                Assert.AreEqual("{\"effect\":\"wave\",\"colors\":[\"#FFD400\",\"#8b5cf6\"],\"speed\":0.25,\"durationMs\":10000,\"seat\":0}", json);
            }
            finally { CultureInfo.CurrentCulture = originalCulture; }
        }

        [Test]
        public void InvalidValuesAreRejected()
        {
            var invalid = new[]
            {
                new TableLightEffect((TableLightEffectType)999),
                new TableLightEffect(TableLightEffectType.Pulse) { Speed = float.NaN },
                new TableLightEffect(TableLightEffectType.Pulse) { Speed = 5.1f },
                new TableLightEffect(TableLightEffectType.Pulse) { DurationMs = 199 },
                new TableLightEffect(TableLightEffectType.Pulse) { Seat = 4 },
                new TableLightEffect(TableLightEffectType.Pulse) { Seats = new[] { 0, -1 } },
                new TableLightEffect(TableLightEffectType.Pulse) { Seat = 0, Seats = new[] { 1 } },
                new TableLightEffect(TableLightEffectType.Pulse) { Colors = new[] { "#GG0000" } },
                new TableLightEffect(TableLightEffectType.Pulse) { Colors = new string[0] }
            };
            Assert.IsFalse(TableLightService.ValidateEffect(null, out _));
            foreach (var effect in invalid)
            {
                Assert.IsFalse(TableLightService.ValidateEffect(effect, out var error));
                Assert.IsNotEmpty(error);
                Assert.Throws<System.ArgumentException>(() => TableLightService.BuildEffectJson(effect));
            }
        }

        [Test]
        public void MultipleSeatsAndLowerDurationBoundaryAreAccepted()
        {
            var effect = new TableLightEffect(TableLightEffectType.Fill) { Seats = new[] { 0, 3 }, DurationMs = 200 };
            Assert.IsTrue(TableLightService.ValidateEffect(effect, out _));
            var json = TableLightService.BuildEffectJson(effect);
            Assert.AreEqual("{\"effect\":\"fill\",\"durationMs\":200,\"seats\":[0,3]}", json);
        }

        private sealed class RecordingTransport : IFinkTransport
        {
            public int SendCount { get; private set; }
            public string Method { get; private set; }
            public string Path { get; private set; }
            public string Json { get; private set; }

            public void Prepare() { }
            public UniTask LoadBootstrapDataAsync(PlayerService players, ConfigService config) => UniTask.CompletedTask;
            public UniTask<FinkPauseState> GetPauseStateAsync() => UniTask.FromResult(new FinkPauseState());
            public UniTask<bool> SendAsync(PendingDelivery delivery) => UniTask.FromResult(true);

            public UniTask<FinkResponse> SendLightRequestAsync(string method, string path, string json)
            {
                SendCount++;
                Method = method;
                Path = path;
                Json = json;
                return UniTask.FromResult(new FinkResponse(200, true, "{\"success\":true,\"applied\":true}", null));
            }
        }
    }
}
