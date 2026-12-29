# Individual appointment lifecycle

Use the [creation fixture](uc-01-01.md) and the same trusted Development actor. Host the API on loopback. The actor is server configuration. Client-supplied account IDs and roles do not grant access.

## UC-01.02 · View an appointment

Use the booking ID returned by confirmation. For example, from the [PowerShell example](uc-01-01.md#p1-13--reproduce-a-confirmation) run

```powershell
$id = ($first.Content | ConvertFrom-Json).bookingId
$url = "http://127.0.0.1:5188/api/bookings/$id"
$detail = Invoke-RestMethod $url
$detail.items[0].reservations
$detail.history
```

GET returns 200 and Cache-Control no-store. The summary includes booking number, status, service date, station, currency, total and any predecessor or successor ID. The single retail item contains vehicle registration, saved service and tax details and its reservation sequence. A released interval retains its release timestamp. History and change entries are ordered by time then event ID. Read monetary amounts from the historical item snapshot. Registration and station display names come from the current directory.

A different customer's ID and a missing booking produce the same 404. Successful reads require both an active account and its active primary person. The endpoint performs a read-only query within one repeatable-read transaction and returns no internal actor keys or privileged approval records.

## UC-01.03 · Cancel or move

Read the active reservation ID from GET. Post a JSON object to one of these routes with one Idempotency-Key header. Use a new key per intended change, repeat the same key and body to recover a successful response.

| Route below /api/bookings/{id}/items/{itemId} | Request fields |
|---|---|
| POST /cancellations | reservationId, reason |
| POST /reschedules | reservationId, reason, stationId, startUtc and optional approval |

The reservation ID is a precondition. A stale selection, occupied interval, already started service or changed retry returns 409. A different account receives 404. Provide a nonblank reason up to 250 characters. A missing key or invalid body returns 400. Invalid eligibility, horizon or target lead time returns 422. The staff decision uses the **current** start, while the new time follows the standard one-hour lead and 30-day horizon.

```powershell
$item = $detail.items[0]
$active = $item.reservations | Where-Object { !$_.releasedAtUtc }
$base = "$url/items/$($item.itemId)"
$change = @{
    reservationId = $active.reservationId
    reason = 'Customer requested a later time'
    stationId = $detail.stationId
    startUtc = ([datetimeoffset]$active.startUtc).AddMinutes(15).UtcDateTime.ToString('o')
}
$headers = @{ 'Idempotency-Key' = [guid]::NewGuid().ToString('N') }
Invoke-RestMethod "$base/reschedules" -Method Post -Headers $headers -ContentType application/json -Body ($change | ConvertTo-Json)
```

For cancellation send only reservationId and reason to the cancellations route. After a successful move use GET again to obtain the new active reservation before making another change. HTTP 200 confirms success. Cancellation charges zero, releases all active quarter hours and retains the appointment for history.

Self-service is available exactly two hours before start and earlier. Within two hours a customer receives 403. The Development desk fixture uses server-configured Booking__StaffActor matching Booking__Actor and Booking__StaffStationId matching the original station GUID. The active staff person can handle a late unstarted appointment at that station. Cross-station desk moves are denied. Neither staff nor the customer may change a started appointment. The change record retains the actual person, reason and both snapshots.

A same-station, same-local-day move keeps the booking, item and quoted price. A station or date change creates a linked booking and leaves the original visible with Replaced status. New eligibility, quote and staffing are checked inside the same transaction. A changed replacement quote requires the customer's explicit approval object containing serviceVersionId, priceVersionId, total and currency matching the current offer. A stale approval or staff attempt to approve for the customer fails. These are individual retail appointments. Corporate quota and credit belong to later milestones.

The SQL transaction releases the former slots provisionally before checking the replacement, allowing overlapping moves within the original window. Failures, including a late audit failure, roll back both sides. The original stays active until a replacement commits. After an uncertain transport failure retry with the same key. The stored response is scoped to the account and operation and compares the actor, path IDs, reason, reservation and target.

When the server returns a 409 with a quote, present the amount, currency and version identifiers to the customer. After the customer agrees, copy that quote into approval on the reschedule request. SQL resolves the current offer again. A mismatch cannot commit. The desk role cannot approve a changed offer. Supply a distinct development staff identity and an explicit server-side station scope for late handling. Never set those through a request header.
