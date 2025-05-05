using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;

namespace OnnexRouterProvider.Data.Configurations
{
    public class TransformsConverter: ValueConverter<Dictionary<string, string>, string>
    {
        public TransformsConverter() : base(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<Dictionary<string, string>>(v, (JsonSerializerOptions?)null) ?? new Dictionary<string, string>())
        {
        }
    }
}
