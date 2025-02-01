namespace IntelligentDoorManagementSystem.API.TransformOutbound;

public class SlugifyParameterTransformer : IOutboundParameterTransformer
{
    public string TransformOutbound(object value)
    {
        if (value == null)
            return null;

        string input = value.ToString();
        string output = string.Concat(
                input.Select((x, i) => i > 0 && char.IsUpper(x) ? "-" + x.ToString() : x.ToString())
            )
            .ToLower()
            .Replace("controller", "");

        return output;
    }
}
