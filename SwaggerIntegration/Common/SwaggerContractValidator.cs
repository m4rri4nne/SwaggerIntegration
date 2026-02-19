using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NJsonSchema;
using NJsonSchema.Validation;
using NSwag;

namespace SwaggerIntegration.Common;

public class SwaggerContractValidator
{
    private static OpenApiDocument? _cachedDocument;

    /// <summary>
    /// Load the swagger document from the given url.
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    public static async Task<OpenApiDocument> LoadDocument(string url)
    {
        _cachedDocument = await OpenApiDocument.FromUrlAsync(url);
        return _cachedDocument;
    }
    
    private static JsonSchema GetSchemaResponse(OpenApiDocument doc, string path,
        string method,
        int statusCode,
        string contentType = "application/json")
    {
        if (!doc.Paths.TryGetValue(path, out var pathItem))
            throw new Exception($"Path '{path}' not found in the swagger provided");

        if (!pathItem.TryGetValue(method, out var op))
            throw new Exception($"The method {method} isn't available for the path {path}");

        var statusKey = statusCode.ToString();

        if (!op.ActualResponses.TryGetValue(statusKey, out var response))
            throw new Exception($"Response {statusCode} isn't available for this path {path}");

        if (response.Content == null || !response.Content.Any())
            throw new Exception($"Response {statusCode} for {path} has no content.");

        var mediaType = response.Content
            .FirstOrDefault(c =>
                c.Key.StartsWith(contentType, StringComparison.OrdinalIgnoreCase));

        if (mediaType.Value == null)
            throw new Exception(
                $"The content type {contentType} isn't available for this path {path}. " +
                $"Available: {string.Join(", ", response.Content.Keys)}");

        return mediaType.Value.Schema;
    }

    private static JsonSchema GetSchemaRequest(
        OpenApiDocument doc,
        string path,
        string method,
        string contentType = "application/json")
    {
        if (!doc.Paths.TryGetValue(path, out var pathItem))
            throw new Exception($"Path '{path}' not found.");

        if (!pathItem.TryGetValue(method, out var operation))
            throw new Exception($"Method '{method}' not found for '{path}'.");

        var requestBody = operation.RequestBody;

        if (requestBody == null)
            throw new Exception($"No request body defined for {method} {path}");

        var mediaType = requestBody.Content
            .FirstOrDefault(c => 
                c.Key.StartsWith(contentType, StringComparison.OrdinalIgnoreCase));

        if (mediaType.Value == null)
            throw new Exception($"Content type {contentType} not found for request.");

        return mediaType.Value.Schema;
    }

    private static void ValidateSchema(string bodyResponse, JsonSchema schema)
    {
        var json = JToken.Parse(bodyResponse); // parse the json response
        var validator = new JsonSchemaValidator();

        var errors = validator.Validate(json, schema); // validate the json against the schema
        if (errors.Count == 0) return;
        var msg = string.Join("", errors.Select(e => $"{e.Path} -> {e.Kind}"));
        throw new Exception($"The response isn't valid against the schema {msg}");

    }
    
    public async Task ContractValidation(
        string swaggerUrl,
        string path,
        string method,
        int expectedStatusCode,
        string bodyResponse,
        object? requestBody = null)
    {
        //Arrange: Get the swagger document and the full schema:
        var doc = await LoadDocument(swaggerUrl);

        if (requestBody != null)
        {   
            var requestSchema = GetSchemaRequest(doc, path, method.ToLower());
            var requestJson = JsonConvert.SerializeObject(requestBody);
            ValidateSchema(requestJson, requestSchema);
        }
        
        // Validation of the response returned by the API
        var responseSchema = GetSchemaResponse(doc, path, method.ToLower(), expectedStatusCode);
        ValidateSchema(bodyResponse, responseSchema);
    }

}