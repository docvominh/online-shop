using Identity.Api.Domain;
using Identity.Api.Features.Auth;

using Microsoft.AspNetCore.Identity;

using Moq;

using Shared.Web.Email;

using Shouldly;

namespace Identity.UnitTests.Features;

[TestClass]
public sealed class AuthServiceAccountTests
{
    [TestMethod]
    public async Task Register_ShouldCreateAnUnconfirmedUser_AndEmailAConfirmationLink()
    {
        // Arrange
        using TestHost host = new ();
        RegisterRequest request = new () { Email = "new@shop.test", FirstName = " Ann ", LastName = "Lee", Password = TestHost.Password, ConfirmPassword = TestHost.Password };

        // Act
        await host.Auth.RegisterAsync(request, CancellationToken.None);

        // Assert
        var user = (await host.Get<UserManager<AppUser>>().FindByEmailAsync("new@shop.test")).ShouldNotBeNull();
        user.EmailConfirmed.ShouldBeFalse();
        user.DisplayName.ShouldBe("Ann Lee");
        user.CreatedOn.ShouldBe(TestHost.Start);
        host.Emails.Verify(sender => sender.SendAsync(
            It.Is<EmailMessage>(message => message.To == "new@shop.test" && message.Subject == "Confirm your email" && message.Cc.Count == 0),
            It.IsAny<CancellationToken>()
        ));
        var (path, query) = host.LastLink();
        path.ShouldBe("/confirm-email");
        query["userId"].ShouldBe(user.Id);
    }

    [TestMethod]
    public async Task Register_ThenLogin_ShouldSucceed_WithoutConfirmingEmail()
    {
        // Arrange
        using TestHost host = new ();
        await host.Auth.RegisterAsync(new RegisterRequest { Email = "new@shop.test", FirstName = "Ann", Password = TestHost.Password }, CancellationToken.None);

        // Act
        var session = await host.Auth.LoginAsync(new LoginRequest("new@shop.test", TestHost.Password), CancellationToken.None);

        // Assert
        session.Response.AccessToken.ShouldNotBeNullOrEmpty();
    }

    [TestMethod]
    public async Task ConfirmEmail_WithTheEmailedCode_ShouldLetTheUserSignIn()
    {
        // Arrange
        using TestHost host = new ();
        await host.Auth.RegisterAsync(new RegisterRequest { Email = "new@shop.test", FirstName = "Ann", Password = TestHost.Password }, CancellationToken.None);
        var (_, query) = host.LastLink();

        // Act
        await host.Auth.ConfirmEmailAsync(new ConfirmEmailRequest(query["userId"], query["code"]), CancellationToken.None);

        // Assert
        (await host.Auth.LoginAsync(new LoginRequest("new@shop.test", TestHost.Password), CancellationToken.None)).Response.AccessToken
            .ShouldNotBeNullOrEmpty();
    }

    [TestMethod]
    [DataRow("not base64url!")]
    [DataRow("dGFtcGVyZWQ")]
    public async Task ConfirmEmail_ShouldFail_WhenTheCodeIsInvalid(string code)
    {
        // Arrange
        using TestHost host = new ();
        var user = await host.AddUserAsync(confirmed: false);

        // Act
        var confirm = () => host.Auth.ConfirmEmailAsync(new ConfirmEmailRequest(user.Id, code), CancellationToken.None);

        // Assert
        await confirm.ShouldThrowAsync<ValidationException>();
    }

    [TestMethod]
    public async Task Register_ShouldFail_WhenTheEmailIsTaken()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();

        // Act
        var register = () => host.Auth.RegisterAsync(new RegisterRequest { Email = "jo@shop.test", FirstName = "Jo", Password = TestHost.Password }, CancellationToken.None);

        // Assert
        var error = await register.ShouldThrowAsync<ValidationException>();
        error.Errors.Keys.ShouldContain("DuplicateEmail");
        host.Emails.Invocations.ShouldBeEmpty();
    }

    [TestMethod]
    public async Task Register_ShouldFail_WhenThePasswordIsTooWeak()
    {
        // Arrange
        using TestHost host = new ();

        // Act
        var register = () => host.Auth.RegisterAsync(new RegisterRequest { Email = "new@shop.test", FirstName = "Ann", Password = "secret" }, CancellationToken.None);

        // Assert
        var error = await register.ShouldThrowAsync<ValidationException>();
        error.Errors.Keys.ShouldContain("PasswordRequiresUpper");
    }

    [TestMethod]
    public async Task ResetPassword_WithTheEmailedCode_ShouldChangeThePassword()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();
        await host.Auth.ForgotPasswordAsync(new ForgotPasswordRequest("jo@shop.test"), CancellationToken.None);
        var (path, query) = host.LastLink();

        // Act
        await host.Auth.ResetPasswordAsync(new ResetPasswordRequest { Email = query["email"], Code = query["code"], Password = "Changed123!", ConfirmPassword = "Changed123!" }, CancellationToken.None);

        // Assert
        path.ShouldBe("/reset-password");
        await Should.ThrowAsync<AuthenticationFailedException>(() =>
            host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None)
        );
        (await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", "Changed123!"), CancellationToken.None)).Response.AccessToken
            .ShouldNotBeNullOrEmpty();
    }

    [TestMethod]
    [DataRow("nobody@shop.test", true)]
    [DataRow("jo@shop.test", false)]
    public async Task ForgotPassword_ShouldSendNothing_ForAnUnknownOrUnconfirmedEmail(string email, bool confirmed)
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync(confirmed: confirmed);

        // Act
        await host.Auth.ForgotPasswordAsync(new ForgotPasswordRequest(email), CancellationToken.None);

        // Assert
        host.Emails.Invocations.ShouldBeEmpty();
    }

    [TestMethod]
    public async Task ResetPassword_ShouldFail_WhenTheCodeIsWrong()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();

        // Act
        var reset = () => host.Auth.ResetPasswordAsync(new ResetPasswordRequest { Email = "jo@shop.test", Code = "dGFtcGVyZWQ", Password = "Changed123!" }, CancellationToken.None);

        // Assert
        await reset.ShouldThrowAsync<ValidationException>();
    }

    [TestMethod]
    public async Task ResetPassword_ShouldDoNothing_ForAnUnknownEmail()
    {
        // Arrange
        using TestHost host = new ();

        // Act
        var reset = () => host.Auth.ResetPasswordAsync(new ResetPasswordRequest { Email = "nobody@shop.test", Code = "dGFtcGVyZWQ", Password = "Changed123!" }, CancellationToken.None);

        // Assert
        await reset.ShouldNotThrowAsync();
    }
}
