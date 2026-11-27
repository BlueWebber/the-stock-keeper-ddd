using Microsoft.AspNetCore.Mvc;
using TheStockKeeper.Api.Contracts;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.Products;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Api.Controllers;

[ApiController]
[Route("products")]
public sealed class ProductsController(
    GetProductsHandler getProducts,
    CreateProductHandler createProduct
) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] GetProductsRequest request,
        CancellationToken ct
    )
    {
        var result = await getProducts.HandleAsync(
            new GetProductsQuery { Page = request.Page },
            ct
        );
        if (result is not Success<IReadOnlyCollection<ProductSummary>> { Content: var products })
        {
            return result.ToProblem(this);
        }

        return Ok(products.Select(ProductSummaryResponse.From));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken ct
    )
    {
        var result = await createProduct.HandleAsync(
            new CreateProductCommand
            {
                Name = request.Name,
                // Contract rule: no quantity sent means none in storage yet.
                QuantityInStorage = request.QuantityInStorage ?? 0,
                // [Required] has run: both prices are present here.
                BuyPrice = request.BuyPrice!.Value,
                SellPrice = request.SellPrice!.Value,
                Note = request.Note,
                NextRestock = request.NextRestock,
            },
            ct
        );

        if (result is not Success<ProductSummary> { Content: var product })
        {
            return result.ToProblem(this);
        }

        // 201 with the new row, so the table can insert it without refetching. No Location header until
        // GET products/{id} exists.
        return Created((string?)null, ProductSummaryResponse.From(product));
    }
}
