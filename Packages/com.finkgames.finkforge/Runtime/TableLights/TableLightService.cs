using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using FinkForge.Transport;

namespace FinkForge.TableLights
{
    internal sealed class TableLightService
    {
        private readonly IFinkTransport _transport;

        public event Action<TableLightResponse> ResponseReceived;

        public TableLightService(IFinkTransport transport)
        {
            _transport = transport;
        }

        public void SendEvent(string type, int? seatId, int[] seats, string intensity)
        {
            if (string.IsNullOrWhiteSpace(type)) return;
            SendAsync("POST",
                "/v1/lights/event",
                BuildEventJson(type.Trim(),
                    seatId,
                    seats,
                    intensity))
                .Forget();
        }

        public void SetTurn(int? seatId)
        {
            SendAsync("PATCH",
                "/v1/lights/state",
                seatId.HasValue
                ? "{\"turn\":" + seatId.Value + "}"
                : "{\"turn\":null}")
                .Forget();
        }

        public void SetTimer(int durationMs, int? seatId)
        {
            if (durationMs < 1000 || durationMs > 600000) return;
            var timer = "{\"durationMs\":" + durationMs;
            if (seatId.HasValue) timer += ",\"seat\":" + seatId.Value;
            timer += "}";
            SendAsync("PATCH",
                "/v1/lights/state",
                "{\"timer\":" + timer + "}")
                .Forget();
        }

        public void ClearTimer()
        {
            SendAsync("PATCH",
                "/v1/lights/state",
                "{\"timer\":null}")
                .Forget();
        }

        public void ClearState()
        {
            SendAsync("DELETE",
                "/v1/lights/state",
                null)
                .Forget();
        }

        public void PlayEffect(TableLightEffect effect)
        {
            if (!ValidateEffect(effect, out var error))
            {
                UnityEngine.Debug.LogWarning("[Fink Forge] Table light effect was not sent: " + error);
                return;
            }

            var json = BuildEffectJson(effect);
            SendAsync("POST", "/v1/lights/effect", json).Forget();
        }

        internal static bool ValidateEffect(TableLightEffect effect, out string error)
        {
            error = null;

            if (effect == null)
            {
                error = "Effect is required.";
                return false;
            }

            if (!TryGetEffectName(effect.Effect, out _))
            {
                error = "Unknown effect type.";
                return false;
            }

            if (effect.Speed.HasValue &&
                (float.IsNaN(effect.Speed.Value) || effect.Speed.Value < 0.25f || effect.Speed.Value > 5f))
            {
                error = "Speed must be between 0.25 and 5.";
                return false;
            }

            if (effect.DurationMs is < 200 or > 10000)
            {
                error = "Duration must be between 200 and 10000 ms.";
                return false;
            }

            if (effect.Seat.HasValue && effect.Seats != null)
            {
                error = "Specify either seat or seats, not both.";
                return false;
            }

            if (effect.Seat.HasValue && !IsValidSeat(effect.Seat.Value))
            {
                error = "Seat must be between 0 and 3.";
                return false;
            }

            if (effect.Seats != null)
            {
                if (effect.Seats.Length == 0)
                {
                    error = "Seats must not be empty.";
                    return false;
                }

                if (effect.Seats.Any(seat => !IsValidSeat(seat)))
                {
                    error = "Each seat must be between 0 and 3.";
                    return false;
                }
            }

            if (effect.Colors == null) return true;
            if (effect.Colors.Length is < 1 or > 3)
            {
                error = "Specify one to three colors.";
                return false;
            }

            if (effect.Colors.All(IsValidColor)) return true;
            error = "Colors must use #RRGGBB format.";
            return false;

        }

        internal static string BuildEffectJson(TableLightEffect effect)
        {
            if (!ValidateEffect(effect, out var error))
                throw new ArgumentException(error, nameof(effect));

            TryGetEffectName(effect.Effect, out var name);
            var builder = new StringBuilder();
            builder.Append("{\"effect\":\"");
            builder.Append(name);
            builder.Append('"');

            if (effect.Colors != null)
            {
                builder.Append(",\"colors\":[");
                for (var i = 0; i < effect.Colors.Length; i++)
                {
                    if (i > 0)
                        builder.Append(',');

                    builder.Append('"').Append(effect.Colors[i]).Append('"');
                }
                builder.Append(']');
            }
            // JSON numbers use a dot even when the system language uses a comma.
            if (effect.Speed.HasValue)
                builder.Append(",\"speed\":").Append(effect.Speed.Value.ToString("R", CultureInfo.InvariantCulture));

            if (effect.DurationMs.HasValue)
                builder.Append(",\"durationMs\":").Append(effect.DurationMs.Value);

            if (effect.Seat.HasValue)
                builder.Append(",\"seat\":").Append(effect.Seat.Value);

            if (effect.Seats != null)
            {
                builder.Append(",\"seats\":[");
                for (var i = 0; i < effect.Seats.Length; i++)
                {
                    if (i > 0)
                        builder.Append(',');

                    builder.Append(effect.Seats[i]);
                }
                builder.Append(']');
            }
            builder.Append('}');
            return builder.ToString();
        }

        private static bool IsValidSeat(int seat) => seat >= 0 && seat <= 3;

        private static bool IsValidColor(string color)
        {
            if (color is not { Length: 7 } || color[0] != '#')
                return false;

            for (var i = 1; i < color.Length; i++)
            {
                var character = color[i];
                var isDigit = character is >= '0' and <= '9';
                var isLowercaseHex = character is >= 'a' and <= 'f';
                var isUppercaseHex = character is >= 'A' and <= 'F';

                if (!isDigit && !isLowercaseHex && !isUppercaseHex)
                    return false;
            }

            return true;
        }

        private static bool TryGetEffectName(TableLightEffectType effect, out string name)
        {
            name = effect switch
            {
                TableLightEffectType.Solid => "solid",
                TableLightEffectType.Breathe => "breathe",
                TableLightEffectType.Pulse => "pulse",
                TableLightEffectType.Flash => "flash",
                TableLightEffectType.Wave => "wave",
                TableLightEffectType.Chase => "chase",
                TableLightEffectType.Sparkle => "sparkle",
                TableLightEffectType.Rainbow => "rainbow",
                TableLightEffectType.Beacon => "beacon",
                TableLightEffectType.Heartbeat => "heartbeat",
                TableLightEffectType.Scan => "scan",
                TableLightEffectType.Fill => "fill",
                _ => null
            };

            return name != null;
        }

        private async UniTask SendAsync(string method, string path, string json)
        {
            FinkResponse response;
            try
            {
                response = await _transport.SendLightRequestAsync(method, path, json);
            }
            catch (Exception)
            {
                response = new FinkResponse(0, false, null, "Light request could not be completed.");
            }

            var result = CreateLightResponse(method, path, response);
            var listeners = ResponseReceived;
            if (listeners == null) return;

            foreach (Action<TableLightResponse> listener in listeners.GetInvocationList())
            {
                try { listener(result); }
                catch (Exception)
                {
                    UnityEngine.Debug.LogWarning("[Fink Forge] A table light response listener failed.");
                }
            }
        }

        internal static TableLightResponse CreateLightResponse(string method, string path, FinkResponse response)
        {
            if (response == null)
                return new TableLightResponse(method, path, 0, false, null, "No response was received.");

            bool? applied = null;
            if (!string.IsNullOrEmpty(response.Body))
            {
                var match = Regex.Match(response.Body, "\\\"applied\\\"\\s*:\\s*(true|false)(?=\\s*[,}])");
                if (match.Success) applied = match.Groups[1].Value == "true";
            }

            return new TableLightResponse(method, path, response.StatusCode, response.Success, applied, response.Message);
        }

        private static string BuildEventJson(string type, int? seatId, int[] seats, string intensity)
        {
            var json = "{\"type\":\"" + Escape(type) + "\"";
            if (seatId.HasValue) json += ",\"seat\":" + seatId.Value;
            if (seats is { Length: > 0 })
            {
                json += ",\"seats\":[";
                for (var index = 0; index < seats.Length; index++)
                {
                    if (index > 0) json += ",";
                    json += seats[index];
                }
                json += "]";
            }
            if (!string.IsNullOrWhiteSpace(intensity))
                json += ",\"intensity\":\"" + Escape(intensity) + "\"";
            return json + "}";
        }

        private static string Escape(string value) => value.Replace("\\", @"\\").Replace("\"", "\\\"");
    }
}
