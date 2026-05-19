using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace gestiunestudenti.Tests;

public sealed class GestiuneStudentiTests
{

// 1 
    [Fact]
    public async Task HomePage_ReturnsPortalContent()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);

        var html = await client.GetStringAsync("/");

        Assert.Contains("Portal academic integrat", html);
        Assert.Contains("Sistem informatic pentru gestiunea automata a studentilor facultatii", html);
    }

// 2
    [Fact]
    public async Task ContactPage_ReturnsSecretariatInformation()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);

        var html = await client.GetStringAsync("/contact");

        Assert.Contains("Contact secretariat", html);
        Assert.Contains("secretariat@facultate.ro", html);
    }

// 3
    [Fact]
    public async Task Dashboard_WithoutLogin_RedirectsToLogin()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);

        var response = await client.GetAsync("/dashboard");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", response.Headers.Location?.OriginalString);
    }

// 4
    [Fact]
    public async Task Login_WithInvalidCredentials_ShowsErrorMessage()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);

        var response = await client.PostAsync("/login", Form(("username", "admin"), ("password", "gresit")));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Username sau parola invalida", html);
    }

// 5
    [Fact]
    public async Task Login_WithValidAdmin_RedirectsToDashboard()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);

        var response = await LoginAsync(client, "admin", "admin123");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/dashboard", response.Headers.Location?.OriginalString);
    }

// 6
    [Fact]
    public async Task Admin_CanOpenUsersPage()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "admin", "admin123");

        var html = await client.GetStringAsync("/users");

        Assert.Contains("Utilizatori", html);
        Assert.Contains("Administrator", html);
    }

// 7
    [Fact]
    public async Task Student_CannotOpenUsersPage()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "student", "student123");

        var response = await client.GetAsync("/users");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", response.Headers.Location?.OriginalString);
    }

// 8
    [Fact]
    public async Task Student_CanOpenMyGrades()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "student", "student123");

        var html = await client.GetStringAsync("/my-grades");

        Assert.Contains("Notele mele", html);
        Assert.Contains("Popescu", html);
        Assert.Contains("Inginerie software", html);
    }

// 9
    [Fact]
    public async Task Register_WithInvalidEmail_ShowsValidationMessage()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);

        var response = await client.PostAsync("/register", Form(
            ("username", "utilizator.test"),
            ("email", "invalid"),
            ("password", "secret123"),
            ("role_id", "1")));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Email invalid", html);
    }

// 10
    [Fact]
    public async Task Register_WithValidData_CreatesInactiveAccount()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        var username = $"student.nou.{Guid.NewGuid():N}";
        var email = $"{username}@student.ro";

        var response = await client.PostAsync("/register", Form(
            ("username", username),
            ("email", email),
            ("password", "secret123"),
            ("role_id", "1")));

        var user = factory.Database.One("select active from users where username=$u", ("$u", username));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(user);
        Assert.False(Convert.ToBoolean(user["active"]));
    }

// 11
    [Fact]
    public async Task Register_InactiveAccount_CannotLoginBeforeApproval()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        var username = $"pending.{Guid.NewGuid():N}";

        await client.PostAsync("/register", Form(
            ("username", username),
            ("email", $"{username}@student.ro"),
            ("password", "secret123"),
            ("role_id", "1")));

        var response = await client.PostAsync("/login", Form(("username", username), ("password", "secret123")));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("asteapta validarea administratorului", html);
    }

// 12
    [Fact]
    public async Task Secretariat_CanAddStudent_AndStudentIsListed()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "secretariat", "secretariat123");
        var email = $"elena.test.{Guid.NewGuid():N}@student.ro";

        var response = await client.PostAsync("/students/add", Form(
            ("last_name", "Marinescu"),
            ("first_name", "Elena"),
            ("cnp", "5030303000003"),
            ("email", email),
            ("password", "student123"),
            ("study_form", "Zi"),
            ("study_year", "II")));

        var student = factory.Database.One("select id from students where email=$email", ("$email", email));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(student);
    }

// 13
    [Fact]
    public async Task AddStudent_WithInvalidCnp_RedirectsWithError()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "secretariat", "secretariat123");

        var response = await client.PostAsync("/students/add", Form(
            ("last_name", "Test"),
            ("first_name", "Cnp"),
            ("cnp", "123"),
            ("email", "cnp.invalid@student.ro"),
            ("password", "student123"),
            ("study_form", "Zi"),
            ("study_year", "I")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("CNP", WebUtility.UrlDecode(response.Headers.Location?.OriginalString));
    }

// 14
    [Fact]
    public async Task Teacher_WithInvalidPhone_RedirectsWithError()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "secretariat", "secretariat123");

        var response = await client.PostAsync("/teachers/add", Form(
            ("last_name", "Test"),
            ("first_name", "Profesor"),
            ("email", "profesor.invalid@facultate.ro"),
            ("password", "profesor123"),
            ("phone", "abc"),
            ("department", "Calculatoare")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Telefon invalid", WebUtility.UrlDecode(response.Headers.Location?.OriginalString));
    }

// 15
    [Fact]
    public async Task Professor_CanAddGrade()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "profesor", "profesor123");

        var response = await client.PostAsync("/grades/add", Form(
            ("student_id", "1"),
            ("discipline_id", "1"),
            ("value", "7"),
            ("semester", "1")));

        var grade = factory.Database.One("select id from grades where student_id=1 and discipline_id=1 and value=7");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(grade);
    }

// 16
    [Fact]
    public async Task AddGrade_WithInvalidValue_RedirectsWithError()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "profesor", "profesor123");

        var response = await client.PostAsync("/grades/add", Form(
            ("student_id", "1"),
            ("discipline_id", "1"),
            ("value", "11"),
            ("semester", "1")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Nota trebuie sa fie intre 1 si 10", WebUtility.UrlDecode(response.Headers.Location?.OriginalString));
    }

// 17
    [Fact]
    public async Task StudentsCsvExport_ReturnsCsvHeadersAndSeedStudent()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "admin", "admin123");

        var response = await client.GetAsync("/exports/students.csv");
        var csv = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"last_name\"", csv);
        Assert.Contains("\"Popescu\"", csv);
    }

// 18
    [Fact]
    public async Task DocumentUpload_CreatesDatabaseRecord()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "student", "student123");

        using var multipart = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("continut test"));
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("text/plain");
        multipart.Add(fileContent, "file", "adeverinta-test.txt");

        var response = await client.PostAsync("/documents/upload", multipart);
        var document = factory.Database.One("select id from documents where original_name=$name", ("$name", "adeverinta-test.txt"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(document);
    }

// 19
    [Fact]
    public async Task Profile_WithInvalidEmail_RedirectsWithError()
    {
        using var factory = new GestiuneStudentiFactory();
        var client = CreateClient(factory);
        await LoginAsync(client, "student", "student123");

        var response = await client.PostAsync("/profile", Form(("email", "invalid"), ("password", "")));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("Email invalid", WebUtility.UrlDecode(response.Headers.Location?.OriginalString));
    }

    private static HttpClient CreateClient(GestiuneStudentiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password) =>
        client.PostAsync("/login", Form(("username", username), ("password", password)));

    private static FormUrlEncodedContent Form(params (string Name, string Value)[] values) =>
        new(values.Select(value => new KeyValuePair<string, string>(value.Name, value.Value)));
}
