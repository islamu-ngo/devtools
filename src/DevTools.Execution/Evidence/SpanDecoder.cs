using System.Text.Json;

namespace DevTools.Execution.Evidence;

/// <summary>Decode diagnostics separately from the facts needed to attribute a body exception.</summary>
internal static class SpanDecoder
{
    internal static ReportSpan? Decode(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }
        string? trace = null, id = null, type = null, status = null;
        JsonElement parent = default, name = default, kind = default, source = default, message = default;
        JsonElement start = default, duration = default, tags = default, events = default;
        CompanionDefect defects = CompanionDefect.None;
        // Even an unknown or mistyped field must not remove a competing address from the index.
        foreach (var field in element.EnumerateObject())
        {
            switch (field.Name)
            {
                case "traceId": trace = Text(field.Value); break;
                case "spanId": id = Text(field.Value); break;
                case "spanType": type = Text(field.Value); break;
                case "status": status = Text(field.Value); break;
                case "parentSpanId": parent = field.Value; break;
                case "name": name = field.Value; break;
                case "kind": kind = field.Value; break;
                case "source": source = field.Value; break;
                case "statusMessage": message = field.Value; break;
                case "startTimeMs": start = field.Value; break;
                case "durationMs": duration = field.Value; break;
                case "tags": tags = field.Value; break;
                case "events": events = field.Value; break;
                default: defects |= CompanionDefect.Record; break;
            }
        }
        if (trace is null)
        {
            return null;
        }
        if (string.IsNullOrWhiteSpace(type) || name.ValueKind != JsonValueKind.String || Text(kind) != "Internal" ||
            Text(source) is not ("TUnit" or "TUnit.Lifecycle") || status is not ("Unset" or "Error") ||
            message.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.String) ||
            parent.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.String))
        {
            defects |= CompanionDefect.Record;
        }
        if (!ProducerReport.ValidDuration(start) || !ProducerReport.ValidDuration(duration))
        {
            defects |= CompanionDefect.Timing;
        }
        var attributes = ReadTags(tags, ref defects);
        ExceptionIdentity identity = ReadType(attributes, "error.type");
        bool exception = ReadEvents(events, ref identity, ref defects);
        if (identity.Conflicting)
        {
            defects |= CompanionDefect.Record;
        }
        return new ReportSpan(TraceId: trace, SpanId: id, SpanType: type, ParentSpanId: Text(parent),
            Status: status, Tags: attributes, HasEvents: events.ValueKind != JsonValueKind.Undefined,
            HasException: status == "Error" && exception, Exception: identity, Defects: defects);
    }

    private static ExceptionIdentity ReadType(Dictionary<string, string?> tags, string key) =>
        tags.TryGetValue(key, out string? name) ? new(name, string.IsNullOrWhiteSpace(name)) : default;

    private static bool ReadEvents(JsonElement events, ref ExceptionIdentity identity, ref CompanionDefect defects)
    {
        bool exception = false;
        if (events.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in events.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    defects |= CompanionDefect.Record;
                    continue;
                }
                string? name = null;
                ExceptionIdentity eventType = default;
                JsonElement timestamp = default;
                foreach (var field in item.EnumerateObject())
                {
                    switch (field.Name)
                    {
                        case "name": name = Text(field.Value); break;
                        case "timestampMs": timestamp = field.Value; break;
                        case "tags": eventType = ReadType(ReadTags(field.Value, ref defects), "exception.type"); break;
                        default: defects |= CompanionDefect.Record; break;
                    }
                }
                if (name is null)
                {
                    defects |= CompanionDefect.Record;
                }
                if (name == "exception")
                {
                    exception = true;
                    identity = identity.Combine(eventType);
                }
                if (!ProducerReport.ValidDuration(timestamp))
                {
                    defects |= CompanionDefect.Timing;
                }
            }
        }
        else if (events.ValueKind != JsonValueKind.Undefined)
        {
            defects |= CompanionDefect.Record;
        }
        return exception;
    }

    private static Dictionary<string, string?> ReadTags(JsonElement tags, ref CompanionDefect defects)
    {
        var result = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (tags.ValueKind == JsonValueKind.Undefined)
        {
            return result;
        }
        if (tags.ValueKind != JsonValueKind.Array)
        {
            defects |= CompanionDefect.Record;
            return result;
        }
        foreach (var item in tags.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                defects |= CompanionDefect.Record;
                continue;
            }
            string? key = null, value = null;
            bool knownFields = true;
            foreach (var field in item.EnumerateObject())
            {
                switch (field.Name)
                {
                    case "key": key = Text(field.Value); break;
                    case "value": value = Text(field.Value); break;
                    default: knownFields = false; break;
                }
            }
            if (!knownFields || key is null || value is null)
            {
                defects |= CompanionDefect.Record;
                value = null;
            }
            // A readable key still competes even when its value or record is malformed.
            if (key is not null && !result.TryAdd(key, value))
            {
                defects |= CompanionDefect.Record;
                result[key] = null;
            }
        }
        return result;
    }

    private static string? Text(JsonElement field) => field.ValueKind == JsonValueKind.String ? field.GetString() : null;
}
