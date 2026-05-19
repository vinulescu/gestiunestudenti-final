# Sistem informatic pentru gestiunea automata a studentilor facultatii

Aplicatie web ASP.NET Core 8 + SQL Server LocalDB pentru cerinta GASF. Proiectul implementeaza cele 50 de functionalitati din document: portal public, autentificare, roluri, utilizatori, studenti, profesori, discipline, note, e-registru, documente, export CSV, printare, timestamp-uri, autor modificari, jurnalizare si paginare.

## Rulare

```powershell
dotnet restore
dotnet run --project .\gestiunestudenti\gestiunestudenti.csproj --urls http://localhost:5087
```

Deschide in browser: `http://localhost:5087`

## Conturi demo

| Rol | Username | Parola |
| --- | --- | --- |
| Administrator | admin | admin123 |
| Secretariat | secretariat | secretariat123 |
| Profesor | profesor | profesor123 |
| Student | student | student123 |

## Teste automate

Proiectul include suita `gestiunestudenti.Tests`, realizata cu xUnit si `Microsoft.AspNetCore.Mvc.Testing`.

```powershell
dotnet test .\gestiunestudenti.sln
```

Suita contine 19 teste automate pentru pagini publice, autentificare, acces pe roluri, register, studenti, profesori, note, export CSV, upload documente si profil.

## Prezentare

Prezentarea pentru predare este in fisierul:

`prezentare_GASF_implementare_si_teste.pptx`

## Validare conturi

Conturile demo sunt deja active. Orice cont creat din pagina `Register` este salvat ca inactiv si poate intra in aplicatie doar dupa aprobarea administratorului din meniul `Utilizatori`.

## Baza de date

Baza de date utilizata este SQL Server LocalDB:

`Server=(localdb)\MSSQLLocalDB;Database=GASF;Trusted_Connection=True`

La prima pornire aplicatia creeaza automat baza `GASF`, schema, rolurile, conturile demo si cateva date initiale. In Visual Studio, apasa Refresh in SQL Server Object Explorer pe `(localdb)\MSSQLLocalDB`, apoi deschide `Databases > GASF > Tables`. Schema SQL este documentata in `database_schema.sql`.

## Module implementate

- Portal public: homepage, contact secretariat, structura anului universitar, planuri de invatamant si orar.
- Securitate: login, logout, inregistrare, rol curent afisat, acces diferentiat si conturi noi aprobate de administrator.
- Utilizatori: listare admin, validare cont, dezactivare cont, schimbare parola si email propriu.
- Studenti si profesori: adaugare, listare, editare, cautare, dezactivare, dropdown pentru forma/an, CNP exact 13 cifre, telefon in format valid si email valid.
- Discipline si note: discipline, credite/ore, doua semestre, introducere note, validare 1-10, corectare nota, e-registru si medie.
- Documente: upload, salvare referinta in DB, download, listare, cautare dupa autor, stergere document propriu.
- Rapoarte: export studenti CSV, export centralizator note CSV, printare pagina, timestamp-uri, autor modificari si jurnalizare.
