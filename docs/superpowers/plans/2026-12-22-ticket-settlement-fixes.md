# Ticket Settlement Fixes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tickets settle only on an approved receipt, storage fees are always correct, and the web app works with the live, login-protected API.

**Architecture:** The web app gets two small pure classes that hold the review rules, and its pages call them. The API gets one pure fee calculator that `CitationApi` applies whenever a ticket is read or saved. The fee update at driver login is removed.

**Tech Stack:** Blazor WebAssembly (net7.0), ASP.NET Core Web API (net8.0), Firestore, NUnit 3.13.3.

**Spec:** `docs/superpowers/specs/2026-12-22-ticket-settlement-fixes-design.md`

**Repositories:** WEB = `C:\Users\Wawa\Documents\GitHub\LokataAdministrative2`. API = `C:\Users\Wawa\Documents\GitHub\LOKATAImpoundmentManagement.WebService`.

## Global Constraints

- API address: `https://impoundment-api-235529148324.asia-southeast1.run.app`
- Storage fee = days charged x the daily rate saved on the ticket. Total = violation fines + towing fee + storage fee.
- The impound day is day 1 and the upload day is charged. Days are Philippine calendar days (UTC+8).
- Counting stops at the approved receipt's upload day, else the newest receipt's upload day if it is pending, else today.
- Settled tickets keep their saved amounts.
- Submission dates are stored as text in `MM/dd/yyyy hh:mm tt`. Impound dates are stored as `yyyy-MM-dd`.
- No Android changes. The JSON field names `totalStorageFee`, `totalViolationFees` and `totalPayment` stay the same.
- Tests never write to the live Firestore.
- Work on branch `fix/ticket-settlement` in WEB and `fix/ticket-fees` in API. Do not push, merge or deploy without the owner's yes.

## Review Focus

1. The login expires while a review is open: the page says the decision was not saved and stays open. (Task 2)
2. The upload failed and the receipt has no file: it can't be approved and doesn't stop storage charges. (Tasks 2 and 5)
3. The ticket can't be loaded: the receipt can't be approved. It is not treated as "no impounded vehicle". (Task 2)
4. The impound date is missing or in the future: saved amounts are kept, or 1 day is charged. (Task 5)
5. A ticket is edited so that the vehicle is no longer impounded: no storage is charged. (Task 5)

---

### Task 1: Connect the web app to the live API

**Files:**
- Modify: `LokataAdministrative2/Program.cs` (HttpClient base address)
- Modify: `Services/PaymentChannelClient.cs`, `Services/RequirementClient.cs`, `Services/NotificationClient.cs`, `Services/UserClient.cs`
- Modify callers that pass `null!`: `Pages/SuperAdminPage/PaymentChannel.razor.cs`, `Pages/SuperAdminPage/Requirements.razor.cs`, `Pages/AdminPage/ImpoundedVehicle.razor.cs`, `Pages/UserPage/SubmittedRequirements.razor.cs`, `Pages/UserPage/UserSubmittedReciept.razor.cs`
- Create: `LokataAdministrative2.Tests/LokataAdministrative2.Tests.csproj`, `LokataAdministrative2.Tests/FakeHandler.cs`, `LokataAdministrative2.Tests/ClientLoginTests.cs`

**Interfaces:**
- Produces: `FakeHandler(HttpStatusCode status = OK, string json = "null") : HttpMessageHandler` with `List<HttpRequestMessage> Requests` and `HttpClient CreateClient()` (base address `http://test/`).

- [ ] **Step 1: Create the branch and the test project.** Target `net7.0`, set `<RollForward>Major</RollForward>`, use the same NUnit, adapter and Test SDK versions as the API's `ImpoundmentManagement.Domain.Test`, reference the web project, and add it to `LokataAdministrative2.sln`.
- [ ] **Step 2: Write the failing tests**

```csharp
[Test] public async Task PaymentChannelClient_sends_login_on_every_request()
{
    var h = new FakeHandler();
    var c = new PaymentChannelClient(h.CreateClient());
    await c.GetAllRequest("t"); await c.GetRequestById("1", "t");
    await c.PostRequest(new(), "t"); await c.PutRequest(new(), "t"); await c.DeleteRequest("1", "t");
    Assert.That(h.Requests, Has.Count.EqualTo(5));
    Assert.That(h.Requests.Select(r => r.Headers.Authorization?.ToString()), Is.All.EqualTo("Bearer t"));
}
// RequirementClient_sends_login_on_every_request: same five calls and assertions.
// NotificationClient_sends_login: PostRequest(new(), "t"), one request, "Bearer t".
// UserClient_sends_login: GetRequestById("N01", "t"), one request, "Bearer t".
```

- [ ] **Step 3: Run and see them fail.** `dotnet test LokataAdministrative2.Tests`. Expected: the four tests fail on a null Authorization header.
- [ ] **Step 4: Implement.** In the four clients, make `AuthenticateToken` set the Bearer header as `ImpoundingAreaClient` does, and call it first in every implemented request method.
- [ ] **Step 5: Pass the real login from the callers.** Replace each `null!` token argument with the page's `token` field, or `await tokenProvider.GetTokenAsync()` where the page has none. Check: `grep -rnE "Request(ById)?\(.*null!\)" LokataAdministrative2/Pages` returns nothing.
- [ ] **Step 6: Set the base address in `Program.cs`** to the API address in Global Constraints.
- [ ] **Step 7: Run** `dotnet test LokataAdministrative2.Tests`. Expected: 4 passed.
- [ ] **Step 8: Check in the browser.** Run the web app. Sign-in with a wrong username shows "Admin Not Found", which proves it reaches the API. The owner signs in with their own account and confirms that Payment Channels and Requirements load after a page refresh.
- [ ] **Step 9: Commit** `connect web app to Cloud Run API and send login on every request`

### Task 2: Receipt review

**Files:**
- Create: `LokataAdministrative2/Services/Review/ReceiptReview.cs`
- Modify: `Pages/UserPage/UserSubmittedReciept.razor.cs`, `Services/AdminClient/UserRecSubmissionClient.cs`, `Services/CitationClient.cs`, `Services/VehicleClient.cs`, `Pages/AdminPage/IssuedTicket.razor.cs`, `Pages/AdminPage/ImpoundedVehicle.razor.cs`
- Test: `LokataAdministrative2.Tests/ReceiptReviewTests.cs`

**Interfaces:**
- Consumes: `FakeHandler` from Task 1.
- Produces, in namespace `LokataAdministrative2.Services.Review`:

```csharp
public enum ApproveBlock { None, TicketMissing, NoFile, DocumentsMissing, DocumentsNotApproved }

public static class ReceiptReview
{
    public static ApproveBlock CheckApprove(FileRequirement? receipt, CitationDto? ticket, UserRequirement? documents);
    public static bool SettlesTicket(FileRequirement? receipt, CitationDto? ticket);
    public static UserReceipt Copy(UserReceipt source);   // new UserReceipt and new FileRequirement
}
```

- [ ] **Step 1: Write the failing tests.** Helpers: `Ticket(bool impounded)`, `Docs(params bool[] approved)` with `Id = "d"`, and `File(bool approved = false, bool declined = false)` with `FileUrl = "u"`.

```csharp
[Test] public void Approve_rules()
{
    Assert.That(CheckApprove(File(), Ticket(false), null), Is.EqualTo(ApproveBlock.None));
    Assert.That(CheckApprove(File(), Ticket(true), Docs(true, true)), Is.EqualTo(ApproveBlock.None));
    Assert.That(CheckApprove(File(), Ticket(true), Docs(true, false)), Is.EqualTo(ApproveBlock.DocumentsNotApproved));
    Assert.That(CheckApprove(File(), Ticket(true), null), Is.EqualTo(ApproveBlock.DocumentsMissing));
    Assert.That(CheckApprove(File(), Ticket(true), new UserRequirement { Id = null }), Is.EqualTo(ApproveBlock.DocumentsMissing));
    Assert.That(CheckApprove(File(), Ticket(true), Docs()), Is.EqualTo(ApproveBlock.DocumentsMissing));
    Assert.That(CheckApprove(File(), null, Docs(true)), Is.EqualTo(ApproveBlock.TicketMissing));
    Assert.That(CheckApprove(new FileRequirement(), Ticket(false), null), Is.EqualTo(ApproveBlock.NoFile));
}

[Test] public void Only_an_approved_receipt_without_impounded_vehicle_settles()
{
    Assert.That(SettlesTicket(File(approved: true), Ticket(false)), Is.True);
    Assert.That(SettlesTicket(File(declined: true), Ticket(false)), Is.False);
    Assert.That(SettlesTicket(File(approved: true), Ticket(true)), Is.False);
    Assert.That(SettlesTicket(File(approved: true), null), Is.False);
    Assert.That(SettlesTicket(File(approved: true), new CitationDto()), Is.False);   // vehicle details missing
}

[Test] public void Deciding_on_a_copy_leaves_the_original_alone()
{
    var original = new UserReceipt { Id = "r", TctNo = "T1", Receipt = File() };
    var copy = Copy(original);
    copy.Receipt!.IsApproved = true;
    Assert.That(original.Receipt!.IsApproved, Is.False);
    Assert.That((copy.Id, copy.TctNo, copy.Receipt.FileUrl), Is.EqualTo(("r", "T1", "u")));
}

[Test] public void Saving_with_an_expired_login_throws()
{
    var http = new FakeHandler(HttpStatusCode.Unauthorized).CreateClient();
    Assert.ThrowsAsync<HttpRequestException>(() => new UserRecSubmissionClient(http).PutRequest(new(), "t"));
    Assert.ThrowsAsync<HttpRequestException>(() => new CitationClient(http).PutRequest(new(), "t"));
}
```

- [ ] **Step 2: Run and see them fail.** `dotnet test LokataAdministrative2.Tests`. Expected: build error, `ReceiptReview` not found.
- [ ] **Step 3: Implement `ReceiptReview`.** `CheckApprove` checks in enum order.
- [ ] **Step 4: Make both `PutRequest` methods throw on failure** with `EnsureSuccessStatusCode()`.
- [ ] **Step 5: Rewrite the page logic in `UserSubmittedReciept`:**
  - `ViewReceipt` clears `InputText`, sets `Receipt = ReceiptReview.Copy(receipt)`, and loads the ticket with `citationClient.GetByTctNo` and the documents with `userRequirement.GetByTctNo`.
  - `ApproveReceipt` calls `CheckApprove`. `None` sets approved and clears declined. The other results show an info alert: TicketMissing "Ticket could not be loaded.", NoFile "No file was uploaded with this receipt.", DocumentsMissing "The owner hasn't submitted the requirements.", DocumentsNotApproved "Approve the submitted requirements first."
  - `DeclineReceipt` always sets declined and clears approved.
  - `SendNotification` keeps the "Required to approve or decline receipt" check, then saves the copy, settles and saves the ticket if `SettlesTicket`, and sends the notification, in that order. On success it puts the copy in the list and closes.
  - Remove the fields `approvedReceipt`, `declinedReceipt` and `subjectForImpound`, and the methods `CheckFileUrl`, `CheckApproveRequirements` and `CheckCitationReceiptIsImpounded`.
- [ ] **Step 6: Remove `CheckTctNoHasImpoundVehicle` from `VehicleClient`.** Nothing uses it now. It answered "not impounded" whenever the request failed.
- [ ] **Step 7: Handle a failed save.** In `SendNotification`, `IssuedTicket.UpdateChanges` and `ImpoundedVehicle.ClaimedVehicle`, catch `HttpRequestException`, show an error alert "Not saved. Please sign in again and retry.", and leave the popup open.
- [ ] **Step 8: Run** `dotnet test LokataAdministrative2.Tests`. Expected: 8 passed. Then `dotnet build LokataAdministrative2.sln`. Expected: 0 errors.
- [ ] **Step 9: Commit** `fix receipt review so only an approved receipt settles a ticket`

### Task 3: Document review

**Files:**
- Create: `LokataAdministrative2/Services/Review/DocumentReview.cs`
- Modify: `Pages/UserPage/SubmittedRequirements.razor.cs`, `Services/AdminClient/UserReqSubmissionClient.cs`
- Test: `LokataAdministrative2.Tests/DocumentReviewTests.cs`

**Interfaces:**
- Produces: `DocumentReview.Copy(UserRequirement source) : UserRequirement` (copies every file too) and `DocumentReview.CanSend(UserRequirement review) : bool`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void Copy_keeps_every_file_and_earlier_decisions()
{
    var saved = new UserRequirement { Id = "d", Requirements = new() {
        new() { FileName = "OR", IsApproved = true }, new() { FileName = "CR" } } };
    var copy = DocumentReview.Copy(saved);
    copy.Requirements![1].IsDeclined = true;
    Assert.That(copy.Requirements.Select(r => r.FileName), Is.EqualTo(new[] { "OR", "CR" }));
    Assert.That(copy.Requirements[0].IsApproved, Is.True);
    Assert.That(saved.Requirements[1].IsDeclined, Is.False);
}

[Test] public void Can_send_when_any_document_is_decided()
{
    UserRequirement With(params FileRequirement[] f) => new() { Requirements = f.ToList() };
    Assert.That(DocumentReview.CanSend(With(new FileRequirement { IsDeclined = true })), Is.True);
    Assert.That(DocumentReview.CanSend(With(new FileRequirement { IsApproved = true }, new FileRequirement())), Is.True);
    Assert.That(DocumentReview.CanSend(With(new FileRequirement())), Is.False);
    Assert.That(DocumentReview.CanSend(new UserRequirement()), Is.False);
}
```

- [ ] **Step 2: Run and see them fail.** Expected: build error, `DocumentReview` not found.
- [ ] **Step 3: Implement `DocumentReview`.**
- [ ] **Step 4: Update the page.** `ViewRequirement` works on a copy and clears `InputText`. `SendNotification` checks `CanSend`, then saves the whole copy, so files that weren't touched stay on the record. Remove `approvedRequirements` and `declinedRequirements`. Make the client's `PutRequest` throw on failure, and handle it as in Task 2, Step 7.
- [ ] **Step 5: Run** `dotnet test LokataAdministrative2.Tests`. Expected: 10 passed.
- [ ] **Step 6: Commit** `keep document reviews separate between drivers`

### Task 4: API dates

**Needs the owner's yes first:** merge pull request 23 in `mikejosua/LOKATAImpoundmentManagement.WebService`. It has no conflicts, and merging does not deploy.

**Files:**
- Create: `ImpoundmentManagement.Data/Time/PhilippineTime.cs`
- Modify: `ImpoundmentManagement.Domain/APIs/UserSidesAPIs/UploadFileApi.cs`, `ImpoundmentManagement.Data/Repositories/MainSideRepos/UserReceiptsRepo.cs`, `UserRequirementsRepo.cs` (same folder), `ImpoundmentManagement.Domain.Test/ImpoundmentManagement.Domain.Test.csproj` (reference Domain)
- Test: `ImpoundmentManagement.Domain.Test/PhilippineTimeTests.cs`. Delete the placeholder `UnitTest1.cs`.

**Interfaces:**
- Produces, in namespace `ImpoundmentManagement.Data.Time`:

```csharp
public static class PhilippineTime
{
    public static DateOnly Today { get; }
    public static string Stamp(DateTime utc);                 // "MM/dd/yyyy hh:mm tt", invariant culture, UTC+8
    public static DateTime? ParseStamp(string? text);         // same format; null when it doesn't match
    public static T? Newest<T>(IEnumerable<T> items, Func<T, string?> stamp) where T : class;   // unreadable dates rank oldest
}
```

- [ ] **Step 1: After the merge, update `master` and create the branch `fix/ticket-fees`.**
- [ ] **Step 2: Write the failing tests**

```csharp
[Test] public void Stamp_uses_the_Philippine_day()
    => Assert.That(PhilippineTime.Stamp(new DateTime(2027, 3, 4, 16, 5, 0, DateTimeKind.Utc)), Is.EqualTo("03/05/2027 12:05 AM"));

[Test] public void Newest_compares_dates_not_text()
    => Assert.That(PhilippineTime.Newest(new[] { "12/30/2026 09:00 AM", "01/03/2027 09:00 AM", "bad" }, s => s), Is.EqualTo("01/03/2027 09:00 AM"));

[Test] public void Newest_knows_afternoon_is_after_morning()
    => Assert.That(PhilippineTime.Newest(new[] { "01/03/2027 01:00 PM", "01/03/2027 11:00 AM" }, s => s), Is.EqualTo("01/03/2027 01:00 PM"));

[Test] public void Newest_of_nothing_is_null()
    => Assert.That(PhilippineTime.Newest(Array.Empty<string>(), s => s), Is.Null);
```

- [ ] **Step 3: Run and see them fail.** `dotnet test ImpoundmentManagement.Domain.Test`. Expected: build error, `PhilippineTime` not found.
- [ ] **Step 4: Implement `PhilippineTime`.** Use a fixed 8-hour offset, because the Philippines has no daylight saving time.
- [ ] **Step 5: Use it.** Both methods in `UploadFileApi` write `PhilippineTime.Stamp(DateTime.UtcNow)`. In both repositories, `GetByTctNo` drops `OrderBy("DateSubmitted")` and returns `Newest(...) ?? new()`.
- [ ] **Step 6: Run** `dotnet test ImpoundmentManagement.Domain.Test`. Expected: 4 passed.
- [ ] **Step 7: Commit** `use Philippine time for submissions and pick the newest by date`

### Task 5: Fee calculator

**Files:**
- Create: `ImpoundmentManagement.Domain/Fees/TicketFeeCalculator.cs`
- Test: `ImpoundmentManagement.Domain.Test/TicketFeeCalculatorTests.cs`

**Interfaces:**
- Consumes: `PhilippineTime.ParseStamp` and `PhilippineTime.Newest`.
- Produces: `TicketFeeCalculator.Apply(CitationDto ticket, IEnumerable<UserReceiptDto> receipts, DateOnly today) : void`. It sets `TotalViolationFees`, `TotalStorageFee` and `TotalPayment` on `ticket.PaymentSummary`.

Rules the tests don't make obvious:
- A settled ticket or one with no `PaymentSummary` is left alone.
- `TotalViolationFees` is the sum of `Violations[].Fine`. When `Violations` is null, the saved value is kept.
- Receipts without a `FileUrl` or a readable date are ignored.
- If several receipts are approved, the earliest one counts.
- The start date is `VehicleDescription.DateImpounded`, then `PlaceApprehended.Date`. If neither can be read, the saved storage fee is kept.

- [ ] **Step 1: Write the failing tests.** Helper `Ticket()`: unsettled, impounded `2027-03-01`, storage rate 100, towing 500, one fine of 1000. Helper `R(string day, bool approved = false, bool declined = false, string url = "u")`: receipt stamped `"{day} 09:00 AM"`. `Storage(ticket, today, receipts...)` applies the calculator and returns `TotalStorageFee`.

```csharp
static readonly DateOnly Mar10 = new(2027, 3, 10);

[Test] public void Impound_day_is_day_one() => Assert.That(Storage(Ticket(), new(2027, 3, 1)), Is.EqualTo(100));
[Test] public void No_receipt_charges_to_today() => Assert.That(Storage(Ticket(), Mar10), Is.EqualTo(1000));
[Test] public void Approved_receipt_stops_on_upload_day() => Assert.That(Storage(Ticket(), Mar10, R("03/05/2027", approved: true)), Is.EqualTo(500));
[Test] public void Pending_receipt_pauses_on_upload_day() => Assert.That(Storage(Ticket(), Mar10, R("03/05/2027")), Is.EqualTo(500));
[Test] public void Declined_receipt_does_not_stop_charges() => Assert.That(Storage(Ticket(), Mar10, R("03/05/2027", declined: true)), Is.EqualTo(1000));
[Test] public void Second_upload_after_a_decline_counts() => Assert.That(Storage(Ticket(), Mar10, R("03/05/2027", declined: true), R("03/08/2027")), Is.EqualTo(800));
[Test] public void Receipt_without_a_file_is_ignored() => Assert.That(Storage(Ticket(), Mar10, R("03/05/2027", url: "")), Is.EqualTo(1000));

[Test] public void Works_across_new_year()
{
    var t = Ticket(); t.VehicleDescription!.DateImpounded = "2026-12-29";
    Assert.That(Storage(t, new(2027, 1, 9), R("12/30/2026", declined: true), R("01/03/2027")), Is.EqualTo(600));
}

[Test] public void Future_impound_date_charges_one_day()
{
    var t = Ticket(); t.VehicleDescription!.DateImpounded = "2027-03-20";
    Assert.That(Storage(t, Mar10), Is.EqualTo(100));
}

[Test] public void Unreadable_impound_date_keeps_the_saved_storage_fee()
{
    var t = Ticket(); t.VehicleDescription!.DateImpounded = null; t.PaymentSummary!.TotalStorageFee = 300;
    Assert.That(Storage(t, Mar10), Is.EqualTo(300));
}

[Test] public void Vehicle_no_longer_impounded_has_no_storage_fee()
{
    var t = Ticket(); t.VehicleDescription!.IsImpounded = false;
    Assert.That(Storage(t, Mar10), Is.EqualTo(0));
}

[Test] public void Total_adds_fines_towing_and_storage()
{
    var t = Ticket(); Storage(t, Mar10, R("03/05/2027", approved: true));
    Assert.That(t.PaymentSummary!.TotalPayment, Is.EqualTo(2000));
}

[Test] public void Missing_rates_count_as_zero()
{
    var t = Ticket(); t.PaymentSummary!.StorageRate = null; t.PaymentSummary.TowingRate = null;
    Storage(t, Mar10);
    Assert.That((t.PaymentSummary.TotalStorageFee, t.PaymentSummary.TotalPayment), Is.EqualTo((0d, 1000d)));
}

[Test] public void Settled_ticket_keeps_saved_amounts()
{
    var t = Ticket(); t.IsSettled = true; t.PaymentSummary!.TotalStorageFee = 1; t.PaymentSummary.TotalPayment = 2;
    Storage(t, Mar10);
    Assert.That((t.PaymentSummary.TotalStorageFee, t.PaymentSummary.TotalPayment), Is.EqualTo((1d, 2d)));
}
```

- [ ] **Step 2: Run and see them fail.** Expected: build error, `TicketFeeCalculator` not found.
- [ ] **Step 3: Implement `Apply`.** Days = stop date - start date + 1, with a minimum of 1.
- [ ] **Step 4: Run** `dotnet test ImpoundmentManagement.Domain.Test`. Expected: 18 passed.
- [ ] **Step 5: Commit** `add ticket fee calculator`

### Task 6: Use the calculator everywhere

**Files:**
- Modify: `ImpoundmentManagement.Domain/APIs/MainSideAPIs/CitationApi.cs`, `ImpoundmentManagement.Domain/APIs/UserSidesAPIs/UserApi.cs`, `ImpoundmentManagement.Data/Repositories/MainSideRepos/UserReceiptsRepo.cs`, `ImpoundmentManagement.WebApi/Controllers/MainSideControllers/CitationController.cs`, `ImpoundmentManagement.Lab/Testing/MainSide/MainSideTests.cs`

**Interfaces:**
- Consumes: `TicketFeeCalculator.Apply` and `PhilippineTime.Today`.
- Produces: `CitationApi(CitationRepository citations, UserReceiptsRepo receipts)`, `ICitationService.UpdateAsync(CitationDto dto) : Task`, `UserReceiptsRepo.GetAllByTctNo(string tctNo) : Task<List<UserReceiptDto>>`, `UserReceiptsRepo.GetAllByLicenseNo(string licenseNo) : Task<List<UserReceiptDto>>`.

These methods read Firestore directly, so they're checked by build, by the read-only Lab suite, and by hand in Task 7.

- [ ] **Step 1: Add the two receipt queries.** Each uses one `WhereEqualTo` and no ordering.
- [ ] **Step 2: Apply the calculator to reads in `CitationApi`.** `Get` and `GetByTctNo` use `GetAllByTctNo`. `GetAllCitation` uses `GetAllByLicenseNo`. `GetAll` loads all receipts once and groups them by ticket number. Pass a missing ticket (null, or no `Id`) through unchanged.
- [ ] **Step 3: Apply it to saves.** `Add` calculates with no receipts. `UpdateAsync` loads the saved ticket first: if that one is settled, it keeps the saved `PaymentSummary`. Otherwise it sets `IsSettled` to false for the calculation, applies the calculator, restores the incoming `IsSettled`, and saves. `Update` calls `UpdateAsync`.
- [ ] **Step 4: Wait for the save.** `CitationController.Put` becomes `async Task` and awaits `UpdateAsync`. Today it answers before saving, so claiming a vehicle can be overwritten by the slower ticket save, which marks it impounded again.
- [ ] **Step 5: Remove the fee update from `UserApi.Login`**, along with `ComputePaymentSummary`, `citationRepo` and `notifRepo`. Remove `ComputePaymentSummary` and the commented-out block from `CitationApi`.
- [ ] **Step 6: Update the constructor call in the Lab's `MainSideTests`.**
- [ ] **Step 7: Run** `dotnet build ImpoundmentManagement.sln` (0 errors) and `dotnet test ImpoundmentManagement.Domain.Test` (18 passed). Then run `dotnet run --project ImpoundmentManagement.Lab -- MainSide`. It only reads live data. Expected: no failures.
- [ ] **Step 8: Commit** `calculate ticket fees on every read and save`

### Task 7: Deploy and check

**Needs the owner's yes first.** The owner runs the deployment because it uses their Google account.

- [ ] **Step 1: Merge `fix/ticket-fees` into the API's `master`**, by pull request.
- [ ] **Step 2: Deploy** from the API folder in PowerShell. Existing service settings are kept.

```powershell
gcloud run deploy impoundment-api --source . --region asia-southeast1 --project impoundment-4db01
```

- [ ] **Step 3: Check protection.** `GET /api/paymentchannel` without a login returns 401.
- [ ] **Step 4: Check the flow with test accounts and a test ticket**, created by the owner:
  - A ticket impounded 4 days ago shows 5 days of storage in the driver app.
  - Decline a receipt: the ticket stays Unsettled and the driver can upload again.
  - Approve the documents, then the new receipt, then claim the vehicle: the ticket becomes Settled and the vehicle leaves the driver's impounded list.
  - A ticket without an impounded vehicle becomes Settled when its receipt is approved.
- [ ] **Step 5: Merge `fix/ticket-settlement` into the web app's `master`**, by pull request.

## Not covered by this plan

- **Hosting the web app.** Its old domain is gone, so it needs a new home before an office can use it. Until then it runs locally.
- **Automatic deployment.** Pull request 23's workflow needs its Google Cloud identity, three GitHub secrets and one variable. GitHub also rejects the workflow file at startup, and the cause isn't known yet.
