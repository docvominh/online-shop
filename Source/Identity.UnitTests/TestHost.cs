using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

using Identity.Api;
using Identity.Api.Domain;
using Identity.Api.Features.Auth;
using Identity.Api.Features.Keys;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Shared.Web.Email;

using Shouldly;

namespace Identity.UnitTests;

// The real Identity stack (UserManager, SignInManager, token providers) on an in-memory database.
internal sealed partial class TestHost : IDisposable
{
    public const string Password = "Secret123!";
    public static readonly DateTimeOffset Start = new (2026, 11, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly SigningKey Key = new (RSA.Create(2048));

    private readonly ServiceProvider _provider;

    public TestHost()
    {
        var database = Guid.NewGuid().ToString();
        ServiceCollection services = new ();
        services.AddLogging();
        services.AddAuthentication();
        services.AddHttpContextAccessor();
        services.AddDbContext<UserDbContext>(options => options.UseInMemoryDatabase(database));
        services.AddUserStore();
        services.AddSingleton(Options.Create(new JwtOptions { Issuer = "https://identity.test", Audience = "online-shop" }));
        services.AddSingleton(Options.Create(new EmailOptions { ClientUrl = "https://store.test/" }));
        services.AddSingleton(Key);
        services.AddSingleton<TimeProvider>(Time);
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton(Emails.Object);
        services.AddScoped<IAuthService, AuthService>();
        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { RequestServices = _provider };
    }

    public FakeTimeProvider Time { get; } = new (Start);

    public Moq.Mock<IEmailSender> Emails { get; } = new ();

    public static SigningKey SigningKey => Key;

    // A fresh scope per call, like one HTTP request.
    public T Get<T>() where T : notnull => _provider.CreateScope().ServiceProvider.GetRequiredService<T>();

    public IAuthService Auth => Get<IAuthService>();

    public UserDbContext Db => Get<UserDbContext>();

    public async Task<AppUser> AddUserAsync(string email = "jo@shop.test", bool confirmed = true, string? role = null)
    {
        var users = Get<UserManager<AppUser>>();
        AppUser user = new (email, "Jo", "Bloggs", Start);
        (await users.CreateAsync(user, Password)).Succeeded.ShouldBeTrue();

        if (confirmed)
        {
            (await users.ConfirmEmailAsync(user, await users.GenerateEmailConfirmationTokenAsync(user))).Succeeded.ShouldBeTrue();
        }

        if (role is not null)
        {
            await Get<RoleManager<IdentityRole>>().CreateAsync(new IdentityRole(role));
            (await users.AddToRoleAsync(user, role)).Succeeded.ShouldBeTrue();
        }

        return user;
    }

    // The link of the last email sent, as the store receives it: path and decoded query values.
    public (string Path, Dictionary<string, string> Query) LastLink()
    {
        var html = ((EmailMessage)Emails.Invocations.Last().Arguments[0]!).Html;
        var href = WebUtility.HtmlDecode(LinkPattern().Match(html).Groups[1].Value);
        Uri uri = new (href);

        return (uri.AbsolutePath, uri.Query.TrimStart('?').Split('&').Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1])));
    }

    public void Dispose() => _provider.Dispose();

    [GeneratedRegex("href='([^']+)'")]
    private static partial Regex LinkPattern();
}
