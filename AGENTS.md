# Repository Guidelines

## Project Structure

- `LabSamples.slnx` contains the .NET 10 solution.
- `src/LabSamples.Api/` contains controllers, JSON contracts, dependency injection, Problem Details, and OpenAPI configuration.
- `src/LabSamples.Core/` contains the sample model, business rules, and in-memory storage. Keep it independent of ASP.NET Core.
- `tests/LabSamples.Tests/` contains xUnit business-rule and HTTP integration tests. See `README.md` for API usage examples.

## Build, Test, and Run

Run these commands from the repository root with the .NET 10 SDK.

- `dotnet build LabSamples.slnx` restores dependencies and compiles the solution.
- `dotnet test LabSamples.slnx` runs the xUnit suite.
- `dotnet run --project src/LabSamples.Api -- --urls http://localhost:5080` starts the API locally. OpenAPI JSON is available at `/openapi/v1.json`.

## Coding Style and API Compatibility

Use four spaces for C# indentation, file-scoped namespaces, PascalCase for types and methods, and camelCase for parameters and locals. Follow the formatting of nearby code.

Keep HTTP concerns in controllers and sample rules in Core. Use `TimeProvider` for server-generated timestamps and emit UTC timestamps. Preserve case-sensitive IDs, consistent Problem Details responses, and the original receipt timestamp on retries. Keep new JSON properties optional to preserve compatibility with existing callers.

## Testing Guidelines

Use descriptive PascalCase test names that state the behavior and expected outcome, such as `DuplicatePreservesOriginalAndIdsAreCaseSensitive`. Test business rules directly and use `WebApplicationFactory<Program>` for HTTP contracts. Cover validation errors, duplicate registration, and concurrent requests when changing registration or receipt behavior. Run the full suite before opening a pull request.

## Commits and Pull Requests

The initial commit uses a short, descriptive subject. Follow that pattern and keep each commit focused. In pull requests, summarize the behavior change, include build and test results, and link related issues when available. Include example requests and responses when changing the API contract, and update the README and OpenAPI metadata where applicable.

## Security and Execution Boundaries

- Never hardcode or expose credentials, API keys, or secrets.
- Obtain explicit approval before accessing or modifying files outside the repository.
- Obtain approval before pushing, merging, or performing destructive Git operations.
- Explain why each new external dependency is needed before introducing it.

## Change Management

- Limit changes to the requested requirement. Keep business requirements as specified.
- Identify ambiguous requirements before implementation.
- Avoid unnecessary refactoring and architectural complexity.
- Preserve existing API contracts and business behavior unless changes are explicitly approved.

## Definition of Done

- Satisfy the approved acceptance criteria and verify that the solution builds.
- Run all existing and new tests and confirm they pass. Claim a pass only after successful execution.
- Review security and backward compatibility implications.
- Report actual verification results, deviations, and remaining risks.
