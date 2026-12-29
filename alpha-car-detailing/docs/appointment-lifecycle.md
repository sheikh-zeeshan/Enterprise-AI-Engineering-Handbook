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
