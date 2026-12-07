using System.Reflection;
using InstituteOfFineArts.Web.Areas.Staff.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;

namespace InstituteOfFineArts.Tests.Controllers;

/// <summary>
/// TC-M08-05 (BR-30): awards are only given automatically when the results are published, so the Staff awards page has
/// no "new" form any more – /staff/awards/new is not a route (404).
/// </summary>
public class StaffAwardsRoutesTests
{
    [Fact]
    public void NoManualAwardForm()
    {
        var templates = typeof(AwardsController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .SelectMany(m => m.GetCustomAttributes<HttpMethodAttribute>())
            .Select(a => a.Template ?? string.Empty)
            .ToList();

        Assert.NotEmpty(templates);
        Assert.DoesNotContain(templates, t => t.Split('/').Contains("new"));
        Assert.DoesNotContain(typeof(AwardsController).GetMethods(), m => m.Name == "Create");
    }
}
