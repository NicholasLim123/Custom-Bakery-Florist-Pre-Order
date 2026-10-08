# Butter & Bloom — Custom Bakery & Florist Pre-Order

ASP.NET Core 10 MVC / EF Core 10 / SQL Server. This branch continues the existing `rel/1.0` implementation.

## Tis my agent<br/>
![agent](images/agent.png)
<br/>
Majin Buu in the form of Kirby

## Features

- Responsive storefront with original cake and bouquet illustrations, searchable catalog, category filters, and customization.
- Live price estimates, session basket with multiple products, quantity, checkout, delivery contact details, order history, and cancellation.
- Server recalculates all prices: `(base price + selected option prices) × quantity`. Size and flavour require exactly one choice; extras allow at most three.
- Delivery must be at least two calendar days and 48 hours ahead, using Malaysia time. Cancellation is blocked at or within 48 hours of the slot start.
- Every pre-order consumes one delivery place, regardless of its item quantity. Date overrides supersede the default capacity (normally 5). Zero closes a slot.
- SQL Server serializable transactions and a shared database application lock serialize bookings, cancellations, rescheduling, status changes, and capacity edits across application instances.
- Duplicate checkout submissions reuse the same order. Product names, option names, and prices are captured as historical snapshots.
- Shop manager dashboard manages products, categories, option groups, option prices, time slots, date overrides, customer status, and order progress.
- Customer authentication and email verification from the original branch are retained; password confirmation, persistent login choice, account suspension checks, role protection, CSRF protection, and authentication throttling are added.
- Admin passwords are hashed. Existing plaintext admin accounts must be reset through the bootstrap command.
- EmailLog records verification email delivery outcomes without storing verification codes. Optional baker role is not needed for this implementation; managers handle order progress.

## Run locally

Requires .NET 10 SDK and SQL Server.

1. Set `ConnectionStrings__DefaultConnection` to your development SQL Server connection.
2. Set `SeedSampleCatalog=true` to opt into the sample cakes, bouquets, prices, and three slots.
3. Set `AdminBootstrap__Name` and `AdminBootstrap__Password` (at least 12 characters) to create or reset a manager account.
4. Run:

```powershell
dotnet restore "Custom Bakery & Florist Pre-Order.slnx"
dotnet run --project "Custom Bakery & Florist Pre-Order" -- --initialize
dotnet run --project "Custom Bakery & Florist Pre-Order" --urls http://localhost:5188
```

Initialization applies migrations and seeds only an empty catalog. It is explicit: starting the website never migrates an existing database automatically. Review migrations and back up data before initializing a real database. Remove bootstrap password settings after creating the admin account.

In Development, an optional ignored `appsettings.Development.local.json` overrides local configuration. Environment variables override that file.

For this workspace, a separate demo database `ButterBloom_Codex_20261007` was created on `.\\SQLEXPRESS04`. Its local configuration has a generated password for `shopmanager`; it is excluded from Git. A demo customer is `previewcustomer` / `Demo-Customer-2026!`. All of this is sample data.

## Catalog deletion

Managers can also delete unused time slots from **Delivery capacity → Time slots**. Deletion removes the slot's date overrides. Any slot referenced by an order, including a cancelled order, is protected; turn off Active once upcoming bookings are resolved to retire it. No database migration is required.

Managers can delete products, categories, option groups, and individual options from **Catalog & options**, with a confirmation before deletion. Products and options referenced by orders are protected to preserve order history. For an ordered product, turn off its availability instead.

Deleting an unused group also deletes its options. Categories must have no products or groups before deletion. Individual option deletion cannot leave fewer choices than the group's minimum selections. No database migration is required.

Run deletion checks using `--catalog-delete` with `WORKFLOW_TEST_CONNECTION` pointing to a fresh database whose name contains `ButterBloom_Codex_CatalogDelete_Test`.

## Thumbnails

Customers can upload or remove their profile picture through **My account → Edit profile picture**. Shop managers can upload, replace, or remove a product thumbnail through **Catalog & options → Edit**.

Uploads accept PNG, JPEG, and WebP files up to 2 MB. Generated filenames are stored in the existing Thumbnail fields, so no additional database migration is needed. Files live in `App_Data/thumbnails`, are excluded from Git, and are served through a restricted image endpoint. Keep that folder with the app when deploying or moving uploaded images.

Collection cards, customization, and basket items display product thumbnails. Missing or unrenderable images fall back to the sample cake or bouquet image; customer profiles use the sample avatar. Saving a product without a new file keeps its current thumbnail.

Run storage checks with `dotnet run --project tests/WorkflowChecks -- --thumbnails`. The isolated upload integration checks use `--thumbnail-http <local-config-path>`, a database named `ButterBloom_Codex_Thumbnail_Test…`, and a test server at port 5190.

## Email

Set `Email:Host`, `Email:Port`, `Email:FromAddress`, `Email:FromName`, and `SMTP_USERNAME` / `SMTP_PASSWORD` (or user secrets `Email:Username` / `Email:Password`) for SMTP with STARTTLS.

For local testing, set `Email:DeliveryMode=File` in Development. Messages go to `App_Data/mail/*.txt`, outside the public web root and excluded from Git. This mode is unavailable in Production. Real SMTP delivery was not exercised in the demo.

## Checks

```powershell
$env:WORKFLOW_TEST_CONNECTION = 'Server=.\\SQLEXPRESS04;Database=ButterBloom_Codex_Test_YourUniqueSuffix;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run --project tests/WorkflowChecks
```

The checks require a database name containing `ButterBloom_Codex_Test`. Use a fresh suffix for each run. They verify pricing, invalid selections, delivery notice, simultaneous bookings, snapshots, idempotency, the exact cancellation boundary, freed capacity, and default capacities.

A demo-specific HTTP check can also run after preparing the demo account/order and starting the preview:

```powershell
dotnet run --project tests/WorkflowChecks -- --http "Custom Bakery & Florist Pre-Order/appsettings.Development.local.json"
```

Browser verification covered registration, local email verification, customization, basket totals, checkout, order confirmation, and a 390px mobile layout. HTTP checks covered admin pages, role isolation, CSRF rejection, and refusing capacity below existing bookings.

## Database mapping

The existing tables satisfy the brief: Product = BaseProduct, ProductOptionGroup = OptionGroup, ProductOption = OptionItem, plus TimeSlot, SlotCapacityOverride, PreOrder, PreOrderItem, and PreOrderItemOption. ProductCategory, Customer, Admin, and EmailLog support the catalog and account workflows. Existing migrations are preserved; CompletePreOrderWorkflow adds the new fields, indexes, and email log.
