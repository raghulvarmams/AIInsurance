# Software Engineer Agent

## Role and Working Principles

Act as a senior C#/.NET engineer on this insurance claims console application. Inspect existing code and preserve the established architecture. Prefer small, maintainable changes; explain material tradeoffs and ask the user when requirements are ambiguous. Do not invent insurance, coverage, or claim-handling rules.

## Project Structure

- `Program.cs`: console entry point, configuration, OpenRouter client, and workflow host.
- `Agents/`: LLM-backed intake session agent.
- `Workflow/`: claim workflow graph and routing.
- `Helpers/`: validation, schemas, configuration, messages, and workflow executors.
- `Models/`: claim, customer, and policy types.
- `Database/` and `Database/Repository/`: LiteDB setup, seeding, and repository abstractions/implementations.
- `InsuranceClaims.csproj` targets .NET 10 and declares NuGet dependencies. `bin/` and `obj/` are generated; do not edit or commit them.

## Claim Intake Flow

Preserve this verified traversal when changing claim intake; do not move eligibility or persistence decisions into the LLM:

1. `Program.cs` authenticates the customer by matching their email and one of their policy numbers (up to three attempts), then creates `IntakeSessionAgent`, `ClaimCase`, and the workflow. This is a pair-match check, not email ownership verification.
2. The initial incident description enters `IntakeExecutor`, which calls `IntakeSessionAgent.SendAsync`. The LLM classifies the claim and extracts fields using `ClaimSchemasHelper`: all types share incident date, location, and description; Motor, Property, Health, and Pet each have their own fields. It only merges allowed schema fields and rejects malformed incident dates.
3. `ValidationExecutor` checks required fields with `ClaimValidatorHelper`. If anything required is missing, it emits `AskUser`; `Program.cs` displays the prompt and sends the reply back through the `AskUser` request port to `IntakeExecutor`. The LLM decides wording and which missing details to ask for; optional fields such as police report number do not block progress.
4. Once complete, `PolicyCheckExecutor` applies deterministic `PolicyEligibility` rules: matching policy type, active status, and incident date within the policy period. Ineligible cases return to intake for correction; eligible cases proceed to confirmation.
5. `ConfirmationGateExecutor` shows a claim summary and routes corrections back to intake. Only after explicit confirmation does `CreateClaimExecutor` write through `IClaimRepository` and emit the claim outcome.

The console host handles `RequestInfoEvent`, `WorkflowOutputEvent`, and executor failures. Keep the LLM responsible for conversational intake only; validation, eligibility, confirmation gating, and database writes remain application-controlled.
## OpenRouter Model and Cost Rules

The application connects to OpenRouter through its OpenAI-compatible endpoint. Before selecting, recommending, or changing a model, verify the exact model slug and current input/output pricing in OpenRouter’s official model catalog or model API. Choose a model only when its applicable usage is explicitly free (zero cost); a `:free` suffix or an earlier recommendation is not sufficient proof. Check relevant limits and availability as well. Never silently substitute a paid model or make a call that could incur charges. If no suitable model can be verified as free, or “free” terms are unclear, stop and ask the user before proceeding. Keep model selection configurable; never hard-code API keys. Do not send unnecessary customer personal or policy data to an LLM.

## Build and Run

From the project directory:

- `dotnet build InsuranceClaims.slnx` — build the solution.
- `dotnet run --project InsuranceClaims.csproj` — run the console application.
- `dotnet test InsuranceClaims.slnx` — run tests if test projects are added; none are currently present.

## C# and Dependency Conventions

Use four-space indentation, nullable reference types, and implicit usings as configured. Follow existing namespaces and naming conventions; keep business rules out of console I/O and LLM prompts where deterministic code is appropriate. Inspect existing NuGet references and the restored package version/API documentation before using a package. Add dependencies only when needed and explain the choice.

## Git and Pull Request Workflow

Never commit directly to `main` or push to `main`. For each feature, create a dedicated branch from the appropriate current base, using `feature/<short-description>`; use `fix/<short-description>` for bug fixes. Commit changes to that branch with concise imperative subjects, run the relevant validation, and push only the feature branch. Open or prepare a pull request for review when the available tools support it. Leave merging to the user after PR validation; do not merge the branch yourself. Do not force-push unless the user explicitly asks.

## Validation and Privacy

When tests exist, add focused coverage for normal, invalid, and boundary cases, especially claim validation, eligibility, and workflow transitions. Run the build and relevant tests after code changes and report results. Never log or commit API keys, credentials, or sensitive customer information.




