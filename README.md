# Smart Clinic

A clinic appointment booking system built with ASP.NET Core MVC (.NET 10). Patients find a doctor by specialty, pick a day and a time slot, and book. Doctors manage their schedules and appointments, staff members work with granular permissions, and an admin oversees the whole system. Notifications arrive in real time, and the site works in English and Arabic (with full RTL support).

**Live demo:** https://smartclinic-eg.runasp.net

The demo runs on a free host, so the first request after a period of inactivity may take a second or two to wake up.

## Screenshots

| Home with the 3D specialty picker | Doctors |
| --- | --- |
| ![Home](docs/screenshots/shot-home.png) | ![Doctors](docs/screenshots/shot-doctors.png) |

| Booking | Doctor dashboard |
| --- | --- |
| ![Booking](docs/screenshots/shot-booking.png) | ![Doctor dashboard](docs/screenshots/shot-doctor-dashboard.png) |

| Admin dashboard |
| --- |
| ![Admin dashboard](docs/screenshots/shot-admin-dashboard.png) |

## Features

- Patients browse doctors by specialty and book an appointment with a day strip and time slot picker
- Home page with a 3D human body to choose a specialty
- Doctor dashboard with live statistics and a chart of the last 7 days
- Doctors manage clinics, working schedules, appointments and their own profile photo
- Reviews after completed appointments, with an automatic average rating
- Complaints sent by patients and answered by staff
- Real-time notifications with SignalR
- Staff accounts with granular permissions (manage doctors, review requests, view reviews, respond to complaints, manage appointments, view reports)
- Admin dashboard, doctor approval requests and a reports page
- Activate or deactivate doctors without deleting their data
- English and Arabic with RTL layout
- Dark and light theme
- Times are stored in UTC and shown in Cairo time

## Tech stack

- ASP.NET Core MVC on .NET 10
- Entity Framework Core with SQL Server
- ASP.NET Core Identity (roles and permission claims)
- SignalR
- Chart.js, Three.js, Bootstrap and Bootstrap Icons
- Playwright (end-to-end tests) and xUnit (unit and integration tests)

## Demo accounts

All demo data is fictional. The password for every demo account below is `Demo@12345`.

| Role | Email |
| --- | --- |
| Doctor | dr.omar@demo.smartclinic.com (also dr.mona, dr.laila, dr.karim, dr.nour, dr.hany) |
| Patient | patient.salma@demo.smartclinic.com (also patient.youssef, patient.hoda) |
| Staff | staff@demo.smartclinic.com |

The admin account is not published. It is shown only in the screenshots above.

The doctor photos are AI-generated fictional faces and do not show real people.

## Running locally

Requirements: .NET 10 SDK and SQL Server (LocalDB works).

The database is migrated and seeded automatically when the app starts. The admin password and the optional demo data are controlled by configuration values:

- `Seed__AdminPassword` sets the password of the admin account when it is created
- `Seed__DemoData=true` adds the fictional demo doctors, patients and appointments

```
cd SmartClinic.Web
dotnet run
```

## Running the tests

Unit and integration tests (xUnit):

```
cd SmartClinic.Tests
dotnet test
```

The Playwright end-to-end tests in `e2e-tests` are meant for a local copy of the site only. They use local development accounts and target `https://localhost:7270`, so they do not run against the live demo.

## Credits

- 3D model: "Human Body Base Mesh Male" by ferrumiron6 on Sketchfab, licensed under CC BY.