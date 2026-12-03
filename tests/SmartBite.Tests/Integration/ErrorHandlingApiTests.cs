using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SmartBite.Contracts;

namespace SmartBite.Tests.Integration;

public class ErrorHandlingApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task UnexpectedException_Gives500WithoutTechnicalDetails()
    {
        var client = await api.SignedInClientAsync();

        var response = await client.PostAsJsonAsync(
            "api/nutrition/estimate/text",
            new EstimateTextRequest("гречка")
        );
        var problem = await response.ProblemAsync(HttpStatusCode.InternalServerError);
        var body = problem.ToString();

        Assert.Equal(
            "Сталася помилка на сервері. Спробуйте пізніше",
            problem.GetProperty("detail").GetString()
        );
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain(" at ", body);
    }

    [Fact]
    public async Task RequestWithoutToken_Gives401()
    {
        var response = await api.CreateClient().GetAsync("api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task BrokenJson_Gives400()
    {
        var client = await api.SignedInClientAsync();

        var response = await client.PostAsync(
            "api/products",
            new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json")
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
