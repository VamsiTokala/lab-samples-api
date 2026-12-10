# Laboratory Sample Management API

Requires the .NET 10 SDK. From the repository root:

```powershell
dotnet build LabSamples.slnx
dotnet test LabSamples.slnx
dotnet run --project src/LabSamples.Api -- --urls http://localhost:5080
```

In a second PowerShell window:

```powershell
$base = 'http://localhost:5080'
$body = @{ id = 'LAB-001'; collectedAt = '2026-01-05T09:30:00+05:30' } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "$base/samples" -ContentType 'application/json' -Body $body
Invoke-RestMethod -Uri "$base/samples/LAB-001"
Invoke-RestMethod -Method Post -Uri "$base/samples/LAB-001/receive"
```

The OpenAPI document is at [`/openapi/v1.json`](http://localhost:5080/openapi/v1.json).

IDs are case-sensitive and accept 1–64 ASCII letters, digits, hyphens, or underscores. Registration returns HTTP 201 and a Location header. Duplicate IDs return HTTP 409. Use an ISO 8601 collection date-time with a UTC designator or numeric offset. Responses use UTC, and registration accepts historical collection times.

Receipt changes the status from Registered to Received and records a UTC receipt timestamp. Retrying receipt returns the same timestamp. Errors use Problem Details. The API accepts extra registration JSON properties, and clients should tolerate additional properties in responses.

Samples are stored in memory per process and are cleared on restart.
