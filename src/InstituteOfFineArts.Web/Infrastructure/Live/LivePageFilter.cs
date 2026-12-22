using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InstituteOfFineArts.Web.Infrastructure.Live;

/// <summary>
/// Chooses the live topics of a page from its address, so the views need no code: the layout writes them as
/// <c>&lt;body data-live="…"&gt;</c> and wwwroot/js/live.js reloads the page when one of them changes. Only pages that
/// show data are live; forms to create or edit something are not (a reload would lose what is being typed). A view
/// can still set <c>ViewData["Live"]</c> itself.
/// </summary>
public class LivePageFilter : IResultFilter
{
    /// <summary>ViewData key read by the layouts.</summary>
    public const string ViewDataKey = "Live";

    /// <summary>Actions that show a form to fill in.</summary>
    private static readonly HashSet<string> FormActions = new(StringComparer.OrdinalIgnoreCase) { "Create", "Edit", "New" };

    /// <inheritdoc />
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ViewResult view
            || !HttpMethods.IsGet(context.HttpContext.Request.Method)
            || view.ViewData.ContainsKey(ViewDataKey))
        {
            return;
        }
        var values = context.RouteData.Values;
        var topics = TopicsFor(values["controller"] as string, values["action"] as string,
            Id(values, "id"), Id(values, "submissionId"), Id(values, "exhibitionId"));
        if (topics != null) view.ViewData[ViewDataKey] = topics;
    }

    /// <inheritdoc />
    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    /// <summary>The topics of a page (space separated), or null when the page is not live.</summary>
    public static string? TopicsFor(string? controller, string? action, long? id, long? submissionId, long? exhibitionId)
    {
        if (controller == null || (action != null && FormActions.Contains(action))) return null;
        return controller switch
        {
            "Home" => action == "Index" ? $"{LiveTopics.Competitions} {LiveTopics.Exhibitions}" : action == "Gallery" ? LiveTopics.Competitions : null,
            "Gallery" => id is { } g && action == "Competition" ? LiveTopics.Competition(g) : LiveTopics.Competitions,
            "Dashboard" => $"{LiveTopics.Competitions} {LiveTopics.Exhibitions}",
            "Notifications" => LiveTopics.Notifications,
            "Competitions" or "Results" => id is { } c ? LiveTopics.Competition(c) : LiveTopics.Competitions,
            // An entry's page also follows the competitions: publishing the results changes what it shows
            "Submissions" => id is { } s ? $"{LiveTopics.Submission(s)} {LiveTopics.Competitions}" : LiveTopics.Competitions,
            "Evaluations" => submissionId is { } e ? $"{LiveTopics.Submission(e)} {LiveTopics.Competitions}" : null,
            "Awards" => LiveTopics.Competitions,
            "Exhibitions" => id is { } x ? LiveTopics.Exhibition(x) : LiveTopics.Exhibitions,
            "ExhibitionEntries" => id is { } en ? LiveTopics.Entry(en) : LiveTopics.Exhibitions,
            "Invitations" => id is { } i ? LiveTopics.Invitation(i) : null,
            "Pool" => exhibitionId is { } p ? LiveTopics.Exhibition(p) : null,
            "Sales" => LiveTopics.Exhibitions,
            _ => null,
        };
    }

    private static long? Id(RouteValueDictionary values, string key) =>
        long.TryParse(values[key]?.ToString(), out var id) ? id : null;
}
