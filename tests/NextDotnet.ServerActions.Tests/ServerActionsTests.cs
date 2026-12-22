using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace NextDotnet.ServerActions.Tests;

public sealed class ServerActionsTests
{
    private static async Task<WebApplication> StartAsync(string environment = "Development", Action<ServerActionsOptions>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<Greeter>();
        builder.Services.AddAuthentication("Cookies").AddCookie();
        builder.Services.AddAuthorization();
        builder.Services.AddServerActions(options =>
        {
            options.AddActionsFromAssemblyOf<SampleActions>();
            configure?.Invoke(options);
        });

        var app = builder.Build();
        app.MapServerActions();
        await app.StartAsync();
        return app;
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body, HttpResponseMessage Response)> CallAsync(
        WebApplication app, string id, string argsJson, Action<HttpRequestMessage>? configure = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/_server-actions/" + id)
        {
            Content = new StringContent($"{{\"args\":{argsJson}}}", Encoding.UTF8, "application/json"),
        };
        configure?.Invoke(request);
        var response = await app.GetTestClient().SendAsync(request);
        return (response.StatusCode, await response.Content.ReadFromJsonAsync<JsonElement>(), response);
    }

    [Fact]
    public async Task Runs_an_action_with_services_and_json_arguments()
    {
        await using var app = await StartAsync();

        var (status, body, _) = await CallAsync(app, "sample/greet", "[\"Ada\"]");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("Hello, Ada!", body.GetProperty("result").GetString());
        Assert.Equal(0, body.GetProperty("effects").GetArrayLength());
    }

    [Fact]
    public async Task Round_trips_objects_with_camel_case_names_and_enums_as_strings()
    {
        await using var app = await StartAsync();

        var (_, body, _) = await CallAsync(app, "sample/echo", """[{"id":1,"name":"Pen","color":"Green","tags":["a"]}]""");

        Assert.Equal("""{"id":1,"name":"Pen","color":"Green","tags":["a"]}""", body.GetProperty("result").GetRawText());
    }

    [Fact]
    public async Task Uses_the_default_of_an_argument_that_is_not_sent()
    {
        await using var app = await StartAsync();

        var (_, body, _) = await CallAsync(app, "sample/add", "[5]");

        Assert.Equal(15, body.GetProperty("result").GetInt32());
    }

    [Fact]
    public async Task Binds_a_form_converting_its_strings()
    {
        await using var app = await StartAsync();

        var (_, body, _) = await CallAsync(app, "sample/submit",
            """[null,{"$form":[["name","Pen"],["quantity","3"],["urgent","on"],["color","Green"],["tags","a"],["tags","b"]]}]""");

        var result = body.GetProperty("result");
        Assert.True(result.GetProperty("ok").GetBoolean());
        Assert.Equal("Pen x3 urgent=True Green [a,b]", result.GetProperty("data").GetString());
    }

    [Fact]
    public async Task Binds_the_files_of_a_multipart_form()
    {
        await using var app = await StartAsync();
        var content = new MultipartFormDataContent
        {
            { new StringContent("""[null,{"$form":[["name","Pen"],["quantity","1"],["attachment",{"$file":0}]]}]"""), "args" },
        };
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes("hello"));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(file, "file", "note.txt");

        var response = await app.GetTestClient().PostAsync("/_server-actions/sample/submit", content);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.EndsWith("file=note.txt:hello", body.GetProperty("result").GetProperty("data").GetString());
    }

    [Fact]
    public async Task Gives_the_raw_form()
    {
        await using var app = await StartAsync();

        var (_, body, _) = await CallAsync(app, "sample/raw", """[{"$form":[["x","1"],["x","2"]]}]""");

        Assert.Equal("1|2", body.GetProperty("result").GetString());
    }

    [Fact]
    public async Task Turns_validation_errors_into_a_failed_state()
    {
        await using var app = await StartAsync();

        var (status, body, _) = await CallAsync(app, "sample/submit", """[null,{"$form":[["name",""],["quantity","99"]]}]""");

        var result = body.GetProperty("result");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(result.GetProperty("ok").GetBoolean());
        Assert.Equal("VALIDATION_FAILED", result.GetProperty("code").GetString());
        Assert.Equal("Enter a name.", result.GetProperty("fieldErrors").GetProperty("name")[0].GetString());
        Assert.True(result.GetProperty("fieldErrors").TryGetProperty("quantity", out _));
    }

    [Fact]
    public async Task Records_effects_cookies_and_stops_at_a_redirect()
    {
        await using var app = await StartAsync();

        var (status, body, response) = await CallAsync(app, "sample/effects", "[]");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("session=abc", StringComparison.Ordinal));
        Assert.Equal(
            """[{"type":"revalidatePath","path":"/items","kind":"layout"},{"type":"revalidateTag","tag":"items","profile":"max"},{"type":"updateTag","tag":"item-1"},{"type":"refresh"},{"type":"redirect","url":"/done","kind":"replace"}]""",
            body.GetProperty("effects").GetRawText());
    }

    [Fact]
    public async Task Reports_expected_errors_with_their_code_and_status()
    {
        await using var app = await StartAsync();

        var (status, body, _) = await CallAsync(app, "sample/fails", "[]");

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("OUT_OF_STOCK", body.GetProperty("error").GetProperty("code").GetString());
        Assert.Equal("Out of stock.", body.GetProperty("error").GetProperty("message").GetString());
    }

    [Fact]
    public async Task Reports_expected_errors_as_a_state_when_the_action_returns_one()
    {
        await using var app = await StartAsync();

        var (status, body, _) = await CallAsync(app, "sample/failsWithState", "[]");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("OUT_OF_STOCK", body.GetProperty("result").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Hides_unexpected_errors_outside_development()
    {
        await using var app = await StartAsync("Production", o => o.SharedSecret = "s3cret");

        var (status, body, _) = await CallAsync(app, "sample/crashes", "[]", r => r.Headers.Add("x-server-actions-secret", "s3cret"));

        Assert.Equal(HttpStatusCode.InternalServerError, status);
        Assert.Equal("INTERNAL_ERROR", body.GetProperty("error").GetProperty("code").GetString());
        Assert.DoesNotContain("secret detail", body.GetRawText());
    }

    [Theory]
    [InlineData("sample/missing", "[]", HttpStatusCode.NotFound, "ACTION_NOT_FOUND")]
    [InlineData("sample/greet", "{}", HttpStatusCode.BadRequest, "INVALID_ARGUMENTS")]
    [InlineData("sample/add", "[\"x\"]", HttpStatusCode.BadRequest, "INVALID_ARGUMENTS")]
    [InlineData("sample/secret", "[]", HttpStatusCode.Unauthorized, "UNAUTHORIZED")]
    public async Task Rejects_bad_calls(string id, string args, HttpStatusCode expectedStatus, string expectedCode)
    {
        await using var app = await StartAsync();

        var (status, body, _) = await CallAsync(app, id, args);

        Assert.Equal(expectedStatus, status);
        Assert.Equal(expectedCode, body.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Reports_a_missing_sign_in_as_a_state_when_the_action_returns_one()
    {
        await using var app = await StartAsync();

        var (_, body, _) = await CallAsync(app, "sample/protectedState", "[]");

        Assert.Equal("UNAUTHORIZED", body.GetProperty("result").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Requires_the_shared_secret()
    {
        await using var app = await StartAsync("Production", o => o.SharedSecret = "s3cret");

        var (missing, _, _) = await CallAsync(app, "sample/greet", "[\"Ada\"]");
        var (wrong, _, _) = await CallAsync(app, "sample/greet", "[\"Ada\"]", r => r.Headers.Add("x-server-actions-secret", "nope"));
        var (right, _, _) = await CallAsync(app, "sample/greet", "[\"Ada\"]", r => r.Headers.Add("x-server-actions-secret", "s3cret"));

        Assert.Equal(HttpStatusCode.Unauthorized, missing);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong);
        Assert.Equal(HttpStatusCode.OK, right);
    }

    [Fact]
    public async Task Refuses_to_run_without_a_secret_outside_development()
    {
        await using var app = await StartAsync("Production");

        var (status, body, _) = await CallAsync(app, "sample/greet", "[\"Ada\"]");

        Assert.Equal(HttpStatusCode.InternalServerError, status);
        Assert.Equal("INVALID_SECRET", body.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Generates_typed_use_server_functions()
    {
        await using var app = await StartAsync();
        var options = app.Services.GetRequiredService<IOptions<ServerActionsOptions>>().Value;
        var registry = app.Services.GetRequiredService<ServerActionRegistry>();

        var files = new TypeScriptGenerator(options, registry.Actions).Generate();

        Assert.Equal(["billing.ts", "sample.ts", "types.ts"], files.Keys);

        var sample = files["sample.ts"];
        Assert.StartsWith("'use server'\n", sample);
        Assert.Contains("import { callAction } from '@hardkoded/nextjs-dotnet-server-actions/server'", sample);
        Assert.Contains("import type { ActionState } from '@hardkoded/nextjs-dotnet-server-actions'", sample);
        Assert.Contains("import type { Item, PageOfItem } from './types'", sample);
        Assert.Contains("export async function greet(name: string): Promise<string> {\n  return callAction<string>('sample/greet', [name])", sample);
        Assert.Contains("export async function echo(item: Item): Promise<Item>", sample);
        Assert.Contains("export async function add(a: number, b?: number): Promise<number>", sample);
        Assert.Contains("export async function search(query: string | null, weights: Record<string, number> | null): Promise<PageOfItem>", sample);
        Assert.Contains("export async function submit(previous: ActionState<string> | null, form: FormData): Promise<ActionState<string>>", sample);
        Assert.Contains("@param form form fields: `name`, `quantity`, `urgent`, `color`, `tags`, `attachment`", sample);
        Assert.Contains("export async function raw(form: FormData): Promise<string>", sample);
        Assert.Contains("export async function effects(): Promise<void>", sample);
        Assert.Contains("export async function secret(): Promise<string>", sample);

        Assert.Contains("export async function total(amounts: number[]): Promise<number>", files["billing.ts"]);

        var types = files["types.ts"];
        Assert.Contains("export type Color = 'Red' | 'Green'", types);
        Assert.Contains("export interface Item {\n  id: number\n  name: string\n  color: Color\n  note?: string | null\n  tags: string[]\n}", types);
        Assert.Contains("export interface PageOfItem {\n  items: Item[]\n  total: number\n}", types);
    }

    [Fact]
    public async Task Writes_only_what_changed_and_removes_stale_files()
    {
        await using var app = await StartAsync();
        var options = app.Services.GetRequiredService<IOptions<ServerActionsOptions>>().Value;
        var generator = new TypeScriptGenerator(options, app.Services.GetRequiredService<ServerActionRegistry>().Actions);
        var directory = Directory.CreateTempSubdirectory("server-actions").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directory, "gone.ts"), TypeScriptGenerator.Header);
            File.WriteAllText(Path.Combine(directory, "mine.ts"), "export const mine = 1");

            Assert.Equal(4, generator.WriteTo(directory).Count);
            Assert.Empty(generator.WriteTo(directory));
            Assert.False(File.Exists(Path.Combine(directory, "gone.ts")));
            Assert.True(File.Exists(Path.Combine(directory, "mine.ts")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
