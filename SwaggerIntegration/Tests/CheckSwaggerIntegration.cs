using NUnit.Framework;
using SwaggerIntegration.Common;
using Assert = NUnit.Framework.Assert;

namespace SwaggerIntegration.Tests;

[TestFixture]
public class CheckSwaggerIntegration
{
    private SwaggerContractValidator _validator;
    private Requests _requests;

    private readonly string _baseUrl = "https://fakerestapi.azurewebsites.net/";
    private string _swaggerUrl;

    [SetUp]
    public void Setup()
    {
        _requests = new Requests(_baseUrl);
        _validator = new SwaggerContractValidator();
        _swaggerUrl = $"{_baseUrl}swagger/v1/swagger.json";
    }
    
    [Test]
    public async Task CheckSwaggerGetMethod()
    {
        var response = await _requests.GetAsync<string>("api/v1/Activities");
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        await _validator.ContractValidation(
            _swaggerUrl,
            "/api/v1/Activities",
            "get",
            200,
            response.Content);
    }

    [Test]
    public async Task CheckSwaggerPostMethod()
    {
        var bodyRequest = new
        {
            id = 0,
            title = "Test Activity",
            dueDate = DateTime.UtcNow,
            completed = true
        };
        var response = await _requests.PostAsync<string>("api/v1/Activities", bodyRequest);
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        await _validator.ContractValidation(
            _swaggerUrl,
            "/api/v1/Activities",
            "post",
            200,
            response.Content, bodyRequest);       
    }
}