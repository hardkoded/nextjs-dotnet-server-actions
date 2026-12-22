using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace NextDotnet.ServerActions.Tests;

public enum Color
{
    Red,
    Green,
}

public sealed record Item(int Id, string Name, Color Color, string? Note, IReadOnlyList<string> Tags);

public sealed record Page<T>(IReadOnlyList<T> Items, int Total);

public sealed class ItemForm
{
    [Required(ErrorMessage = "Enter a name.")]
    public string? Name { get; set; }

    [Range(1, 10)]
    public int Quantity { get; set; }

    public bool Urgent { get; set; }

    public Color Color { get; set; }

    public List<string> Tags { get; set; } = [];

    public ActionFile? Attachment { get; set; }
}

public sealed class Greeter
{
    public string Greet(string name) => $"Hello, {name}!";
}

public sealed class SampleActions(Greeter greeter)
{
    [ServerAction]
    public string Greet(string name) => greeter.Greet(name);

    [ServerAction]
    public async Task<Item> EchoAsync(Item item, CancellationToken cancellationToken)
    {
        await Task.Yield();
        return item;
    }

    [ServerAction]
    public ValueTask<int> Add(int a, int b = 10) => new(a + b);

    [ServerAction]
    public Page<Item> Search(string? query, Dictionary<string, int>? weights) => new([], 0);

    [ServerAction]
    public async Task<ActionState<string>> Submit(ActionState<string>? previous, [FormData] ItemForm form)
    {
        var attachment = "";
        if (form.Attachment is not null)
        {
            using var reader = new StreamReader(form.Attachment.OpenReadStream());
            attachment = $" file={form.Attachment.FileName}:{await reader.ReadToEndAsync()}";
        }

        return ActionState.Success($"{form.Name} x{form.Quantity} urgent={form.Urgent} {form.Color} [{string.Join(",", form.Tags)}]{attachment}");
    }

    [ServerAction]
    public string Raw(ActionFormData form) => string.Join("|", form.GetAll("x"));

    [ServerAction]
    public void Effects(ServerActionContext context)
    {
        context.HttpContext.Response.Cookies.Append("session", "abc", new CookieOptions { HttpOnly = true });
        context.RevalidatePath("/items", RevalidateKind.Layout);
        context.RevalidateTag("items");
        context.UpdateTag("item-1");
        context.Refresh();
        context.Redirect("/done", RedirectKind.Replace);
    }

    [ServerAction]
    public string Fails() => throw new ServerActionException("Out of stock.", "OUT_OF_STOCK", StatusCodes.Status409Conflict);

    [ServerAction]
    public ActionState<int> FailsWithState() => throw new ServerActionException("Out of stock.", "OUT_OF_STOCK");

    [ServerAction]
    public string Crashes() => throw new InvalidOperationException("secret detail");

    [ServerAction(Name = "secret")]
    [Authorize]
    public string Protected() => "classified";

    [ServerAction]
    [Authorize]
    public ActionState<string> ProtectedState() => ActionState.Success("classified");
}

[ServerActionGroup("billing")]
public static class InvoiceActions
{
    [ServerAction]
    public static decimal Total(decimal[] amounts) => amounts.Sum();
}
