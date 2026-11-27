# Domain Events — The Stock Keeper

Events are listed in past tense, roughly in the order they happen across the business flow.

- **ProductRegistered** — a new product was added to the catalogue with its name, buy price, and sell price, and optionally the quantity already in storage (zero when not given). With a quantity above zero, its last restock is the day it was added; with none, it has never been restocked.
- **ProductDetailsChanged** — a product's descriptive details (e.g. name) were corrected.
- **ProductBuyPriceChanged** — the price we pay suppliers for a product was changed.
- **ProductSellPriceChanged** — the price we charge customers for a product was changed.
- **PersonRegistered** — a new person (individual or company) was recorded as either a customer or a supplier, with contact details and an optional note.
- **PersonContactDetailsChanged** — a person's name, phone, or email was changed.
- **PersonNoteChanged** — a person's note was set, edited, or cleared.
- **BuyInvoiceDrafted** — a buy invoice was started for a supplier.
- **BuyInvoiceLineAdded** — a product and quantity were added to a draft buy invoice, capturing the product's current buy price.
- **BuyInvoiceLineQuantityChanged** — the quantity on a draft buy invoice line was changed.
- **BuyInvoiceLineRemoved** — a line was removed from a draft buy invoice.
- **BuyInvoiceDiscountSet** — a fixed discount amount was set on a draft buy invoice (replacing any previous one).
- **BuyInvoiceDiscountRemoved** — the discount was removed from a draft buy invoice.
- **BuyInvoiceLinesRefreshed** — every line of a draft buy invoice was re-captured at the products' current buy prices and versions, after a confirm was rejected as stale.
- **BuyInvoiceConfirmed** — a buy invoice was finalised and is now immutable.
- **StockReceived** — stock of a product increased because a buy invoice was confirmed.
- **SellInvoiceDrafted** — a sell invoice was started for a customer.
- **SellInvoiceLineAdded** — a product and quantity were added to a draft sell invoice, capturing the product's current sell price.
- **SellInvoiceLineQuantityChanged** — the quantity on a draft sell invoice line was changed.
- **SellInvoiceLineRemoved** — a line was removed from a draft sell invoice.
- **SellInvoiceDiscountSet** — a fixed discount amount was set on a draft sell invoice (replacing any previous one).
- **SellInvoiceDiscountRemoved** — the discount was removed from a draft sell invoice.
- **SellInvoiceLinesRefreshed** — every line of a draft sell invoice was re-captured at the products' current sell prices and versions, after a confirm was rejected as stale.
- **SellInvoiceConfirmed** — a sell invoice was finalised and is now immutable.
- **StockIssued** — stock of a product decreased because a sell invoice was confirmed.
- **BuyReturnDrafted** — a return of goods to a supplier was started.
- **BuyReturnLineAdded** — a product and quantity were added to a draft buy return.
- **BuyReturnLineQuantityChanged** — the quantity on a draft buy return line was changed.
- **BuyReturnLineRemoved** — a line was removed from a draft buy return.
- **BuyReturnLinesRefreshed** — every line of a draft buy return was re-captured at the products' current versions, after a confirm was rejected as stale.
- **BuyReturnConfirmed** — a buy return was finalised and is now immutable.
- **StockReturnedToSupplier** — stock of a product decreased because a buy return was confirmed.
- **SellReturnDrafted** — a return of goods from a customer was started.
- **SellReturnLineAdded** — a product and quantity were added to a draft sell return.
- **SellReturnLineQuantityChanged** — the quantity on a draft sell return line was changed.
- **SellReturnLineRemoved** — a line was removed from a draft sell return.
- **SellReturnLinesRefreshed** — every line of a draft sell return was re-captured at the products' current versions, after a confirm was rejected as stale.
- **SellReturnConfirmed** — a sell return was finalised and is now immutable.
- **StockReturnedByCustomer** — stock of a product increased because a sell return was confirmed.
- **StockAdjusted** — stock of a product was corrected by hand (count, damage, loss, opening stock) with a reason.

## Rules

- **Stock may go negative.** Sales can be entered before the purchases that stocked them (overselling while the paperwork catches up), so confirming a sell invoice or buy return, or adjusting stock, is never rejected for the stock count. A negative count means purchases are missing from the records; showing it is a screen concern, not a rule.
- **Line quantities are at least one.** Every invoice and return line moves one unit or more.
- **Invoice line price is always the product price.** Line total = quantity × captured buy/sell price; it cannot be overridden per line.
- **Prices are independent.** The sell price may be below the buy price: selling at a loss is legitimate (clearing products before they expire). Any "sold at a loss" warning is a screen hint, not a rule.
- **A product is its stock.** Product and stock are the same row; its version (Postgres `xmin`) changes whenever its price, details, or stock count change.
- **Stale products block confirmation.** While a document (invoice or return) is a draft, each line remembers the product version it was added or refreshed against. On confirm, if any product's version is newer, the request fails and the user must refresh the draft (re-capturing every line in place) and try again. This is intentional: the product is single-user, and nothing may be confirmed against an outdated price or stock amount.
- **Versions are draft-only.** The version is only used for the confirm-time check and is not part of the confirmed document. A confirmed invoice or return is a snapshot of the past and is allowed to go stale.
- **Discount is one fixed amount per invoice.** It reduces the invoice total, never a line price. Applies to both buy and sell invoices; returns have no discount.
- **Returns carry quantities only, no prices.** Pricing returns at the current product price would create false balances when prices have changed since the original sale/purchase.
- **Returns are free-standing.** They name a person and products; they don't reference an original invoice and have no quantity cap.
- **Confirmed invoices and returns are immutable.** There is no cancellation; mistakes are corrected with a return or a stock adjustment.
- **One role per person, fixed at registration.** A person is either a customer or a supplier, never both, and the role never changes. Someone who both buys and supplies is registered twice, so each entry keeps its own contacts (e.g. work contacts as a supplier, personal contacts as a customer). People are never archived.
- **Roles gate documents.** Only customers appear on sell invoices/returns; only suppliers on buy invoices/returns.
- **Payments are out of scope.** Invoices record goods moving in and out only.
