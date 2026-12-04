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
