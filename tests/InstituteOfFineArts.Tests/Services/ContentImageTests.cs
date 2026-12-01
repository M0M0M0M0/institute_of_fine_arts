using InstituteOfFineArts.Web.Data;
using InstituteOfFineArts.Web.Exceptions;
using InstituteOfFineArts.Web.Helpers;
using InstituteOfFineArts.Web.Infrastructure.FileStorage;
using InstituteOfFineArts.Web.Models.Entities;
using InstituteOfFineArts.Web.Services.Implementations;
using InstituteOfFineArts.Web.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace InstituteOfFineArts.Tests.Services;

/// <summary>Pictures in competition / exhibition descriptions (BR-50): what is kept in the text, upload, cleaning up.</summary>
public sealed class ContentImageTests : IDisposable
{
    private const string Name = "0f8fad5b-d9cb-469f-a165-70867728950e.png";
    private const string Src = "/files/content/" + Name;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "ifa-content-" + Guid.NewGuid().ToString("N"));
    private readonly FileStorageService _storage;
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public ContentImageTests()
    {
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.ContentRootPath).Returns(_root);
        _storage = new FileStorageService(Options.Create(new UploadOptions()), env.Object, Mock.Of<IThumbnailService>(), NullLogger<FileStorageService>.Instance);
    }

    public void Dispose()
    {
        _db.Dispose();
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Clean_KeepsUploadedPicture_WhereAllowed()
    {
        var html = $"<p>Thanks <img src=\"{Src}\" alt=\"Lotus\" width=\"120\" onerror=\"x()\" style=\"position:fixed\"></p>";
        Assert.Equal($"<p>Thanks <img src=\"{Src}\" alt=\"Lotus\" width=\"120\"></p>", RichText.Clean(html, allowImages: true));
        Assert.DoesNotContain("<img", RichText.Clean(html));                       // a student's or judge's text
        Assert.Equal(Src, "/files/content/" + RichText.ContentImages(html).Single());
    }

    [Theory]
    [InlineData("https://evil.example/x.png")]
    [InlineData("//evil.example/files/content/0f8fad5b-d9cb-469f-a165-70867728950e.png")]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/files/content/../submissions/1")]
    [InlineData("/files/submissions/1")]
    [InlineData("/files/content/0f8fad5b-d9cb-469f-a165-70867728950e.svg")]
    [InlineData("/files/content/0f8fad5b-d9cb-469f-a165-70867728950e.png?x=1")]
    public void Clean_DropsAnyOtherPicture(string src)
    {
        Assert.Equal("<p>Hi</p>", RichText.Clean($"<p>Hi<img src=\"{src}\"></p>", allowImages: true));
        Assert.Equal("<p>Hi</p>", RichText.ToHtml($"<p>Hi<img src=\"{src}\"></p>"));
    }

    [Fact]
    public void Clean_OnlyAPicture_IsKept_AndAltIsAdded()
    {
        Assert.Equal($"<p><img src=\"{Src}\" alt=\"\"></p>", RichText.Clean($"<p><img src=\"{Src}\" width=\"50%\"></p>", allowImages: true));
        Assert.Null(RichText.Clean("<p><img src=\"https://evil.example/x.png\"></p>", allowImages: true));
        Assert.Null(RichText.Clean($"<p><img src=\"{Src}\"></p>"));
        Assert.Equal("", RichText.ToPlainText($"<p><img src=\"{Src}\" alt=\"\"></p>"));
    }

    [Fact]
    public async Task Save_ChecksTheFile_AndGivesARandomName()
    {
        var name = await _storage.SaveContentImageAsync(FormFile(TestImages.Create(300, 200), "../../logo.jpg", "image/jpeg"));
        Assert.True(RichText.IsContentImageName(name));
        Assert.True(File.Exists(_storage.ResolvePath("content/" + name)));
        await Assert.ThrowsAsync<BusinessException>(() => _storage.SaveContentImageAsync(FormFile([1, 2, 3], "x.jpg", "image/jpeg")));
        await Assert.ThrowsAsync<BusinessException>(() => _storage.SaveContentImageAsync(FormFile(TestImages.Create(300, 200), "x.svg", "image/svg+xml")));
    }

    [Fact]
    public async Task CleanUp_DeletesOnlyOldUnusedPictures()
    {
        var names = new List<string>();
        for (var i = 0; i < 5; i++) names.Add(await _storage.SaveContentImageAsync(FormFile(TestImages.Create(300, 200), "a.jpg", "image/jpeg")));
        foreach (var n in names.Take(4)) File.SetLastWriteTimeUtc(_storage.ResolvePath("content/" + n), DateTime.UtcNow.AddDays(-8));
        string Img(int i) => $"<p>x<img src=\"/files/content/{names[i]}\" alt=\"\"></p>";
        _db.Competitions.Add(new Competition { Title = "C", Code = "CT1", Description = Img(0), Rules = Img(1) });
        _db.Exhibitions.Add(new Exhibition { Name = "E", Venue = "V", City = "H", Description = Img(2) });
        await _db.SaveChangesAsync();

        Assert.Equal(1, await new ContentImageService(_db, _storage).CleanUpAsync());   // 3: old and unused
        bool Exists(int i) => File.Exists(_storage.ResolvePath("content/" + names[i]));
        Assert.Equal([true, true, true, false, true], Enumerable.Range(0, 5).Select(Exists)); // 4: new, its form may be open
    }

    private static FormFile FormFile(byte[] bytes, string name, string type)
        => new(new MemoryStream(bytes), 0, bytes.Length, "file", name) { Headers = new HeaderDictionary(), ContentType = type };
}
