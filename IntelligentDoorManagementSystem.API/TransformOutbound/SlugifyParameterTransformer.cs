namespace IntelligentDoorManagementSystem.API.TransformOutbound;

public class SlugifyParameterTransformer : IOutboundParameterTransformer
{
    public string TransformOutbound(object value)
    {
        if (value == null)
            return null;

        string input = value.ToString();
        
        input = input.Replace("Controller", "");
        if (!input.EndsWith("s", StringComparison.OrdinalIgnoreCase))
        {
            input += "s";
        }

        string output = string.Concat(
                input.Select((x, i) => i > 0 && char.IsUpper(x) ? "-" + x.ToString() : x.ToString())
            )
            .ToLower();

        return output;
    }
}