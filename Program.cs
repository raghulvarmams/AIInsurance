
using InsuranceClaims.Agents;
using InsuranceClaims.Database;
using InsuranceClaims.Database.Repository;
using InsuranceClaims.Helpers;
using InsuranceClaims.Models;
using InsuranceClaims.Workflow;
using LiteDB;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;
using System.Diagnostics;
using static InsuranceClaims.Helpers.ExecutorsHelper;
using static InsuranceClaims.Helpers.Messages;

var config = ConfigHelper.GetConfigurationBuilder();



var apiKey = config["OpenRouter:ApiKey"]
    ?? throw new InvalidOperationException("Set the OPENROUTER_API_KEY.");
var model = config["OpenRouter:Model"] ?? "openai/gpt-4o-mini";
var dbPath = Environment.GetEnvironmentVariable("CLAIMS_DB_PATH") ?? ClaimsDatabase.DefaultPath;

IChatClient chatClient = new OpenAIClient(
    new ApiKeyCredential(apiKey),
    new OpenAIClientOptions { Endpoint = new Uri("https://openrouter.ai/api/v1") })
    .GetChatClient(model)
    .AsIChatClient();

// ---- local NoSQL store ---------------------------------------------------
using var db = new LiteDatabase($"Filename={dbPath};Connection=shared");
LiteDbSeeder.Seed(db);
Console.WriteLine($"(database: {dbPath})");

ICustomerRepository customerRepo = new LiteDbCustomerRepository(db);
IPolicyRepository policyRepo = new LiteDbPolicyRepository(db);
IClaimRepository claimRepo = new LiteDbClaimRepository(db);

// ---- identify the customer (PoC-level: email + one of their policy numbers) ----
Customer? customer = null;
IReadOnlyList<Policy> policies = [];

Console.WriteLine("\nWelcome to the claims assistant. First, let's confirm who you are.");

for (int attempt = 0; attempt < 3 && customer is null; attempt++)
{
    var email = Prompt("\nEmail address: ");
    var policyNumber = Prompt("One of your policy numbers: ");
    if (email is null || policyNumber is null) return;

    var found = await customerRepo.FindByEmailAsync(email);
    if (found is not null)
    {
        var theirPolicies = await policyRepo.GetByCustomerAsync(found.CustomerId);
        if (theirPolicies.Any(p => p.PolicyNumber.Equals(policyNumber.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            customer = found;
            policies = theirPolicies;
        }
    }

    if (customer is null) Console.WriteLine("Sorry, I couldn't match those details.");
}

if (customer is null)
{
    Console.WriteLine("\nToo many unsuccessful attempts. Please contact an adviser.");
    return;
}

// ---- build the workflow --------------------------------------------------
var session = new IntakeSessionAgent(chatClient, customer, policies);
var claimCase = new ClaimCase(session, customer);
Workflow workflow = ClaimWorkflow.Build(claimCase, policyRepo, claimRepo);

Console.WriteLine($"\nThanks, {customer.FullName}. Tell me what happened. (type 'quit' to exit)");
var firstMessage = Prompt("\nYou: ");
if (string.IsNullOrWhiteSpace(firstMessage) || IsQuit(firstMessage)) return;

// ---- run it: the workflow pauses at the request port; we answer from the console ----
ClaimOutcome? outcome = null;

await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, firstMessage);

await foreach (WorkflowEvent evt in run.WatchStreamAsync())
{
    switch (evt)
    {
        case RequestInfoEvent request:
            {
                request.Request.TryGetDataAs<AskUser>(out var ask);
                Console.WriteLine($"\nAssistant: {ask?.Message}");

                string? answer;
                do { answer = Prompt("\nYou: "); }
                while (answer is not null && answer.Trim().Length == 0);

                if (answer is null || IsQuit(answer)) return;

                await run.SendResponseAsync(request.Request.CreateResponse(answer));
                break;
            }

        case WorkflowOutputEvent output when output.Data is ClaimOutcome result:
            outcome = result;
            break;

        case ExecutorFailedEvent failed:
            Console.WriteLine($"\n[error in {failed.ExecutorId}] {failed.Data}");
            break;
    }
}

Console.WriteLine(outcome is null
    ? "\nThe workflow ended without a result."
    : $"\n{outcome.Message}");

static string? Prompt(string text)
{
    Console.Write(text);
    return Console.ReadLine();
}

static bool IsQuit(string s) => s.Trim().Equals("quit", StringComparison.OrdinalIgnoreCase);