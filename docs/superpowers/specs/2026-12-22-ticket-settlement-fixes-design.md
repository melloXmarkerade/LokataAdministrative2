# Ticket settlement fixes: design

Date: 2026-12-22
Status: approved 2026-12-22. Order revised the same day after checking the live servers.

## Why

LOKATA was a thesis project and is now being improved, both for use by a real office and as a portfolio piece. Today it can settle a ticket that was never paid, approve a receipt the admin declined, and charge the wrong storage fee. Its payment accounts can also be edited without logging in. These come before any new feature.

## Goals

1. Declining a receipt always declines it, and only an approved receipt can settle a ticket.
2. Storage fees are correct every time a ticket is opened, whether or not the driver has logged in.
3. Only signed-in staff can change payment accounts.
4. The web app and the Android app use the same server.

## Not included

- New features such as reports, a dashboard or online payment.
- Correcting tickets that are already settled. Their saved amounts stay as they are.
- Changes to the Android app. It already sends a login and reads the same fee fields.

## This would be a failure if

- A driver is charged for days after uploading a receipt that was approved.
- Staff or drivers are locked out because the API and the apps were updated in the wrong order.

## Rules

### Receipt review

- Approve and decline act only on the receipt that is open.
- Decline is always available. It doesn't depend on the driver's documents.
- For an impounded vehicle, a receipt can be approved only after all the driver's documents are approved. This is the rule today.
- A ticket without an impounded vehicle becomes Settled when its receipt is approved. A declined receipt leaves it Unsettled, and the driver can upload another.
- A ticket with an impounded vehicle becomes Settled when the vehicle is claimed. This is also the rule today.
- Opening a new submission clears every choice made on the previous one, for both receipts and documents.

### Storage fee

Storage fee = days charged x the daily rate saved on the ticket.
Total = violation fines + towing fee + storage fee.

- Counting starts on the date the vehicle was impounded, which is day 1.
- Counting stops on the first of these that applies:
  1. the upload day of the approved receipt;
  2. the upload day of the newest receipt, if it is still waiting for review;
  3. today.
- The upload day is charged.
- If a receipt is declined, counting continues as if it had not been uploaded, so the days spent in review are charged.
- Days are calendar days in Philippine time.
- A ticket with no storage or towing rate has a zero fee for that part.

Example: impounded 1 March at P100 a day, receipt uploaded 5 March, approved 8 March, claimed 10 March. Storage is 5 days, P500.

## Approaches considered

| Approach | Trade-off |
|---|---|
| **Calculate whenever a ticket is opened (picked)** | Always correct with nothing to schedule. Needs a clear stop date. |
| Update every night | Could notify drivers daily, but a missed run needs catching up. |
| Keep updating at login, but add up properly | Smallest change, but amounts are out of date until the driver logs in. |

It was recommended because the amount can always be worked out from dates already stored. The owner chose the receipt upload day as the stop date.

## What changes

### API (LOKATAImpoundmentManagement.WebService)

- Merge `claude/free-api-deployment-options-2e4051`, which adds driver logins and protects payment accounts, requirements, notifications and user records. A test merge into `master` had no conflicts.
- Add one fee calculator that takes the ticket, its receipts and today's date. Every place that returns or saves a ticket uses it, replacing the two separate calculations in `CitationApi` and `UserApi`.
- Save the calculated amounts when a ticket is updated or settled. Return a settled ticket's saved amounts without recalculating.
- Remove the fee update from driver login. It currently runs before the password is checked.
- Use `DateImpounded` as the start date. `PaymentSummary.Date` can't be used, because each login overwrote it.
- Compare receipt upload dates as dates. They are stored as text starting with the month, so a December 2026 receipt currently sorts after a January 2027 one and would be treated as the newest.
- Record new upload dates in Philippine time. Cloud Run's clock is normally UTC, which gives the wrong day for uploads before 8 a.m.

### Web app (LokataAdministrative2)

- Apply the receipt review rules above in `UserSubmittedReciept`, and the clearing rule in `SubmittedRequirements`.
- Let staff send a decision when every document was declined. This is blocked today.
- Send the login on every payment account, requirement, notification, driver lookup and impound check request. Several currently pass none.
- Point the app at the Cloud Run API the Android app uses.

## Order

Checked on 2026-12-22: the Cloud Run API already runs the version that requires a login, and `lokatamanagement.com` no longer exists. The web app still points at that address, so it can't reach any server today.

1. Web app: switch to the Cloud Run address and send the login on every request.
2. Web app: receipt and document review fixes.
3. API: merge pull request 23 (the login branch), then add the fee calculator.
4. API: deploy the new version to Cloud Run.

Merging does not deploy by itself. The automatic deployment is switched off until its GitHub settings are added, and those are currently empty. The owner approves the merge and the deployment separately.

## Testing

- Fee calculator (API unit tests): same day, several days, pending, approved and declined receipts, a second upload after a decline, a receipt spanning the new year, missing rates, and an upload just after midnight Philippine time.
- Receipt review (web unit tests): approve and decline, with and without an impounded vehicle, with approved, unapproved and missing documents, and two receipts opened one after the other.
- Payment accounts: changes are refused without a login and for a driver, and allowed for staff.
- Tests use made-up data and don't write to the live database.

## Calls made while writing this

These were not discussed, so check them:

- The impound day and the upload day are both charged.
- While a receipt is waiting for review, the driver sees the amount as of the upload day.
- Drivers no longer get the "Your fee has been increased" notification, because it was tied to the login update.
- Clearing earlier choices between submissions was added after finding that one driver's files can be saved onto another driver's record.

## Left to the builder

- Names and placement of the calculator and of the receipt decision logic.
- How receipts are loaded for the full ticket list, as long as it doesn't query once per ticket.
