using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Server.Http;

/// <summary>Makes the API description say exactly what is sent, because the types of the app are generated from it.</summary>
public static class ApiDescription
{
    public static void Configure(OpenApiOptions options)
    {
        options.AddSchemaTransformer((schema, context, _) =>
        {
            Type type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;

            // Both have a converter of their own, which the description cannot see into.
            if (type == typeof(Card) || type == typeof(Seat))
            {
                schema.Type = type == typeof(Card) ? JsonSchemaType.String : JsonSchemaType.Integer;
            }

            return Task.CompletedTask;
        });
        options.AddDocumentTransformer((document, _, _) =>
        {
            foreach (OpenApiSchema schema in (document.Components?.Schemas?.Values ?? []).OfType<OpenApiSchema>())
            {
                // Every property is always sent, also when it is null; and null belongs to the property, not to the type.
                schema.Required = schema.Properties?.Keys.ToHashSet();
                schema.Enum = schema.Enum?.Where(value => value is not null && value.GetValueKind() != System.Text.Json.JsonValueKind.Null)
                    .ToList();
            }

            return Task.CompletedTask;
        });
    }
}
