using Microsoft.AspNetCore.Mvc;
using TheStockKeeper.Api.Contracts;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.Invoices;
using TheStockKeeper.Application.Time;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Api.Controllers;

[ApiController]
[Route("invoices")]
public sealed class InvoicesController(
    GetInvoicesHandler getInvoices,
    IssueSaleHandler issueSale,
    IssuePurchaseHandler issuePurchase,
    IDocumentCounters counters,
    ILocalTimeProvider time
) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] GetInvoicesRequest request,
        CancellationToken ct
    )
    {
        var result = await getInvoices.HandleAsync(
            new GetInvoicesQuery { Page = request.Page },
            ct
        );
        if (result is not Success<IReadOnlyCollection<InvoiceSummary>> { Content: var invoices })
        {
            return result.ToProblem(this);
        }

        return Ok(invoices.Select(invoice => InvoiceSummaryResponse.From(invoice, time)));
    }

    // What a new draft sends back as lastIssued: the 'invoice' counter's current value. A plain read, no rules.
    [HttpGet("last-issued")]
    public async Task<IActionResult> LastIssued(CancellationToken ct)
    {
        return Ok(
            new LastIssuedResponse
            {
                LastIssued = await counters.LastAsync(DocumentCounter.Invoice, ct),
            }
        );
    }

    // [Required] has run in both actions: the required fields are present here.
    [HttpPost("sales")]
    public async Task<IActionResult> IssueSale(
        [FromBody] IssueSaleRequest request,
        CancellationToken ct
    ) =>
        Issued(
            await issueSale.HandleAsync(
                new IssueSaleCommand
                {
                    Counterparty = request.Counterparty!.Value,
                    IssueDate = request.IssueDate!.Value,
                    LastIssued = request.LastIssued!.Value,
                    Lines =
                    [
                        .. request.Lines.Select(line => new IssueSaleLine
                        {
                            Product = line.Product!.Value,
                            Version = line.Version!.Value,
                            Quantity = line.Quantity!.Value,
                            // Contract rule: no discount sent means none.
                            Discount = line.Discount ?? 0m,
                            TaxRate = line.TaxRate!.Value,
                        }),
                    ],
                },
                ct
            )
        );

    [HttpPost("purchases")]
    public async Task<IActionResult> IssuePurchase(
        [FromBody] IssuePurchaseRequest request,
        CancellationToken ct
    ) =>
        Issued(
            await issuePurchase.HandleAsync(
                new IssuePurchaseCommand
                {
                    Counterparty = request.Counterparty!.Value,
                    IssueDate = request.IssueDate!.Value,
                    BuyNumber = request.BuyNumber,
                    LastIssued = request.LastIssued!.Value,
                    Lines =
                    [
                        .. request.Lines.Select(line => new IssuePurchaseLine
                        {
                            Product = line.Product!.Value,
                            Version = line.Version!.Value,
                            Quantity = line.Quantity!.Value,
                            UnitPrice = line.UnitPrice!.Value,
                            Discount = line.Discount ?? 0m,
                            TaxRate = line.TaxRate!.Value,
                        }),
                    ],
                },
                ct
            )
        );

    private IActionResult Issued(Result<InvoiceSummary> result)
    {
        if (result is not Success<InvoiceSummary> { Content: var invoice })
        {
            return result.ToProblem(this);
        }

        // 201 with the new row; no Location header until GET invoices/{id} exists.
        return Created((string?)null, InvoiceSummaryResponse.From(invoice, time));
    }
}
