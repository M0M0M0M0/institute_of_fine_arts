using System.Net;
using System.Text;
using InstituteOfFineArts.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace InstituteOfFineArts.IntegrationTests;

/// <summary>The administrator's work and the account pages of everyone.</summary>
[Collection(SiteCollection.Name)]
public sealed class AdminTests(Site site)
{
    /// <summary>TC-M03-01 to TC-M03-04, TC-M01-07: a staff account from creation to deletion.</summary>
    [Fact]
    public async Task Staff_CreateEditLockDelete()
    {
        var admin = await site.As("admin01");
        var values = new Dictionary<string, string?>
        {
            ["NewUsername"] = "staff09", ["Password"] = "Welcome2026", ["ConfirmPassword"] = "Welcome2026", ["FullName"] = "Ngo Thi Lan", ["Email"] = "lan@ifa.local",
            ["Role"] = "STAFF", ["JoinedDate"] = "2025-09-01", ["StaffCode"] = "",
        };
        (await admin.Send(await admin.Open("/admin/staff/new"), "form.form-sheet", new(values) { ["NewUsername"] = "staff01" })).Shows("Username already exists");
        var wrong = await admin.Send(await admin.Open("/admin/staff/new"), "form.form-sheet", new(values) { ["FullName"] = "", ["Email"] = "abc@" });
        wrong.Shows("mail");
        Assert.Contains("staff09", wrong.Html);
        var id = (await admin.Send(await admin.Open("/admin/staff/new"), "form.form-sheet", values)).Shows("Staff member created.").Id;

        using (var user = site.Guest())
        {
            await user.SignIn("staff09", "Welcome2026");
            await user.Open("/staff");
            // TC-M01-07: locking ends the session at once and blocks the next sign-in
            (await admin.Send(await admin.Open($"/admin/staff/{id}"), "form[action$='/lock']")).Shows("lock");
            Assert.Equal("/login", (await user.Open("/staff")).Path);
            (await user.Send(await user.Open("/login"), "main form", new() { ["Username"] = "staff09", ["Password"] = "Welcome2026" })).Shows("locked");
        }
        await admin.Send(await admin.Open($"/admin/staff/{id}"), "form[action$='/unlock']");
        await admin.Send(await admin.Open($"/admin/staff/{id}"), "form.reset-form", new() { ["NewPassword"] = "Another2026" });
        (await admin.Send(await admin.Open($"/admin/staff/{id}/edit"), "form.form-sheet", new() { ["ClassesInCharge"] = "Animation K5" })).Shows("Staff member updated.", "Animation K5");
        (await admin.Send(await admin.Open($"/admin/staff/{id}"), "form[action$='/delete']")).Shows("Staff member deleted.");

        // TC-M03-06: a teacher with grades is locked, not deleted
        var teacher = await site.Db(db => db.StaffProfiles.Where(s => s.Account.Username == "teacher03").Select(s => s.Id).SingleAsync());
        await admin.Send(await admin.Open($"/admin/staff/{teacher}"), "form[action$='/delete']");
        Assert.True(await site.Db(db => db.StaffProfiles.AnyAsync(s => s.Id == teacher)));
    }

    /// <summary>TC-M04-01 to TC-M04-04: a student account; one with entries is locked instead of deleted.</summary>
    [Fact]
    public async Task Student_CreateEditDelete()
    {
        var admin = await site.As("admin01");
        var values = new Dictionary<string, string?>
        {
            ["NewUsername"] = "newstudent01", ["Password"] = "Welcome2026", ["ConfirmPassword"] = "Welcome2026", ["FullName"] = "Dinh Van Moi", ["Email"] = "moi@ifa.local",
            ["DateOfBirth"] = "2005-05-05", ["EnrollmentDate"] = "2025-09-01", ["CourseName"] = "Painting", ["EnrollmentStatus"] = "STUDYING",
        };
        (await admin.Send(await admin.Open("/admin/students/new"), "form.form-sheet", new(values) { ["DateOfBirth"] = "2099-01-01" })).Shows("date of birth");
        var id = (await admin.Send(await admin.Open("/admin/students/new"), "form.form-sheet", values)).Shows("Student created.").Id;
        using (var user = site.Guest())
        {
            await user.SignIn("newstudent01", "Welcome2026");
            (await user.Open("/student")).Shows("Dinh Van Moi");
        }
        (await admin.Send(await admin.Open($"/admin/students/{id}/edit"), "form.form-sheet", new() { ["Phone"] = "0912345678" })).Shows("Student updated.");
        (await admin.Open("/admin/students?Keyword=Dinh+Van+Moi")).Shows("Dinh Van Moi");
        (await admin.Send(await admin.Open($"/admin/students/{id}"), "form[action$='/delete']")).Shows("Student deleted.");

        var withEntries = await site.Db(db => db.StudentProfiles.Where(s => s.Account.Username == "student03").Select(s => s.Id).SingleAsync());
        var entries = await site.Db(db => db.Submissions.CountAsync(s => s.StudentId == withEntries));
        Assert.True(entries > 0);
        (await admin.Send(await admin.Open($"/admin/students/{withEntries}"), "form[action$='/delete']")).Shows("locked instead of deleted");
        Assert.Equal(entries, await site.Db(db => db.Submissions.CountAsync(s => s.StudentId == withEntries)));
        await admin.Send(await admin.Open($"/admin/students/{withEntries}"), "form[action$='/unlock']");
    }

    /// <summary>The template of the student import is accepted as it is: preview, then import.</summary>
    [Fact]
    public async Task StudentImport()
    {
        var admin = await site.As("admin01");
        var template = await admin.Http.GetByteArrayAsync("/admin/students/import/template.csv");
        (await admin.Send(await admin.Open("/admin/students/import"), "form[enctype]", null, ("file", "list.txt", "text/plain", template))).Shows("choose a .csv file");
        var csv = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(template).Replace("nguyenvanan", "importedstudent"));
        var preview = (await admin.Send(await admin.Open("/admin/students/import"), "form[enctype]", null, ("file", "list.csv", "text/csv", csv))).Shows("importedstudent");
        (await admin.Send(preview, "form[action$='/confirm']")).Shows("1 student imported.");
        Assert.True(await site.Db(db => db.StudentProfiles.AnyAsync(s => s.Account.Username == "importedstudent")));
    }

    /// <summary>Grading library: criteria and rating thresholds; a used criterion is only hidden.</summary>
    [Fact]
    public async Task GradingLibrary()
    {
        var admin = await site.As("admin01");
        (await admin.Send(await admin.Open("/admin/grading/criteria/new"), "form.form-sheet", new() { ["Name"] = "Use of Paper" })).Shows("Criterion added.", "Use of Paper");
        (await admin.Send(await admin.Open("/admin/grading/criteria/new"), "form.form-sheet", new() { ["Name"] = "use of paper" })).Shows("already exists");
        var id = await site.Db(db => db.GradingCriteria.Where(c => c.Name == "Use of Paper").Select(c => c.Id).SingleAsync());
        (await admin.Send(await admin.Open($"/admin/grading/criteria/{id}/edit"), "form.form-sheet", new() { ["Description"] = "Tells a story" })).Shows("Criterion saved.");
        (await admin.Send(await admin.Open("/admin/grading"), $"form[action$='/criteria/{id}/delete']")).Shows("Criterion deleted.");
        var used = await site.Db(db => db.CompetitionCriteria.Select(c => c.CriterionId).FirstAsync());
        (await admin.Send(await admin.Open("/admin/grading"), $"form[action$='/criteria/{used}/delete']")).Shows("hidden instead of deleted");
        await admin.Send(await admin.Open($"/admin/grading/criteria/{used}/edit"), "form.form-sheet", new() { ["Active"] = "true" });

        var library = await admin.Open("/admin/grading");
        (await admin.Send(library, "form[action$='/thresholds']", new() { ["Thresholds.Best"] = "10" })).Shows("Rating thresholds");
        Assert.DoesNotContain("thresholds saved", (await admin.Open("/admin/grading")).Text);
        (await admin.Send(library, "form[action$='/thresholds']")).Shows("Rating thresholds saved");
    }

    /// <summary>TC-M01-09, TC-M01-03: change password with the right old one, then sign in with the new one.</summary>
    [Fact]
    public async Task Profile_ChangePassword()
    {
        using var user = site.Guest();
        await user.SignIn("student02", "Student@123");
        (await user.Open("/profile")).Shows("student02");
        var form = await user.Open("/profile/change-password");
        (await user.Send(form, "main form", new() { ["CurrentPassword"] = "wrong123", ["NewPassword"] = "Changed@123", ["ConfirmPassword"] = "Changed@123" })).Shows("current password");
        await user.Send(form, "main form", new() { ["CurrentPassword"] = "Student@123", ["NewPassword"] = "Changed@123", ["ConfirmPassword"] = "Changed@123" });

        using var again = site.Guest();
        (await again.Send(await again.Open("/login"), "main form", new() { ["Username"] = "student02", ["Password"] = "Student@123" })).Shows("Invalid username or password");
        await again.SignIn("student02", "Changed@123");
    }

    /// <summary>F-M16-01: the reset link in the e-mail sets a new password once; an unknown name gets the same answer.</summary>
    [Fact]
    public async Task ForgotPassword()
    {
        using var guest = site.Guest();
        var unknown = await guest.Send(await guest.Open("/forgot-password"), "main form", new() { ["UserNameOrEmail"] = "nobody" });
        var known = await guest.Send(await guest.Open("/forgot-password"), "main form", new() { ["UserNameOrEmail"] = "student03" });
        Assert.Equal(unknown.Text, known.Text);

        var link = "";
        for (var i = 0; i < 50 && link == ""; i++)
        {
            await Task.Delay(100);
            var folder = Path.Combine(site.Folder, "mail");
            var mails = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.eml") : [];
            link = mails.Select(f => System.Text.RegularExpressions.Regex.Match(File.ReadAllText(f).Replace("=\r\n", "").Replace("=3D", "="), @"/reset-password\?token=[\w%-]+").Value).FirstOrDefault(l => l != "") ?? "";
        }
        Assert.NotEqual("", link);
        await guest.Send(await guest.Open(link), "#reset-form", new() { ["NewPassword"] = "Forgotten2026", ["ConfirmPassword"] = "Forgotten2026" });
        Assert.Null((await guest.Open(link)).Document.QuerySelector("#reset-form"));
        await guest.SignIn("student03", "Forgotten2026");
    }

    /// <summary>TC-M11-09, TC-M11-10: sign-ins and other actions are in the audit log, with filters.</summary>
    [Fact]
    public async Task AuditLog()
    {
        using (var guest = site.Guest())
        {
            await guest.Send(await guest.Open("/login"), "main form", new() { ["Username"] = "teacher01", ["Password"] = "wrong" });
        }
        var admin = await site.As("admin01");
        (await admin.Open("/admin/audit-log")).Shows("teacher01");
        var id = await site.Db(db => db.StaffProfiles.Where(s => s.Account.Username == "teacher01").Select(s => s.Id).SingleAsync());
        (await admin.Open($"/admin/staff/{id}")).Shows("Sign-in refused");
        Assert.Equal(HttpStatusCode.OK, (await admin.Try("/admin/audit-log?Category=GRADING&CompetitionId=3")).Status);
    }

    /// <summary>TC-M10-01, TC-M10-03, TC-M10-04: reports on screen and as files.</summary>
    [Fact]
    public async Task Reports()
    {
        var staff = await site.As("staff01");
        foreach (var number in Enumerable.Range(1, 7))
        {
            await staff.Open($"/reports/rpt-0{number}");
        }
        var best = await site.Db(db => db.Submissions.CountAsync(s => s.Evaluation!.Rating == Rating.BEST && s.Competition.Title == "Hometown Landscapes"));
        Assert.True(best > 0);
        (await staff.Open("/reports/rpt-01?From=2030-01-01&To=2020-01-01")).Shows("date");
        (await staff.Open("/reports/rpt-01?From=2000-01-01&To=2000-12-31")).Shows("No");
        var hometown = await site.Db(db => db.Competitions.Where(c => c.Title == "Hometown Landscapes").Select(c => c.Id).SingleAsync());
        // Real files, told by their first bytes; any other format shows the page with a message
        var year = $"From={DateTime.Today.AddMonths(-11):yyyy-MM-dd}&To={DateTime.Today:yyyy-MM-dd}";
        foreach (var (format, start) in new[] { ("xlsx", "PK"), ("pdf", "%PDF"), ("csv", "") })
        {
            var file = await staff.Http.GetAsync($"/reports/rpt-01/export?format={format}&CompetitionId={hometown}&{year}");
            var content = Encoding.Latin1.GetString(await file.Content.ReadAsByteArrayAsync());
            Assert.True(start.Length > 0 ? content.StartsWith(start) : content.Contains("<html"), $"{format} → {content[..20]}");
        }
    }
}
