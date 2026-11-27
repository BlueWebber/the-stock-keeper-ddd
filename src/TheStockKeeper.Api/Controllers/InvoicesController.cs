using Microsoft.AspNetCore.Mvc;
using TheStockKeeper.Api.Contracts;
using TheStockKeeper.Api.Errors;
using TheStockKeeper.Application.Common;
using TheStockKeeper.Application.Invoices;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Api.Controllers;

[ApiController]
[Route("invoices")]
public sealed class InvoicesController(
    GetInvoicesHandler getInvoices,
    IssueInvoiceHandler issueInvoice,
    IDocumentCounters counters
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

        return Ok(invoices.Select(InvoiceSummaryResponse.From));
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

    [HttpPost]
    public async Task<IActionResult> Issue(
        [FromBody] IssueInvoiceRequest request,
        CancellationToken ct
    )
    {
        // [Required] has run: the required fields are present here.
        var result = await issueInvoice.HandleAsync(
            new IssueInvoiceCommand
            {
                CounterpartyId = request.CounterpartyId!.Value,
                IssueDate = request.IssueDate!.Value.UtcDateTime,
                BuyNumber = request.BuyNumber,
                LastIssued = request.LastIssued!.Value,
                Lines =
                [
                    .. request.Lines.Select(line => new IssueInvoiceLine
                    {
                        ProductId = line.ProductId!.Value,
                        Version = line.Version!.Value,
                        Quantity = line.Quantity!.Value,
                        UnitPrice = line.UnitPrice,
                        // Contract rule: no discount sent means none.
                        Discount = line.Discount ?? 0m,
                        TaxRate = line.TaxRate!.Value,
                    }),
                ],
            },
            ct
        );

        if (result is not Success<InvoiceSummary> { Content: var invoice })
        {
            return result.ToProblem(this);
        }

        // 201 with the new row; no Location header until GET invoices/{id} exists.
        return Created((string?)null, InvoiceSummaryResponse.From(invoice));
    }
}
