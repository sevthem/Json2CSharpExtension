using System.Text;
using System.Text.Json;
using Humanizer;

namespace Json2CSharpLib;

public static class JsonCSharpConvertion
{
    public static string ConvertCore(string text)
    {
        try
        {
            using var jObject = JsonDocument.Parse(text.Trim());
            return GetString(jObject.RootElement, 0);
        }
        catch (JsonException)
        {
            try
            {
                using var jObject = JsonDocument.Parse($"[{text.Trim()}]");
                return GetString(jObject.RootElement, 0);
            }
            catch (JsonException)
            {
                try
                {
                    using var jObject = JsonDocument.Parse($"{{{text.Trim()}}}");
                    return GetString(jObject.RootElement, 0);
                }
                catch (JsonException)
                {
                    throw;
                }
            }
        }
    }

    private static string GetString(JsonElement jObject, int classNum, string propertyName = "") => jObject.ValueKind switch
    {
        JsonValueKind.Object => GetStringFromObject(jObject, classNum, propertyName),
        JsonValueKind.Array => GetStringFromArray(jObject, classNum, propertyName),
        JsonValueKind.String => GetStringFromString(jObject, classNum),
        JsonValueKind.Number => GetStringFromNumber(jObject, classNum),
        JsonValueKind.True or JsonValueKind.False => GetStringFromBoolean(jObject, classNum),
        JsonValueKind.Null => GetStringFromNull(classNum),
        _ => string.Empty,
    };

    private static string GetStringFromBoolean(JsonElement jObject, int classNum)
    {
        return $"{GetIntent(classNum)}{jObject.GetBoolean().ToString().ToLower()}";
    }

    private static string GetStringFromNull(int classNum)
    {
        return $"{GetIntent(classNum)}null";
    }

    private static string GetStringFromNumber(JsonElement jObject, int classNum)
    {
        return GetIntent(classNum) + (jObject.TryGetDecimal(out var decimalValue)
            ? $"{decimalValue}m"
            : jObject.TryGetInt32(out var intValue)
            ? intValue.ToString()
            : jObject.GetRawText());
    }

    private static string GetStringFromString(JsonElement jObject, int classNum)
    {
        var propertyValue = $"\"{jObject.GetString()}\"";

        if (propertyValue.IsGuid())
        {
            propertyValue = propertyValue.GetGuid();
        }
        else if (DateTime.TryParse(jObject.GetString(), out _))
        {
            propertyValue = propertyValue.GetDate();
        }

        return $"{GetIntent(classNum)}{propertyValue}";
    }

    private static string GetStringFromArray(JsonElement jObject, int classNum, string propertyName)
    {
        var className = GetClassName(jObject, propertyName);
        var outputStringBuilder = new StringBuilder($"new List<{className}>");

        if (jObject.EnumerateArray().Any())
        {
            outputStringBuilder.Append($"{Environment.NewLine}{GetIntent(classNum)}{{{Environment.NewLine}");
            var childrenText = jObject.EnumerateArray().Select(item => GetString(item, classNum + 1));
            outputStringBuilder.Append(string.Join($",{Environment.NewLine}", childrenText));
            outputStringBuilder.Append($"{Environment.NewLine}{GetIntent(classNum)}}}");
        }
        else
        {
            outputStringBuilder.Append("()");
        }

        return outputStringBuilder.ToString();
    }

    private static string GetStringFromObject(JsonElement jObject, int classNum, string propertyName = "")
    {
        var className = GetClassName(jObject, propertyName);
        if (string.IsNullOrWhiteSpace(className))
        {
            className = "Object";
        }

        var outputStringBuilder = new StringBuilder($"new {className}{Environment.NewLine}{GetIntent(classNum)}{{{Environment.NewLine}");
        var childrenText = jObject.EnumerateObject().Select(item => GetStringFromProperty(item, classNum + 1));
        outputStringBuilder.Append(string.Join($",{Environment.NewLine}", childrenText));
        outputStringBuilder.Append($"{Environment.NewLine}{GetIntent(classNum)}}}");

        return outputStringBuilder.ToString();
    }

    private static string GetStringFromProperty(JsonProperty jObject, int classNum)
    {
        var propertyName = jObject.Name.ClearPropertyName();
        var propertyValue = GetString(jObject.Value, classNum, propertyName);
        return $"{GetIntent(classNum)}{propertyName} = {propertyValue}";
    }

    private static string GetClassName(JsonElement jObject, string propertyName)
    {
        if (jObject.ValueKind == JsonValueKind.Array && jObject.EnumerateArray().Any())
        {
            var firstElement = jObject.EnumerateArray().First();
            if (firstElement.ValueKind != JsonValueKind.Object)
            {
                return firstElement.ValueKind.ToString().ToLower();
            }
        }
        else if (jObject.ValueKind != JsonValueKind.Object)
        {
            return jObject.ValueKind.ToString().ToLower();
        }

        if (propertyName.Contains("Audit", StringComparison.OrdinalIgnoreCase))
        {
            return "AuditData";
        }

        if (jObject.TryGetProperty("schemeData", out _))
        {
            return "Classification";
        }

        return Singularize(string.IsNullOrEmpty(propertyName) ? "Objects" : propertyName);
    }
    private static string Singularize(string value)
    {
        if (value.EndsWith("List", StringComparison.OrdinalIgnoreCase))
        {
            return value.Substring(0, value.Length - 4);
        }

        if (value.EndsWith("Data", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        return value.Singularize(inputIsKnownToBePlural: false);
    }

    private static string GetIntent(int classNum)
    {
        return new string('\t', classNum);
    }
}
