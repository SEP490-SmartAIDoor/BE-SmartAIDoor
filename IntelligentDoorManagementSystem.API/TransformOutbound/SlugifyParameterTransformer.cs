namespace IntelligentDoorManagementSystem.API.TransformOutbound;

public class SlugifyParameterTransformer : IOutboundParameterTransformer
{
    private readonly HashSet<string> _excludedControllers = new()
    {
        "auth",
        "data",
        "model",
        "predict"
    };

    public string TransformOutbound(object value)
    {
        if (value == null)
            return null;

        string input = value.ToString();

        // Remove "Controller" suffix
        input = input.Replace("Controller", "");

        // Convert to kebab case
        string output = string.Concat(
                input.Select((x, i) => i > 0 && char.IsUpper(x) ? "-" + x.ToString() : x.ToString())
            )
            .ToLower();

        // Add 's' only if not in excluded list
        if (!_excludedControllers.Contains(output) && !output.EndsWith("s", StringComparison.OrdinalIgnoreCase))
        {
            output += "s";
        }

        return output;
    }
}