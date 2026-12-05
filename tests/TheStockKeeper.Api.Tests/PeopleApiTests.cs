using System.Net;
using System.Net.Http.Json;
using TheStockKeeper.Api.Tests.Support;

namespace TheStockKeeper.Api.Tests;

public sealed class PeopleApiTests(StockKeeperApi api) : IClassFixture<StockKeeperApi>
{
    private readonly HttpClient _client = api.Client;

    [Fact]
    public async Task A_registered_person_comes_back_normalized_and_appears_under_their_role()
    {
        var response = await _client.PostAsJsonAsync(
            "people",
            new
            {
                name = "  Mona Adel ",
                email = "Mona@Example.COM",
                phone = "+20 100 000 0001",
                role = "Customer",
            }
        );

        var person = await Wire.Json(response, HttpStatusCode.Created);
        Assert.Equal("Mona Adel", person.GetProperty("name").GetString());
        Assert.Equal("mona@example.com", person.GetProperty("email").GetString());
        Assert.Equal("01000000001", person.GetProperty("phone").GetString());

        var id = person.GetProperty("id").GetGuid();
        var customers = await _client.GetFromJsonAsync<List<PersonRow>>("people?role=Customer");
        var suppliers = await _client.GetFromJsonAsync<List<PersonRow>>("people?role=Supplier");
        Assert.Contains(customers!, row => row.Id == id);
        Assert.DoesNotContain(suppliers!, row => row.Id == id);
    }

    [Fact]
    public async Task Blank_optional_fields_count_as_not_sent()
    {
        var response = await _client.PostAsJsonAsync(
            "people",
            new
            {
                name = "Karim",
                email = "  ",
                phone = "01000000002",
                note = "",
                role = "Supplier",
            }
        );

        var person = await Wire.Json(response, HttpStatusCode.Created);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, person.GetProperty("email").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, person.GetProperty("note").ValueKind);
    }

    [Fact]
    public async Task Every_field_that_breaks_a_rule_is_answered_under_its_name()
    {
        var response = await _client.PostAsJsonAsync(
            "people",
            new
            {
                name = "Karim",
                email = "karim.example.com",
                phone = "0101234567",
                role = "Employee",
            }
        );

        Assert.Equal(
            [
                "email: email.notExactlyOneAt",
                "phone: phone.disallowedLength { allowed = 11 }",
                "role: role.disallowedRole { allowed = \"Customer, Supplier\" }",
            ],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }

    [Fact]
    public async Task A_person_with_no_way_to_reach_them_is_refused_as_a_whole()
    {
        var response = await _client.PostAsJsonAsync(
            "people",
            new { name = "Karim", role = "Customer" }
        );

        Assert.Equal(
            ["(general): person.mustHaveEmailOrPhone"],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }

    [Fact]
    public async Task Missing_required_fields_are_a_400_in_the_same_shape()
    {
        var response = await _client.PostAsJsonAsync("people", new { phone = "01000000003" });

        Assert.Equal(
            ["name: request.required", "role: request.required"],
            await Wire.Problem(response, HttpStatusCode.BadRequest)
        );
    }

    [Fact]
    public async Task Listing_needs_a_known_role()
    {
        Assert.Equal(
            ["role: request.required"],
            await Wire.Problem(await _client.GetAsync("people"), HttpStatusCode.BadRequest)
        );
        Assert.Equal(
            ["role: role.disallowedRole { allowed = \"Customer, Supplier\" }"],
            await Wire.Problem(
                await _client.GetAsync("people?role=Employee"),
                HttpStatusCode.UnprocessableEntity
            )
        );
    }

    private sealed record PersonRow(Guid Id, string Name);
}
