# Clinic Management System

Web application for running a medical clinic: booking, reception check-in, doctor queue, visits, prescriptions, invoices and cash settlement. ASP.NET Core MVC with Clean Architecture.

## Features
- Patients, doctors, specialties and doctor schedules (conflict checks)
- Appointment booking with automatic new-visit / follow-up pricing
- Reception check-in, queue numbers, doctor "call next / skip / resume" flow
- Visits, diagnosis, prescriptions
- Invoices with partial payment, discounts, refunds and a cash ledger (serializable transactions and concurrency tokens)
- No-show handling with Hangfire background jobs
- Roles, dashboard and reports, Arabic / English localization
- Soft delete with restore, Repository and Unit of Work patterns
- Patient visit timeline, weekly doctor calendar, and invoice audit history
- Excel downloads and print-ready PDF views for reports and individual invoices

## Tech stack
C#, .NET, ASP.NET Core MVC, Entity Framework Core, SQL Server, Hangfire, Mapster, ASP.NET Core Identity

## Architecture
`Clinic.Web` -> `Clinic.Application` -> `Clinic.Domain` / `Clinic.Core` -> `Clinic.Infrastructure`

## Run locally

Requirements: .NET SDK (match the version in the `.csproj`), SQL Server (LocalDB or Docker).

```bash
git clone https://github.com/mohamedtamer74/Clinic.git
cd Clinic
# put your own values with user-secrets or environment variables, never in git:
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=ClinicDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet ef database update --project Clinic.Infrastructure --startup-project Clinic.Web
dotnet run --project Clinic.Web
```

In Development, set `DevelopmentSeed:AdminPassword` and `DevelopmentSeed:DoctorPassword` through user secrets for the optional administrator and demo data seeds.

### Version 3 clinic pilot

Point `ConnectionStrings:DefaultConnection` at a separate development database, apply the migrations, and supply the following user secrets for the demo logins.

| Login path | Username | Password secret |
| --- | --- | --- |
| `/clinic/al-shifa/login` | `Admin` | `Tenancy:DevelopmentSeed:AlShifaPassword` |
| `/clinic/al-noor/login` | `Admin` | `Tenancy:DevelopmentSeed:AlNoorPassword` |
| `/platform/login` | `PlatformAdmin` | `Tenancy:DevelopmentSeed:PlatformPassword` |

Set secrets on the `Clinic.Web` project with `dotnet user-secrets set --project Clinic.Web`. Each seeded password must satisfy the existing Identity password policy. Use different passwords if you want to verify that the same username signs in only at the intended clinic. Select the `tenant-pilot` launch profile in Visual Studio or run `dotnet run --project Clinic.Web --launch-profile tenant-pilot`. The profile enables `Tenancy:Enabled` and opens the platform sign-in page in Visual Studio. Clinic staff sign in from their own clinic links.

### Clinic onboarding

- Visitors compare published plans and submit an application at `/clinic-request`. A platform administrator can create monthly or annual plans from the dashboard and choose which ones to publish. Plan edits create a new version. Requests retain the published version the visitor selected. The platform administrator can review requests or create a clinic directly from `/platform/`.
- Creation generates a one-use owner activation link valid for 48 hours. The administrator shares it manually. The owner sets their password, then signs in at their clinic's link with `Admin` or their email address. Issuing a new link invalidates the previous one.
- To bootstrap a platform administrator without development seeds, configure `Tenancy:Enabled`, `Tenancy:PlatformAdmin:Username`, and `Tenancy:PlatformAdmin:Password` via your configuration provider after applying the migrations. Once the administrator exists, remove the two bootstrap credential settings. Plan comparison and request selection are available. Subscription billing and access enforcement are handled in a later workflow.
