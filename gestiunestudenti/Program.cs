using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/login";
        o.LogoutPath = "/logout";
        o.AccessDeniedPath = "/login";
    });
builder.Services.AddAuthorization();
var connectionString = builder.Configuration.GetConnectionString("GASF")
    ?? builder.Configuration["GASF_CONNECTION_STRING"]
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=GASF;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";
builder.Services.AddSingleton(new Db(connectionString));

var app = builder.Build();
var db = app.Services.GetRequiredService<Db>();
db.Initialize();

var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(webRoot);
app.Environment.WebRootPath = webRoot;
Directory.CreateDirectory(Path.Combine(webRoot, "uploads"));
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", (HttpContext ctx) => Html(Page(ctx, "GASF", """
<section class="hero">
  <div>
    <p class="eyebrow">Portal academic integrat</p>
    <h1>Sistem informatic pentru gestiunea automata a studentilor facultatii</h1>
    <p>Portal web pentru studenti, profesori, secretariat si administrator: studenti, discipline, note, documente, rapoarte CSV si jurnalizare.</p>
    <a class="btn" href="/login">Autentificare</a>
    <a class="btn secondary" href="/register">Inregistrare</a>
  </div>
  <div class="hero-panel">
    <h2>Acces rapid</h2>
    <a href="/academic-year">Structura an universitar</a>
    <a href="/curriculum">Planuri de invatamant</a>
    <a href="/schedule">Orar si formatiuni</a>
    <a href="/contact">Contact secretariat</a>
  </div>
</section>
<section class="stats">
  <article><span>4</span><p>roluri de utilizator</p></article>
  <article><span>50</span><p>cerinte functionale</p></article>
  <article><span>CSV</span><p>export rapoarte</p></article>
  <article><span>DB</span><p>baza de date SQL Server</p></article>
</section>
<div class="grid">
  <article><h3>Student</h3><p>Vizualizeaza disciplinele, documentele proprii si pagina Notele mele.</p></article>
  <article><h3>Profesor</h3><p>Consulta studentii si introduce sau corecteaza notele.</p></article>
  <article><h3>Secretariat</h3><p>Administreaza studenti, profesori, discipline si documente.</p></article>
  <article><h3>Administrator</h3><p>Valideaza conturi, gestioneaza utilizatori si consulta jurnalul.</p></article>
</div>
""")));

app.MapGet("/contact", (HttpContext ctx) => Html(Page(ctx, "Contact secretariat", """
<h1>Contact secretariat</h1>
<table><tr><th>Departament</th><th>Email</th><th>Telefon</th><th>Program</th></tr>
<tr><td>Secretariat studenti</td><td>secretariat@facultate.ro</td><td>0251 000 100</td><td>Luni-Vineri 09:00-14:00</td></tr>
<tr><td>Decanat</td><td>decanat@facultate.ro</td><td>0251 000 200</td><td>Luni-Joi 10:00-13:00</td></tr></table>
""")));

app.MapGet("/academic-year", (HttpContext ctx) => Html(Page(ctx, "Structura anului universitar", """
<h1>Structura anului universitar</h1>
<table><tr><th>Perioada</th><th>Activitate</th></tr>
<tr><td>01.10 - 20.12</td><td>Semestrul I - activitate didactica</td></tr>
<tr><td>06.01 - 26.01</td><td>Sesiune examene semestrul I</td></tr>
<tr><td>17.02 - 30.05</td><td>Semestrul II - activitate didactica</td></tr>
<tr><td>02.06 - 22.06</td><td>Sesiune examene semestrul II</td></tr></table>
""")));

app.MapGet("/curriculum", (HttpContext ctx) => Html(Page(ctx, "Planuri de invatamant", """
<h1>Planuri de invatamant</h1>
<table><tr><th>An</th><th>Semestru</th><th>Discipline</th></tr>
<tr><td>I</td><td>1</td><td>Programare, Matematica, Informatica aplicata</td></tr>
<tr><td>I</td><td>2</td><td>Baze de date, POO, Sisteme de operare</td></tr>
<tr><td>II</td><td>1</td><td>Inginerie software, Retele, Aplicatii web</td></tr>
<tr><td>II</td><td>2</td><td>Proiect software, Sisteme distribuite, Practica</td></tr></table>
""")));

app.MapGet("/schedule", (HttpContext ctx) => Html(Page(ctx, "Formatiuni si orar", """
<h1>Formatiuni de studiu si orar</h1>
<table><tr><th>Grupa</th><th>Zi</th><th>Interval</th><th>Disciplina</th></tr>
<tr><td>CR 3.1</td><td>Luni</td><td>08:00-10:00</td><td>Inginerie software</td></tr>
<tr><td>CR 3.2</td><td>Miercuri</td><td>10:00-12:00</td><td>Baze de date</td></tr></table>
""")));

app.MapGet("/login", (HttpContext ctx) => Html(Page(ctx, "Autentificare", Form("/login", "Autentificare", """
<label>Username<input name="username" required></label>
<label>Parola<input name="password" type="password" required></label>
<button>Login</button>
"""))));

app.MapPost("/login", async (HttpContext ctx, Db db) =>
{
    var f = await ctx.Request.ReadFormAsync();
    var user = db.One("select u.*, r.name role from users u join roles r on r.id=u.role_id where username=$u and password_hash=$p",
        ("$u", f["username"].ToString()), ("$p", Hash(f["password"].ToString())));
    if (user is null) return Results.Content(Page(ctx, "Autentificare", Alert("Username sau parola invalida.", false) + LoginForm()), "text/html");
    if (!Active(user["active"])) return Results.Content(Page(ctx, "Autentificare", Alert("Contul exista, dar asteapta validarea administratorului.", false) + LoginForm()), "text/html");
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, S(user["id"])),
        new(ClaimTypes.Name, S(user["username"])),
        new(ClaimTypes.Role, S(user["role"])),
        new("email", S(user["email"]))
    };
    await ctx.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    return Results.Redirect("/dashboard?ok=Autentificare reusita");
});

app.MapGet("/register", (HttpContext ctx, Db db) => Html(Page(ctx, "Inregistrare", Form("/register", "Inregistrare utilizator nou", $"""
<label>Username<input name="username" required></label>
<label>Email<input name="email" type="email" required></label>
<label>Parola<input name="password" type="password" required></label>
<label>Rol de baza<select name="role_id">{Options(db, "select id,name from roles where name in ('Student','Profesor','Secretariat')", "")}</select></label>
<button>Creare cont</button>
"""))));

app.MapPost("/register", async (HttpContext ctx, Db db) =>
{
    var f = await ctx.Request.ReadFormAsync();
    if (!ValidEmail(f["email"].ToString())) return Html(Page(ctx, "Inregistrare", Alert("Email invalid. Adresa trebuie sa contina @ si domeniu valid.", false) + RegisterForm(db)));
    try
    {
        db.Exec("insert into users(username,email,password_hash,role_id,active,created_at) values($u,$e,$p,$r,0,datetime('now'))",
            ("$u", f["username"].ToString()), ("$e", f["email"].ToString()), ("$p", Hash(f["password"].ToString())), ("$r", f["role_id"].ToString()));
        db.Log(null, "REGISTER", "users", f["username"].ToString());
        return Results.Redirect("/login?ok=Cont creat. Asteapta validarea administratorului.");
    }
    catch (SqlException)
    {
        return Results.Content(Page(ctx, "Inregistrare", Alert("Username-ul exista deja.", false) + RegisterForm(db)), "text/html");
    }
});

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync();
    return Results.Redirect("/?ok=Delogare reusita");
});

app.MapGet("/dashboard", (HttpContext ctx, Db db) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    var counts = db.One("select (select count(*) from students where active=1) students,(select count(*) from teachers) teachers,(select count(*) from disciplines) disciplines,(select count(*) from grades) grades")!;
    return Results.Content(Page(ctx, "Dashboard", $"""
<h1>Dashboard</h1>
<p class="notice">Esti logat ca: <b>{Role(ctx)}</b> ({User(ctx)})</p>
<div class="grid">
<article><h3>Studenti</h3><p class="metric">{S(counts["students"])}</p></article>
<article><h3>Profesori</h3><p class="metric">{S(counts["teachers"])}</p></article>
<article><h3>Discipline</h3><p class="metric">{S(counts["disciplines"])}</p></article>
<article><h3>Note</h3><p class="metric">{S(counts["grades"])}</p></article>
</div>
"""), "text/html");
});

app.MapGet("/profile", (HttpContext ctx) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    return Results.Content(Page(ctx, "Profil", Form("/profile", "Date personale", $"""
<label>Email<input name="email" type="email" value="{H(ctx.User.FindFirstValue("email"))}" required></label>
<label>Parola noua<input name="password" type="password" placeholder="Completeaza doar daca se modifica"></label>
<button>Actualizeaza profilul</button>
""")), "text/html");
});

app.MapPost("/profile", async (HttpContext ctx, Db db) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    if (!ValidEmail(f["email"].ToString())) return Results.Redirect("/profile?err=Email invalid. Adresa trebuie sa contina @ si domeniu valid");
    if (!string.IsNullOrWhiteSpace(f["password"])) db.Exec("update users set email=$e,password_hash=$p where id=$id", ("$e", f["email"].ToString()), ("$p", Hash(f["password"].ToString())), ("$id", Uid(ctx)));
    else db.Exec("update users set email=$e where id=$id", ("$e", f["email"].ToString()), ("$id", Uid(ctx)));
    db.Log(Uid(ctx), "UPDATE_PROFILE", "users", Uid(ctx));
    return Results.Redirect("/profile?ok=Profil actualizat");
});

app.MapGet("/users", (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator")) return Results.Redirect("/login");
    db.SyncAllPeopleUsers();
    var rows = db.All("select u.id,u.username,u.email,r.name role,u.active,u.created_at from users u join roles r on r.id=u.role_id order by r.name,u.username");
    return Results.Content(Page(ctx, "Utilizatori", "<h1>Utilizatori</h1><p class=\"notice\">Aici apar toate conturile: Administrator, Secretariat, Profesor si Student. Conturile create prin Register devin active dupa validare.</p>" + UsersTable(rows)), "text/html");
});

app.MapPost("/users/approve", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    db.Exec("update users set active=1 where id=$id", ("$id", f["id"].ToString()));
    db.Log(Uid(ctx), "APPROVE", "users", f["id"].ToString());
    return Results.Redirect("/users?ok=Cont validat");
});

app.MapPost("/users/deactivate", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    db.Exec("update users set active=0 where id=$id and id<>$me", ("$id", f["id"].ToString()), ("$me", Uid(ctx)));
    db.Log(Uid(ctx), "DEACTIVATE", "users", f["id"].ToString());
    return Results.Redirect("/users?ok=Utilizator dezactivat");
});

app.MapGet("/students", (HttpContext ctx, Db db) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    var q = ctx.Request.Query["q"].ToString();
    var page = Math.Max(1, I(ctx.Request.Query["page"], 1));
    const int size = 20;
var rows = db.All("""
select id,last_name Nume,first_name Prenume,cnp CNP,email Email,study_form Forma,study_year An,active Activ,created_at Creat
from students where last_name like $q order by last_name,first_name offset $o rows fetch next $l rows only
""", ("$q", $"%{q}%"), ("$l", size), ("$o", (page - 1) * size));
    var total = Convert.ToInt32(db.Scalar("select count(*) from students where last_name like $q", ("$q", $"%{q}%")));
    var canManageStudents = Allowed(ctx, "Administrator", "Secretariat");
    var body = $"""
<h1>Studenti</h1>
<form method="get" class="toolbar"><input name="q" value="{H(q)}" placeholder="Cauta dupa nume"><button>Cauta</button><a class="btn" href="/exports/students.csv">Export CSV</a><button type="button" onclick="window.print()">Printeaza pagina</button></form>
{(canManageStudents ? StudentForm(db) : "")}
{Table(rows, "students", canEdit: canManageStudents, canDelete: canManageStudents, transcript: true)}
{Pager("/students", page, total, size, $"q={Uri.EscapeDataString(q)}")}
""";
    return Results.Content(Page(ctx, "Studenti", body), "text/html");
});

app.MapPost("/students/add", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var studentError = ValidateStudentForm(f);
    if (studentError != "") return Results.Redirect("/students?err=" + Uri.EscapeDataString(studentError));
    try
    {
        var student = StudentValues(f);
        db.Exec("insert into students(last_name,first_name,cnp,email,study_form,study_year,active,created_at,updated_by) values($n,$p,$c,$e,$f,$a,1,datetime('now'),$u)",
            ("$n", student.LastName), ("$p", student.FirstName), ("$c", student.Cnp), ("$e", student.Email), ("$f", student.StudyForm), ("$a", student.StudyYear), ("$u", Uid(ctx)));
        db.EnsureStudentUser(student, f["password"].ToString());
        db.Log(Uid(ctx), "CREATE", "students", student.LastName);
        return Results.Redirect("/students?ok=Student salvat si adaugat la utilizatori");
    }
    catch (SqlException ex)
    {
        return Results.Redirect("/students?err=" + Uri.EscapeDataString("Studentul nu a fost salvat. Verifica baza de date: " + ex.Number));
    }
});

app.MapPost("/students/edit", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var studentError = ValidateStudentForm(f);
    if (studentError != "") return Results.Redirect("/students?err=" + Uri.EscapeDataString(studentError));
    var student = StudentValues(f);
    db.Exec("update students set last_name=$n,first_name=$p,cnp=$c,email=$e,study_form=$f,study_year=$a,updated_by=$u where id=$id",
        ("$n", student.LastName), ("$p", student.FirstName), ("$c", student.Cnp), ("$e", student.Email), ("$f", student.StudyForm), ("$a", student.StudyYear), ("$u", Uid(ctx)), ("$id", f["id"].ToString()));
    db.Log(Uid(ctx), "UPDATE", "students", f["id"].ToString());
    return Results.Redirect("/students?ok=Student actualizat");
});

app.MapPost("/students/delete", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    db.Exec("update students set active=0,updated_by=$u where id=$id", ("$id", f["id"].ToString()), ("$u", Uid(ctx)));
    db.Log(Uid(ctx), "DEACTIVATE", "students", f["id"].ToString());
    return Results.Redirect("/students?ok=Student marcat inactiv");
});

app.MapGet("/teachers", (HttpContext ctx, Db db) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    var rows = db.All("select id,last_name Nume,first_name Prenume,email Email,phone Telefon,department Departament,created_at Creat from teachers order by last_name");
    var canManageTeachers = Allowed(ctx, "Administrator", "Secretariat");
    return Results.Content(Page(ctx, "Cadre didactice", "<h1>Cadre didactice</h1>" + (canManageTeachers ? TeacherForm() : "") + Table(rows, "teachers", canEdit: canManageTeachers, canDelete: false)), "text/html");
});

app.MapPost("/teachers/add", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var teacherError = ValidateTeacherForm(f);
    if (teacherError != "") return Results.Redirect("/teachers?err=" + Uri.EscapeDataString(teacherError));
    db.Exec("insert into teachers(last_name,first_name,email,phone,department,created_at,updated_by) values($n,$p,$e,$t,$d,datetime('now'),$u)",
        ("$n", f["last_name"].ToString()), ("$p", f["first_name"].ToString()), ("$e", f["email"].ToString()), ("$t", f["phone"].ToString()), ("$d", f["department"].ToString()), ("$u", Uid(ctx)));
    db.EnsureUser(f["email"].ToString().Trim(), "Profesor", f["password"].ToString());
    db.Log(Uid(ctx), "CREATE", "teachers", f["last_name"].ToString());
    return Results.Redirect("/teachers?ok=Profesor salvat si adaugat la utilizatori");
});

app.MapPost("/teachers/edit", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var teacherError = ValidateTeacherForm(f);
    if (teacherError != "") return Results.Redirect("/teachers?err=" + Uri.EscapeDataString(teacherError));
    db.Exec("update teachers set last_name=$n,first_name=$p,email=$e,phone=$t,department=$d,updated_by=$u where id=$id",
        ("$n", f["last_name"].ToString()), ("$p", f["first_name"].ToString()), ("$e", f["email"].ToString()), ("$t", f["phone"].ToString()), ("$d", f["department"].ToString()), ("$u", Uid(ctx)), ("$id", f["id"].ToString()));
    db.Log(Uid(ctx), "UPDATE", "teachers", f["id"].ToString());
    return Results.Redirect("/teachers?ok=Profesor actualizat");
});

app.MapGet("/disciplines", (HttpContext ctx, Db db) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    var rows = db.All("select id,name Disciplina,credits Credite,hours Ore,semester Semestru,created_at Creat from disciplines order by name");
    var canManageDisciplines = Allowed(ctx, "Administrator", "Secretariat");
    return Results.Content(Page(ctx, "Discipline", "<h1>Discipline</h1>" + (canManageDisciplines ? DisciplineForm() : "") + Table(rows, "disciplines", canEdit: canManageDisciplines)), "text/html");
});

app.MapPost("/disciplines/add", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var semester = I(f["semester"], 0);
    if (semester is < 1 or > 2) return Results.Redirect("/disciplines?err=Semestrul trebuie sa fie 1 sau 2");
    db.Exec("insert into disciplines(name,credits,hours,semester,created_at,updated_by) values($n,$c,$h,$s,datetime('now'),$u)",
        ("$n", f["name"].ToString()), ("$c", f["credits"].ToString()), ("$h", f["hours"].ToString()), ("$s", f["semester"].ToString()), ("$u", Uid(ctx)));
    db.Log(Uid(ctx), "CREATE", "disciplines", f["name"].ToString());
    return Results.Redirect("/disciplines?ok=Disciplina salvata");
});

app.MapPost("/disciplines/edit", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var semester = I(f["semester"], 0);
    if (semester is < 1 or > 2) return Results.Redirect("/disciplines?err=Semestrul trebuie sa fie 1 sau 2");
    db.Exec("update disciplines set name=$n,credits=$c,hours=$h,semester=$s,updated_by=$u where id=$id",
        ("$n", f["name"].ToString()), ("$c", f["credits"].ToString()), ("$h", f["hours"].ToString()), ("$s", f["semester"].ToString()), ("$u", Uid(ctx)), ("$id", f["id"].ToString()));
    db.Log(Uid(ctx), "UPDATE", "disciplines", f["id"].ToString());
    return Results.Redirect("/disciplines?ok=Disciplina actualizata");
});

app.MapGet("/grades", (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat", "Profesor")) return Results.Redirect("/login");
    var rows = db.All("""
select g.id,s.last_name + ' ' + s.first_name Student,d.name Disciplina,g.value Nota,g.semester Semestru,g.created_at Creat
from grades g join students s on s.id=g.student_id join disciplines d on d.id=g.discipline_id order by g.created_at desc
""");
    return Results.Content(Page(ctx, "Note", "<h1>Note</h1>" + GradeForm(db) + $"""<p><a class="btn" href="/exports/grades.csv">Export centralizator CSV</a><button onclick="window.print()">Printeaza pagina</button></p>""" + Table(rows, "grades", canEdit: true)), "text/html");
});

app.MapPost("/grades/add", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat", "Profesor")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var value = I(f["value"], 0);
    var semester = I(f["semester"], 0);
    if (value < 1 || value > 10) return Results.Redirect("/grades?err=Nota trebuie sa fie intre 1 si 10");
    if (semester is < 1 or > 2) return Results.Redirect("/grades?err=Semestrul trebuie sa fie 1 sau 2");
    db.Exec("insert into grades(student_id,discipline_id,value,semester,created_at,updated_by) values($s,$d,$v,$sem,datetime('now'),$u)",
        ("$s", f["student_id"].ToString()), ("$d", f["discipline_id"].ToString()), ("$v", value), ("$sem", f["semester"].ToString()), ("$u", Uid(ctx)));
    db.Log(Uid(ctx), "CREATE", "grades", $"student {f["student_id"]}");
    return Results.Redirect("/grades?ok=Nota salvata");
});

app.MapPost("/grades/edit", async (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator", "Secretariat", "Profesor")) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var value = I(f["value"], 0);
    var semester = I(f["semester"], 0);
    if (value < 1 || value > 10) return Results.Redirect("/grades?err=Nota trebuie sa fie intre 1 si 10");
    if (semester is < 1 or > 2) return Results.Redirect("/grades?err=Semestrul trebuie sa fie 1 sau 2");
    db.Exec("update grades set student_id=$s,discipline_id=$d,value=$v,semester=$sem,updated_by=$u where id=$id",
        ("$s", f["student_id"].ToString()), ("$d", f["discipline_id"].ToString()), ("$v", value), ("$sem", f["semester"].ToString()), ("$u", Uid(ctx)), ("$id", f["id"].ToString()));
    db.Log(Uid(ctx), "UPDATE", "grades", f["id"].ToString());
    return Results.Redirect("/grades?ok=Nota actualizata");
});

app.MapGet("/my-grades", (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Student")) return Results.Redirect("/login");
    var student = db.One("select * from students where email=$email and active=1", ("$email", ctx.User.FindFirstValue("email") ?? ""));
    if (student is null)
    {
        return Results.Content(Page(ctx, "Notele mele", """
<h1>Notele mele</h1>
<p class="notice error">Nu exista inregistrare de student asociata acestui cont. Contacteaza secretariatul pentru asocierea emailului contului cu emailul studentului.</p>
"""), "text/html");
    }
    var id = S(student["id"]);
    var rows = db.All("""
select d.name Disciplina,d.credits Credite,d.hours Ore,g.value Nota,g.semester Semestru,g.created_at Data
from grades g join disciplines d on d.id=g.discipline_id
where g.student_id=$id order by g.semester,d.name
""", ("$id", id));
    var avg = db.Scalar("select round(avg(value),2) from grades where student_id=$id", ("$id", id));
    return Results.Content(Page(ctx, "Notele mele", $"""
<h1>Notele mele</h1>
<p class="notice">Student: <b>{H(S(student["last_name"]))} {H(S(student["first_name"]))}</b> | Media: <b>{H(S(avg))}</b></p>
<button onclick="window.print()">Printeaza pagina</button>
{Table(rows, "transcript")}
"""), "text/html");
});

app.MapGet("/students/{id:int}/transcript", (HttpContext ctx, Db db, int id) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    if (Allowed(ctx, "Student"))
    {
        var owned = db.One("select id from students where id=$id and email=$email", ("$id", id), ("$email", ctx.User.FindFirstValue("email") ?? ""));
        if (owned is null) return Results.Redirect("/my-grades");
    }
    var st = db.One("select * from students where id=$id", ("$id", id));
    if (st is null) return Results.NotFound();
    var rows = db.All("""
select d.name Disciplina,d.credits Credite,d.hours Ore,g.value Nota,g.semester Semestru,g.created_at Data
from grades g join disciplines d on d.id=g.discipline_id where g.student_id=$id order by g.semester,d.name
""", ("$id", id));
    var avg = db.Scalar("select round(avg(value),2) from grades where student_id=$id", ("$id", id));
    return Results.Content(Page(ctx, "e-Registru matricol", $"""
<h1>e-Registru matricol: {H(S(st["last_name"]))} {H(S(st["first_name"]))}</h1>
<p class="notice">Media matematica simpla: <b>{H(S(avg))}</b></p>
<button onclick="window.print()">Printeaza pagina</button>
{Table(rows, "transcript")}
"""), "text/html");
});

app.MapGet("/documents", (HttpContext ctx, Db db) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    var author = ctx.Request.Query["author"].ToString();
    var rows = db.All("""
select d.id,u.username Autor,d.original_name Fisier,d.created_at Creat,d.path Link
from documents d join users u on u.id=d.user_id
where u.username like $a order by d.created_at desc
""", ("$a", $"%{author}%"));
    return Results.Content(Page(ctx, "Documente", $"""
<h1>Documente</h1>
<form method="get" class="toolbar"><input name="author" value="{H(author)}" placeholder="Cauta dupa autor"><button>Cauta</button></form>
<form action="/documents/upload" method="post" enctype="multipart/form-data" class="panel"><h2>Incarcare document</h2><input type="file" name="file" required><button>Upload</button></form>
{DocumentTable(rows, ctx)}
"""), "text/html");
});

app.MapPost("/documents/upload", async (HttpContext ctx, Db db, IWebHostEnvironment env) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var file = f.Files["file"];
    if (file is null || file.Length == 0) return Results.Redirect("/documents?err=Selecteaza un fisier");
    var safe = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
    var rel = "/uploads/" + safe;
    var full = Path.Combine(env.WebRootPath, "uploads", safe);
    await using (var stream = File.Create(full)) await file.CopyToAsync(stream);
    db.Exec("insert into documents(user_id,original_name,path,created_at) values($u,$o,$p,datetime('now'))", ("$u", Uid(ctx)), ("$o", file.FileName), ("$p", rel));
    db.Log(Uid(ctx), "UPLOAD", "documents", file.FileName);
    return Results.Redirect("/documents?ok=Document incarcat");
});

app.MapPost("/documents/delete", async (HttpContext ctx, Db db, IWebHostEnvironment env) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    var f = await ctx.Request.ReadFormAsync();
    var row = db.One("select * from documents where id=$id", ("$id", f["id"].ToString()));
    if (row is null) return Results.Redirect("/documents");
    if (S(row["user_id"]) != Uid(ctx) && !Allowed(ctx, "Administrator")) return Results.Redirect("/documents?err=Poti sterge doar documentele proprii");
    db.Exec("delete from documents where id=$id", ("$id", f["id"].ToString()));
    var full = Path.Combine(env.WebRootPath, S(row["path"]).TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
    if (File.Exists(full)) File.Delete(full);
    db.Log(Uid(ctx), "DELETE", "documents", f["id"].ToString());
    return Results.Redirect("/documents?ok=Document sters");
});

app.MapGet("/exports/students.csv", (HttpContext ctx, Db db) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    return Csv(db.All("select id,last_name,first_name,cnp,email,study_form,study_year,created_at from students where active=1 order by last_name"));
});

app.MapGet("/exports/grades.csv", (HttpContext ctx, Db db) =>
{
    if (!Logged(ctx)) return Results.Redirect("/login");
    return Csv(db.All("""
select s.study_form,s.study_year,s.last_name,s.first_name,d.name discipline,g.value grade,g.semester
from grades g join students s on s.id=g.student_id join disciplines d on d.id=g.discipline_id
order by s.study_form,s.study_year,s.last_name,s.first_name
"""));
});

app.MapGet("/audit", (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator")) return Results.Redirect("/login");
    var rows = db.All("select top 200 a.id,u.username Utilizator,a.action Actiune,a.entity Entitate,a.details Detalii,a.created_at Data from audit_logs a left join users u on u.id=a.user_id order by a.id desc");
    return Results.Content(Page(ctx, "Jurnalizare", "<h1>Jurnalizare operatii</h1>" + Table(rows, "audit")), "text/html");
});

app.MapGet("/database", (HttpContext ctx, Db db) =>
{
    if (!Allowed(ctx, "Administrator")) return Results.Redirect("/login");
    var tables = db.TableNames();
    var selected = ctx.Request.Query["table"].ToString();
    if (selected == "" || !tables.Contains(selected)) selected = tables.FirstOrDefault() ?? "";
    var tableLinks = string.Join("", tables.Select(t => $"""<a class="btn {(t == selected ? "secondary" : "")}" href="/database?table={Uri.EscapeDataString(t)}">{H(t)}</a>"""));
    var rows = selected == "" ? [] : db.All($"select top 100 * from {Db.QuoteIdentifier(selected)}");
    var body = $"""
<h1>Baza de date SQL Server</h1>
<div class="toolbar">{tableLinks}</div>
<h2>{H(selected)}</h2>
{Table(rows, "database")}
""";
    return Results.Content(Page(ctx, "Baza de date", body), "text/html");
});

app.Run();

static IResult Html(string html) => Results.Content(html, "text/html; charset=utf-8");

static string Page(HttpContext ctx, string title, string body)
{
    var ok = ctx.Request.Query["ok"].ToString();
    var err = ctx.Request.Query["err"].ToString();
    const string style = "html,body{min-height:100%;display:block}body{margin:0;font-family:Segoe UI,Arial,sans-serif;color:#17202a;background:#f5f7fb}.nav{display:flex;gap:12px;align-items:center;flex-wrap:wrap;background:#17324d;color:white;padding:12px 24px}.nav a{color:white;text-decoration:none}.brand{font-weight:700;margin-right:auto}.wrap{max-width:1180px;margin:auto;padding:24px}.hero{display:grid;grid-template-columns:minmax(0,1.5fr) minmax(260px,.75fr);gap:24px;align-items:center;background:linear-gradient(135deg,#dbeafe,#f8fafc);border-left:6px solid #1d4ed8;padding:36px;margin-bottom:18px}.hero h1{font-size:38px;margin:0 0 12px;color:#17324d}.hero p{font-size:18px;line-height:1.5}.eyebrow{text-transform:uppercase;font-size:13px!important;font-weight:700;letter-spacing:.08em;color:#1d4ed8}.hero-panel{background:white;border:1px solid #cbd5e1;border-radius:8px;padding:18px;box-shadow:0 10px 28px #17324d1a}.hero-panel h2{margin:0 0 10px}.hero-panel a{display:block;padding:10px 0;color:#17324d;text-decoration:none;border-bottom:1px solid #e2e8f0}.hero-panel a:hover{color:#1d4ed8}.stats{display:grid;grid-template-columns:repeat(auto-fit,minmax(160px,1fr));gap:12px;margin:0 0 18px}.stats article{background:#17324d;color:white}.stats span{display:block;font-size:28px;font-weight:800}.stats p{margin:4px 0 0;color:#dbeafe}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(220px,1fr));gap:16px}article,.panel{display:block;background:white;border:1px solid #d8e0ea;border-radius:8px;padding:16px}article h3{margin-top:0}table{width:100%;border-collapse:collapse;background:white;margin:16px 0}th,td{border:1px solid #d8e0ea;padding:9px;text-align:left;vertical-align:top}th{background:#e8eef6}input,select,button,.btn{padding:9px 11px;border:1px solid #aab7c4;border-radius:6px;margin:4px}button,.btn{display:inline-block;background:#1d4ed8;color:white;text-decoration:none;cursor:pointer}.secondary{background:#64748b}.danger{background:#b91c1c}.toolbar{display:flex;gap:6px;align-items:center;flex-wrap:wrap}.formgrid{display:grid;grid-template-columns:repeat(auto-fit,minmax(170px,1fr));gap:8px;align-items:end}.formgrid label{display:flex;flex-direction:column;font-size:14px}.notice{background:#e0f2fe;padding:10px;border-left:4px solid #0284c7}.error{background:#fee2e2;border-left-color:#dc2626}.metric{font-size:30px;font-weight:700}@media(max-width:760px){.hero{grid-template-columns:1fr}.hero h1{font-size:30px}}@media print{.nav,form,.btn,button{display:none}.wrap{padding:0}body{background:white}}";
    return "<!doctype html><html lang=\"ro\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
        $"<title>{H(title)} - GASF</title><style>{style}</style></head><body>" +
        "<nav class=\"nav\"><a class=\"brand\" href=\"/\">GASF</a><a href=\"/contact\">Contact</a><a href=\"/academic-year\">An universitar</a><a href=\"/curriculum\">Planuri</a><a href=\"/schedule\">Orar</a>" +
        PrivateNav(ctx) + "</nav><main class=\"wrap\">" +
        (ok == "" ? "" : Alert(ok, true)) + (err == "" ? "" : Alert(err, false)) + body +
        "</main></body></html>";
}

static string PrivateNav(HttpContext ctx)
{
    if (!Logged(ctx)) return """<a href="/login">Login</a><a href="/register">Inregistrare</a>""";
    if (Allowed(ctx, "Student")) return $"""<a href="/dashboard">Dashboard</a><a href="/my-grades">Notele mele</a><a href="/disciplines">Discipline</a><a href="/documents">Documente</a><a href="/profile">{H(User(ctx))} ({H(Role(ctx))})</a><a href="/logout">Logout</a>""";
    if (Allowed(ctx, "Profesor")) return $"""<a href="/dashboard">Dashboard</a><a href="/students">Studenti</a><a href="/disciplines">Discipline</a><a href="/grades">Note</a><a href="/documents">Documente</a><a href="/profile">{H(User(ctx))} ({H(Role(ctx))})</a><a href="/logout">Logout</a>""";
    var admin = Allowed(ctx, "Administrator") ? """<a href="/users">Utilizatori</a><a href="/audit">Jurnal</a><a href="/database">Baza date</a>""" : "";
    return $"""<a href="/dashboard">Dashboard</a><a href="/students">Studenti</a><a href="/teachers">Profesori</a><a href="/disciplines">Discipline</a><a href="/grades">Note</a><a href="/documents">Documente</a>{admin}<a href="/profile">{H(User(ctx))} ({H(Role(ctx))})</a><a href="/logout">Logout</a>""";
}

static string Form(string action, string title, string fields) => $"""<form class="panel" method="post" action="{action}"><h2>{title}</h2><div class="formgrid">{fields}</div></form>""";
static string LoginForm() => Form("/login", "Autentificare", """<label>Username<input name="username" required></label><label>Parola<input name="password" type="password" required></label><button>Login</button>""");
static string RegisterForm(Db db) => Form("/register", "Inregistrare utilizator nou", $"""<label>Username<input name="username" required></label><label>Email<input name="email" type="email" required></label><label>Parola<input name="password" type="password" required></label><label>Rol<select name="role_id">{Options(db, "select id,name from roles where name in ('Student','Profesor','Secretariat')", "")}</select></label><button>Creare cont</button>""");
static string Alert(string text, bool ok) => $"""<p class="notice {(ok ? "" : "error")}">{H(text)}</p>""";
static string User(HttpContext c) => c.User.Identity?.Name ?? "";
static string Role(HttpContext c) => c.User.FindFirstValue(ClaimTypes.Role) ?? "";
static string Uid(HttpContext c) => c.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
static bool Logged(HttpContext c) => c.User.Identity?.IsAuthenticated == true;
static bool Allowed(HttpContext c, params string[] roles) => Logged(c) && roles.Contains(Role(c));
static string H(string? s) => System.Net.WebUtility.HtmlEncode(s ?? "");
static string S(object? o) => Convert.ToString(o, CultureInfo.InvariantCulture) ?? "";
static bool Active(object? o) => o is bool b ? b : S(o) == "1";
static int I(object? o, int fallback) => int.TryParse(S(o), out var v) ? v : fallback;
static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

static string Options(Db db, string sql, string selected)
{
    var sb = new StringBuilder();
    foreach (var r in db.All(sql))
    {
        var id = S(r["id"]);
        sb.Append($"""<option value="{H(id)}" {(id == selected ? "selected" : "")}>{H(S(r["name"]))}</option>""");
    }
    return sb.ToString();
}

static string StudentForm(Db db) => Form("/students/add", "Adauga student", """
<label>Nume<input name="last_name" required></label><label>Prenume<input name="first_name" required></label><label>CNP<input name="cnp" inputmode="numeric" pattern="\d{13}" minlength="13" maxlength="13" title="CNP-ul trebuie sa contina exact 13 cifre" required></label><label>Email<input name="email" type="email" required></label>
<label>Parola cont<input name="password" type="password" minlength="6" required></label><label>Forma invatamant<select name="study_form"><option>Zi</option><option>IFR</option><option>ID</option></select></label><label>An studiu<select name="study_year"><option>I</option><option>II</option><option>III</option><option>IV</option></select></label><button>Salveaza</button>
""");
static string TeacherForm() => Form("/teachers/add", "Adauga cadru didactic", """<label>Nume<input name="last_name" required></label><label>Prenume<input name="first_name" required></label><label>Email<input name="email" type="email" required></label><label>Parola cont<input name="password" type="password" minlength="6" required></label><label>Telefon<input name="phone" pattern="(0\d{9}|\+40\d{9})" maxlength="12" title="Telefon valid: 07xxxxxxxx sau +407xxxxxxxx"></label><label>Departament<input name="department"></label><button>Salveaza</button>""");
static string DisciplineForm() => Form("/disciplines/add", "Adauga disciplina", """<label>Denumire<input name="name" required></label><label>Credite<input name="credits" type="number" min="1" required></label><label>Ore<input name="hours" type="number" min="1" required></label><label>Semestru<select name="semester"><option value="1">1</option><option value="2">2</option></select></label><button>Salveaza</button>""");
static string GradeForm(Db db) => Form("/grades/add", "Introdu nota", $"""<label>Student<select name="student_id">{Options(db, "select id,last_name + ' ' + first_name name from students where active=1 order by last_name", "")}</select></label><label>Disciplina<select name="discipline_id">{Options(db, "select id,name from disciplines order by name", "")}</select></label><label>Nota<input name="value" type="number" min="1" max="10" required></label><label>Semestru<select name="semester"><option value="1">1</option><option value="2">2</option></select></label><button>Salveaza</button>""");

static string ValidateStudentForm(IFormCollection f)
{
    var student = StudentValues(f);
    if (student.LastName == "" || student.FirstName == "") return "Numele si prenumele sunt obligatorii.";
    if (!Regex.IsMatch(student.Cnp, @"^\d{13}$")) return "CNP invalid. CNP-ul trebuie sa contina exact 13 cifre.";
    if (!ValidEmail(student.Email)) return "Email invalid. Adresa trebuie sa contina @ si domeniu valid.";
    if (!ValidPassword(f["password"].ToString())) return "Parola trebuie sa aiba cel putin 6 caractere.";
    if (!new[] { "Zi", "IFR", "ID" }.Contains(student.StudyForm)) return "Forma de invatamant este invalida.";
    if (!new[] { "I", "II", "III", "IV" }.Contains(student.StudyYear)) return "Anul de studiu este invalid.";
    return "";
}

static StudentInput StudentValues(IFormCollection f) => new(
    f["last_name"].ToString().Trim(),
    f["first_name"].ToString().Trim(),
    f["cnp"].ToString().Trim(),
    f["email"].ToString().Trim(),
    f["study_form"].ToString().Trim(),
    f["study_year"].ToString().Trim());

static string ValidateTeacherForm(IFormCollection f)
{
    if (!ValidEmail(f["email"].ToString())) return "Email invalid. Adresa trebuie sa contina @ si domeniu valid.";
    if (!ValidPassword(f["password"].ToString())) return "Parola trebuie sa aiba cel putin 6 caractere.";
    var phone = f["phone"].ToString();
    if (!string.IsNullOrWhiteSpace(phone) && !Regex.IsMatch(phone, @"^(0\d{9}|\+40\d{9})$")) return "Telefon invalid. Foloseste formatul 07xxxxxxxx sau +407xxxxxxxx.";
    return "";
}

static bool ValidEmail(string email) => Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
static bool ValidPassword(string password) => password.Trim().Length >= 6;

static string Table(List<Dictionary<string, object?>> rows, string entity, bool canEdit = false, bool canDelete = false, bool transcript = false)
{
    if (rows.Count == 0) return "<p>Nu exista inregistrari.</p>";
    var keys = rows[0].Keys.ToList();
    var sb = new StringBuilder("<table><tr>");
    foreach (var k in keys) sb.Append($"<th>{H(k)}</th>");
    if (canEdit || canDelete || transcript || entity == "users") sb.Append("<th>Actiuni</th>");
    sb.Append("</tr>");
    foreach (var r in rows)
    {
        sb.Append("<tr>");
        foreach (var k in keys) sb.Append($"<td>{H(S(r[k]))}</td>");
        if (canEdit || canDelete || transcript || entity == "users")
        {
            sb.Append("<td>");
            if (transcript) sb.Append($"""<a class="btn" href="/students/{S(r["id"])}/transcript">e-Registru</a>""");
            if (canEdit) sb.Append(EditMiniForm(entity, r));
            if (canDelete || entity == "users") sb.Append($"""<form method="post" action="/{entity}/{(entity=="users" ? "deactivate" : "delete")}" style="display:inline" onsubmit="return confirm('Confirmati operatia?')"><input type="hidden" name="id" value="{H(S(r["id"]))}"><button class="danger">Sterge/Dezactiveaza</button></form>""");
            sb.Append("</td>");
        }
        sb.Append("</tr>");
    }
    return sb.Append("</table>").ToString();
}

static string UsersTable(List<Dictionary<string, object?>> rows)
{
    if (rows.Count == 0) return "<p>Nu exista utilizatori.</p>";
    var sb = new StringBuilder("<table><tr><th>ID</th><th>Username</th><th>Email</th><th>Rol</th><th>Status</th><th>Creat</th><th>Actiuni</th></tr>");
    foreach (var r in rows)
    {
        var id = H(S(r["id"]));
        var active = Active(r["active"]);
        sb.Append($"""<tr><td>{id}</td><td>{H(S(r["username"]))}</td><td>{H(S(r["email"]))}</td><td>{H(S(r["role"]))}</td><td>{(active ? "Activ" : "In asteptare")}</td><td>{H(S(r["created_at"]))}</td><td>""");
        if (!active)
        {
            sb.Append($"""<form method="post" action="/users/approve" style="display:inline"><input type="hidden" name="id" value="{id}"><button>Valideaza</button></form>""");
        }
        sb.Append($"""<form method="post" action="/users/deactivate" style="display:inline" onsubmit="return confirm('Dezactivati contul?')"><input type="hidden" name="id" value="{id}"><button class="danger">Dezactiveaza</button></form>""");
        sb.Append("</td></tr>");
    }
    return sb.Append("</table>").ToString();
}

static string EditMiniForm(string entity, Dictionary<string, object?> r)
{
    if (entity == "students") return $"""<details><summary class="btn secondary">Edit</summary><form method="post" action="/students/edit"><input type="hidden" name="id" value="{H(S(r["id"]))}"><input name="last_name" value="{H(S(r["Nume"]))}" required><input name="first_name" value="{H(S(r["Prenume"]))}" required><input name="cnp" value="{H(S(r["CNP"]))}" pattern="[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]" minlength="13" maxlength="13" required><input name="email" type="email" value="{H(S(r["Email"]))}" required><select name="study_form"><option>Zi</option><option>IFR</option><option>ID</option></select><select name="study_year"><option>I</option><option>II</option><option>III</option><option>IV</option></select><button>Salveaza</button></form></details>""";
    if (entity == "teachers") return $"""<details><summary class="btn secondary">Edit</summary><form method="post" action="/teachers/edit"><input type="hidden" name="id" value="{H(S(r["id"]))}"><input name="last_name" value="{H(S(r["Nume"]))}" required><input name="first_name" value="{H(S(r["Prenume"]))}" required><input name="email" type="email" value="{H(S(r["Email"]))}" required><input name="phone" pattern="(0[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]|\+40[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9])" maxlength="12" value="{H(S(r["Telefon"]))}"><input name="department" value="{H(S(r["Departament"]))}"><button>Salveaza</button></form></details>""";
    if (entity == "disciplines") return $"""<details><summary class="btn secondary">Edit</summary><form method="post" action="/disciplines/edit"><input type="hidden" name="id" value="{H(S(r["id"]))}"><input name="name" value="{H(S(r["Disciplina"]))}" required><input name="credits" type="number" min="1" value="{H(S(r["Credite"]))}" required><input name="hours" type="number" min="1" value="{H(S(r["Ore"]))}" required><select name="semester"><option value="1">1</option><option value="2">2</option></select><button>Salveaza</button></form></details>""";
    if (entity == "grades") return $"""<details><summary class="btn secondary">Corecteaza</summary><form method="post" action="/grades/edit"><input type="hidden" name="id" value="{H(S(r["id"]))}"><input name="student_id" placeholder="ID student" required><input name="discipline_id" placeholder="ID disciplina" required><input name="value" type="number" min="1" max="10" value="{H(S(r["Nota"]))}"><select name="semester"><option value="1">1</option><option value="2">2</option></select><button>Salveaza</button></form></details>""";
    return "";
}

static string DocumentTable(List<Dictionary<string, object?>> rows, HttpContext ctx)
{
    if (rows.Count == 0) return "<p>Nu exista documente.</p>";
    var sb = new StringBuilder("<table><tr><th>ID</th><th>Autor</th><th>Fisier</th><th>Creat</th><th>Download</th><th>Actiuni</th></tr>");
    foreach (var r in rows)
    {
        sb.Append($"""<tr><td>{S(r["id"])}</td><td>{H(S(r["Autor"]))}</td><td>{H(S(r["Fisier"]))}</td><td>{H(S(r["Creat"]))}</td><td><a href="{H(S(r["Link"]))}" download>Download</a></td><td><form method="post" action="/documents/delete" onsubmit="return confirm('Stergeti documentul?')"><input type="hidden" name="id" value="{S(r["id"])}"><button class="danger">Sterge</button></form></td></tr>""");
    }
    return sb.Append("</table>").ToString();
}

static string Pager(string path, int page, int total, int size, string query)
{
    var pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
    var sb = new StringBuilder("<p>");
    for (var i = 1; i <= pages; i++) sb.Append($"""<a class="btn {(i == page ? "secondary" : "")}" href="{path}?page={i}&{query}">{i}</a>""");
    return sb.Append("</p>").ToString();
}

static IResult Csv(List<Dictionary<string, object?>> rows)
{
    var sb = new StringBuilder();
    if (rows.Count > 0)
    {
        var keys = rows[0].Keys.ToList();
        sb.AppendLine(string.Join(",", keys.Select(C)));
        foreach (var r in rows) sb.AppendLine(string.Join(",", keys.Select(k => C(S(r[k])))));
    }
    return Results.File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "export.csv");
    static string C(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}

public sealed record StudentInput(string LastName, string FirstName, string Cnp, string Email, string StudyForm, string StudyYear);

public sealed class Db
{
    private readonly string _connectionString;
    public string Path => _connectionString;
    public Db(string connectionString) => _connectionString = connectionString;
    public void Initialize()
    {
        EnsureDatabase();
        Exec("""
if object_id('roles', 'U') is null create table roles(id int identity(1,1) primary key,name nvarchar(50) unique not null);
if object_id('users', 'U') is null create table users(id int identity(1,1) primary key,username nvarchar(100) unique not null,email nvarchar(255) not null,password_hash nvarchar(64) not null,role_id int not null references roles(id),active bit not null default 1,created_at datetime2 not null);
if object_id('students', 'U') is null create table students(id int identity(1,1) primary key,last_name nvarchar(100) not null,first_name nvarchar(100) not null,cnp nvarchar(13) not null,email nvarchar(255) not null,study_form nvarchar(20) not null,study_year nvarchar(10) not null,active bit not null default 1,created_at datetime2 not null,updated_by int null references users(id));
if object_id('teachers', 'U') is null create table teachers(id int identity(1,1) primary key,last_name nvarchar(100) not null,first_name nvarchar(100) not null,email nvarchar(255) not null,phone nvarchar(20) null,department nvarchar(100) null,created_at datetime2 not null,updated_by int null references users(id));
if object_id('disciplines', 'U') is null create table disciplines(id int identity(1,1) primary key,name nvarchar(150) not null,credits int not null,hours int not null,semester int not null,created_at datetime2 not null,updated_by int null references users(id));
if object_id('grades', 'U') is null create table grades(id int identity(1,1) primary key,student_id int not null references students(id),discipline_id int not null references disciplines(id),value int not null check(value between 1 and 10),semester int not null,created_at datetime2 not null,updated_by int null references users(id));
if object_id('documents', 'U') is null create table documents(id int identity(1,1) primary key,user_id int not null references users(id),original_name nvarchar(260) not null,path nvarchar(500) not null,created_at datetime2 not null);
if object_id('audit_logs', 'U') is null create table audit_logs(id int identity(1,1) primary key,user_id int null references users(id),action nvarchar(50) not null,entity nvarchar(50) not null,details nvarchar(500) null,created_at datetime2 not null);
""");
        EnsureColumn("students", "active", "bit not null default 1");
        EnsureColumn("students", "created_at", "datetime2 not null default sysdatetime()");
        EnsureColumn("students", "updated_by", "int null");
        EnsureColumn("teachers", "updated_by", "int null");
        EnsureColumn("disciplines", "updated_by", "int null");
        EnsureColumn("grades", "updated_by", "int null");
        foreach (var role in new[] { "Student", "Profesor", "Secretariat", "Administrator" })
            Exec("if not exists(select 1 from roles where name=$n) insert into roles(name) values($n)", ("$n", role));
        SeedUser("admin", "admin@facultate.ro", "admin123", "Administrator");
        SeedUser("profesor", "profesor@facultate.ro", "profesor123", "Profesor");
        SeedUser("secretariat", "secretariat@facultate.ro", "secretariat123", "Secretariat");
        SeedUser("student", "student@facultate.ro", "student123", "Student");
        if (Convert.ToInt32(Scalar("select count(*) from students")) == 0)
        {
            Exec("insert into students(last_name,first_name,cnp,email,study_form,study_year,active,created_at,updated_by) values('Popescu','Andrei','5010101000001','student@facultate.ro','Zi','III',1,sysdatetime(),1),('Ionescu','Maria','5020202000002','maria.ionescu@student.ro','Zi','II',1,sysdatetime(),1)");
            Exec("insert into teachers(last_name,first_name,email,phone,department,created_at,updated_by) values('Dumitrescu','Ioana','ioana.dumitrescu@facultate.ro','0251000300','Calculatoare',sysdatetime(),1)");
            Exec("insert into disciplines(name,credits,hours,semester,created_at,updated_by) values('Inginerie software',5,56,1,sysdatetime(),1),('Baze de date',6,70,2,sysdatetime(),1)");
            Exec("insert into grades(student_id,discipline_id,value,semester,created_at,updated_by) values(1,1,9,1,sysdatetime(),2),(1,2,8,2,sysdatetime(),2),(2,2,10,2,sysdatetime(),2)");
        }
        Exec("update students set email='student@facultate.ro' where id=1 and email <> 'student@facultate.ro'");
        Exec("update disciplines set semester=1 where semester not in (1,2) and id=1");
        Exec("update disciplines set semester=2 where semester not in (1,2) and id<>1");
        Exec("update grades set semester=1 where semester not in (1,2) and discipline_id=1");
        Exec("update grades set semester=2 where semester not in (1,2) and discipline_id<>1");
        SyncAllPeopleUsers();
    }
    private void SeedUser(string username, string email, string password, string role) => Exec("""
if exists(select 1 from users where username=$u)
    update users set email=$e,password_hash=$p,role_id=(select id from roles where name=$r),active=1 where username=$u
else
    insert into users(username,email,password_hash,role_id,active,created_at) values($u,$e,$p,(select id from roles where name=$r),1,sysdatetime())
""", ("$u", username), ("$e", email), ("$p", HashPassword(password)), ("$r", role));
    public void EnsureStudentUser(StudentInput student, string password)
    {
        EnsureUser(student.Email, "Student", password);
    }
    public void SyncAllPeopleUsers()
    {
        foreach (var row in All("select last_name,first_name,cnp,email,study_form,study_year from students where active=1 and email not in (select email from users)"))
        {
            EnsureStudentUser(new StudentInput(DbString(row["last_name"]), DbString(row["first_name"]), DbString(row["cnp"]), DbString(row["email"]), DbString(row["study_form"]), DbString(row["study_year"])), "student123");
        }
        foreach (var row in All("select email from teachers where email not in (select email from users)"))
        {
            EnsureUser(DbString(row["email"]), "Profesor", "profesor123");
        }
    }
    public void EnsureUser(string email, string role, string defaultPassword)
    {
        email = email.Trim();
        if (email == "" || One("select id from users where email=$e", ("$e", email)) is not null) return;
        var username = UniqueUsername(email);
        Exec("insert into users(username,email,password_hash,role_id,active,created_at) values($u,$e,$p,(select id from roles where name=$r),1,sysdatetime())",
            ("$u", username), ("$e", email), ("$p", HashPassword(defaultPassword)), ("$r", role));
    }
    private string UniqueUsername(string email)
    {
        var local = email.Split('@')[0].ToLowerInvariant();
        var baseName = Regex.Replace(local, @"[^a-z0-9._-]+", ".");
        if (string.IsNullOrWhiteSpace(baseName)) baseName = "student";
        var candidate = baseName;
        var suffix = 1;
        while (One("select id from users where username=$u", ("$u", candidate)) is not null)
        {
            candidate = $"{baseName}{suffix++}";
        }
        return candidate;
    }
    public void Log(string? userId, string action, string entity, string details) => Exec("insert into audit_logs(user_id,action,entity,details,created_at) values($u,$a,$e,$d,sysdatetime())", ("$u", string.IsNullOrWhiteSpace(userId) ? DBNull.Value : userId), ("$a", action), ("$e", entity), ("$d", details));
    public void Exec(string sql, params (string, object?)[] args) { using var c = new SqlConnection(_connectionString); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = NormalizeSql(sql); Add(cmd, args); cmd.ExecuteNonQuery(); }
    public object? Scalar(string sql, params (string, object?)[] args) { using var c = new SqlConnection(_connectionString); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = NormalizeSql(sql); Add(cmd, args); return cmd.ExecuteScalar(); }
    public Dictionary<string, object?>? One(string sql, params (string, object?)[] args) => All(sql, args).FirstOrDefault();
    public List<string> TableNames() => All("select name from sys.tables where name not in ('users','audit_logs') order by name").Select(r => DbString(r["name"])).ToList();
    public static string QuoteIdentifier(string value) => "[" + value.Replace("]", "]]") + "]";
    public List<Dictionary<string, object?>> All(string sql, params (string, object?)[] args)
    {
        using var c = new SqlConnection(_connectionString); c.Open(); using var cmd = c.CreateCommand(); cmd.CommandText = NormalizeSql(sql); Add(cmd, args);
        using var r = cmd.ExecuteReader(); var rows = new List<Dictionary<string, object?>>();
        while (r.Read())
        {
            var d = new Dictionary<string, object?>();
            for (var i = 0; i < r.FieldCount; i++) d[r.GetName(i)] = r.IsDBNull(i) ? "" : r.GetValue(i);
            rows.Add(d);
        }
        return rows;
    }
    private static void Add(SqlCommand cmd, params (string, object?)[] args)
    {
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(ToSqlParam(name), value ?? DBNull.Value);
    }
    private void EnsureColumn(string table, string column, string definition)
    {
        var exists = All("select name from sys.columns where object_id=object_id($table) and name=$column", ("$table", table), ("$column", column)).Any();
        if (!exists) Exec($"alter table {QuoteIdentifier(table)} add {QuoteIdentifier(column)} {definition}");
    }
    private void EnsureDatabase()
    {
        var builder = new SqlConnectionStringBuilder(_connectionString);
        var database = builder.InitialCatalog;
        builder.InitialCatalog = "master";
        using var c = new SqlConnection(builder.ConnectionString);
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "if db_id(@db) is null begin declare @sql nvarchar(max) = N'create database ' + quotename(@db); exec(@sql); end";
        cmd.Parameters.AddWithValue("@db", database);
        cmd.ExecuteNonQuery();
    }
    private static string NormalizeSql(string sql) => Regex.Replace(sql.Replace("datetime('now')", "sysdatetime()"), @"\$([A-Za-z_][A-Za-z0-9_]*)", "@$1");
    private static string ToSqlParam(string name) => name.StartsWith('$') ? "@" + name[1..] : name;
    private static string DbString(object? value) => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    private static string HashPassword(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}

public partial class Program
{
}
