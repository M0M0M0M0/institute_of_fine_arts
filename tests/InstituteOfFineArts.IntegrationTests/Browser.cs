using System.Net;
using System.Net.Http.Headers;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>
/// A visitor: keeps cookies, follows redirects, and sends forms the way a browser does – every field of the page as it is,
/// anti-forgery token included, with the values the test types.
/// </summary>
public sealed class Browser : IDisposable
{
    private readonly HttpClientHandler _handler = new() { CookieContainer = new CookieContainer() };

    private static int _visitors;

    public Browser(Uri address)
    {
        Http = new HttpClient(_handler) { BaseAddress = address };
        // Sign-ins are limited per address, so each visitor comes from another one
        var number = Interlocked.Increment(ref _visitors);
        Http.DefaultRequestHeaders.Add("X-Forwarded-For", $"10.0.{number / 250}.{number % 250 + 1}");
    }

    /// <summary>For requests no page would send.</summary>
    public HttpClient Http { get; }

    public CookieContainer Cookies => _handler.CookieContainer;

    /// <summary>Opens a page that must exist.</summary>
    public async Task<Page> Open(string path)
    {
        var page = await Try(path);
        Assert.True(page.Status == HttpStatusCode.OK, $"{path} → {(int)page.Status}: {page.Text}");
        return page;
    }

    /// <summary>Opens a page, whatever the answer.</summary>
    public async Task<Page> Try(string path) => await Page.Read(await Http.GetAsync(path));

    /// <summary>Signs in with the login form.</summary>
    public async Task SignIn(string username, string password)
    {
        var page = await Send(await Open("/login"), "form[action='/login'], form.auth-form, main form", new() { ["Username"] = username, ["Password"] = password });
        Assert.False(page.Path == "/login", $"{username} could not sign in: {page.Text}");
    }

    /// <summary>Fills in and sends a form of the page.</summary>
    /// <param name="page">Page with the form</param>
    /// <param name="form">CSS selector of the form</param>
    /// <param name="values">Typed values by field name (null = the field is not sent)</param>
    /// <param name="files">Chosen files by field name</param>
    public async Task<Page> Send(Page page, string form, Dictionary<string, string?>? values = null, params (string Field, string Name, string Type, byte[] Content)[] files)
    {
        var element = page.Document.QuerySelector(form) as IHtmlFormElement;
        Assert.True(element != null, $"No form '{form}' on {page.Path}: {page.Text}");
        var fields = Fields(element!);
        foreach (var (name, value) in values ?? [])
        {
            fields.RemoveAll(f => f.Key == name);
            if (value != null) fields.Add(new(name, value));
        }
        var action = element!.GetAttribute("action");
        var target = new Uri(new Uri(Http.BaseAddress!, page.PathAndQuery), string.IsNullOrEmpty(action) ? page.PathAndQuery : action);
        if (!string.Equals(element.Method, "post", StringComparison.OrdinalIgnoreCase))
        {
            var query = string.Join("&", fields.Select(f => $"{Uri.EscapeDataString(f.Key)}={Uri.EscapeDataString(f.Value)}"));
            return await Try(target.AbsolutePath + "?" + query);
        }
        if (files.Length == 0) return await Page.Read(await Http.PostAsync(target, new FormUrlEncodedContent(fields)));

        var body = new MultipartFormDataContent();
        foreach (var (name, value) in fields) body.Add(new StringContent(value), name);
        foreach (var file in files)
        {
            var content = new ByteArrayContent(file.Content);
            content.Headers.ContentType = new MediaTypeHeaderValue(file.Type);
            body.Add(content, file.Field, file.Name);
        }
        return await Page.Read(await Http.PostAsync(target, body));
    }

    /// <summary>What a browser would send for the form as it stands.</summary>
    private static List<KeyValuePair<string, string>> Fields(IHtmlFormElement form)
    {
        var fields = new List<KeyValuePair<string, string>>();
        foreach (var e in form.Elements.Where(e => e.GetAttribute("name") is { Length: > 0 } && !e.HasAttribute("disabled")))
        {
            var name = e.GetAttribute("name")!;
            switch (e)
            {
                case IHtmlInputElement { Type: "checkbox" or "radio" } box:
                    if (box.IsChecked) fields.Add(new(name, box.Value));
                    break;
                case IHtmlInputElement { Type: "file" or "submit" or "button" }:
                    break;
                case IHtmlInputElement input:
                    fields.Add(new(name, input.Value));
                    break;
                case IHtmlSelectElement select:
                    if (select.Value != null) fields.Add(new(name, select.Value));
                    break;
                case IHtmlTextAreaElement area:
                    fields.Add(new(name, area.Value));
                    break;
            }
        }
        return fields;
    }

    public void Dispose() => Http.Dispose();
}

/// <summary>An answer of the site.</summary>
public sealed record Page(HttpStatusCode Status, string PathAndQuery, string Html, IHtmlDocument Document, HttpResponseMessage Response)
{
    public string Path => PathAndQuery.Split('?')[0];

    /// <summary>Text of the main part, for messages and checks.</summary>
    public string Text => string.Join(' ', (Document.QuerySelector("main") ?? (IElement?)Document.Body)?.TextContent
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) ?? []);

    /// <summary>The id at the end of the address, e.g. 12 in /staff/competitions/12.</summary>
    public long Id => long.Parse(Path.Split('/')[^1]);

    public static async Task<Page> Read(HttpResponseMessage response)
    {
        var html = response.Content.Headers.ContentType?.MediaType == "text/html" ? await response.Content.ReadAsStringAsync() : "";
        return new Page(response.StatusCode, response.RequestMessage!.RequestUri!.PathAndQuery, html, new HtmlParser().ParseDocument(html), response);
    }

    /// <summary>The page is shown and holds the text.</summary>
    public Page Shows(params string[] texts)
    {
        foreach (var text in texts) Assert.True(Text.Contains(text, StringComparison.OrdinalIgnoreCase), $"'{text}' is not on {PathAndQuery} ({(int)Status}): {Text}");
        return this;
    }
}
