# CoWorkingHub

A coworking space marketplace built with ASP.NET Core MVC. People find and book desks, meeting rooms and private offices by the hour. Venues manage their spaces, staff and check-ins from their own panel, and companies buy monthly packages so their employees can work from partner venues.

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?logo=bootstrap&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)

![Venues with map view](docs/screenshots/venues-map.png)

## Contents

- [Features](#features)
- [Screenshots](#screenshots)
- [Tech Stack](#tech-stack)
- [Diagrams](#diagrams)
- [Getting Started](#getting-started)
- [Sample Accounts](#sample-accounts)
- [Project Structure](#project-structure)

## Features

### For customers
- Search venues by city, district, date, space type and amenities, with a list and a Google Maps view
- Venue page with photos, opening hours, Wi-Fi details, amenities, reviews and day-by-day availability
- Hourly booking for desks and meeting rooms, monthly rental for private offices
- Saved payment cards, booking history and cancellation based on the venue's policy
- Ratings and reviews (1 to 5 stars) for finished bookings
- QR code check-in and check-out at the venue kiosk, with breaks

### For venues
- Venue application form, reviewed by the admin (approve, request changes or reject)
- Venue panel: dashboard, zones and spaces, prices, opening hours, photos and cancellation policy
- Go live / take offline flow with a setup checklist
- Staff invitations by email, with manager and staff roles
- Bookings, live check-ins, kiosk pairing and revenue reports with charts
- Company packages with several month options and discounts

### For companies
- Company panel to invite employees and manage members
- Monthly package subscriptions at partner venues (upgrade, scheduled downgrade, auto renewal)
- Company cards with a spending limit per member
- Reserved desks, meeting room hours and private offices included in the package
- Spending reports per member and per venue

### For the platform admin
- Admin panel: dashboard, venue applications, venues and companies
- Amenity management (25 seeded amenities, 50 icons to choose from)
- Commission rates, revenue reports, contact messages and review moderation

### Security and accounts
- Cookie authentication with rotating refresh tokens (theft detection, sign out of all devices)
- Email verification, password reset and email codes for sensitive actions (MailKit)
- Rate limiting on sign-in, register and email endpoints
- In-app notifications and booking reminders

## Screenshots

| Venue page | Venue panel |
|---|---|
| ![Venue page](docs/screenshots/venue-page.png) | ![Venue panel](docs/screenshots/venue-panel.png) |

**Kiosk check-in screen**

![Kiosk QR check-in](docs/screenshots/kiosk-qr.png)

## Tech Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core MVC (.NET 10), Razor views, SignalR (live kiosk screens) |
| Database | PostgreSQL 17, Entity Framework Core 10 (Npgsql), UUID primary keys |
| Frontend | Bootstrap 5.3, Bootstrap Icons, vanilla JavaScript |
| UI libraries | Chart.js, Swiper, Flatpickr, Tom Select, SweetAlert2 |
| Maps | Google Maps JavaScript API, Places API |
| Email | MailKit, smtp4dev (development), Brevo (production) |
| Other | QRCoder (kiosk QR codes), Docker Compose |

## Diagrams

### Database

The ER diagram below shows all tables and their relationships. Every table uses a UUID primary key.

![ER diagram](docs/diagrams/er-diagram.png)

### Use cases

The use case diagram shows what each role (customer, venue staff, company manager and admin) can do.

![Use case diagram](docs/diagrams/use-case-diagram.png)

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Visual Studio 2026 or the `dotnet` CLI
- A Google Maps API key (optional, maps are hidden without it)

### 1. Clone the repository

```bash
git clone https://github.com/gundogduenes/CoWorkingHub.git
cd CoWorkingHub
```

### 2. Create the `.env` file

```bash
cp .env.example .env
```

Set your own values:

```env
POSTGRES_USER=coworking
POSTGRES_PASSWORD=your-db-password
POSTGRES_DB=coworkinghub
ADMIN_PASSWORD=your-admin-password
GOOGLE_MAPS_API_KEY=
GOOGLE_MAPS_MAP_ID=
```

### 3a. Run everything with Docker

```bash
docker compose --profile app up --build
```

| Service | URL |
|---|---|
| Application | http://localhost:8080 |
| smtp4dev inbox | http://localhost:5000 |
| PostgreSQL | localhost:5434 |

### 3b. Or run the app from Visual Studio

Start only the database and the mail server:

```bash
docker compose up -d
```

Set the user secrets (same values as in `.env`):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=coworkinghub;Username=coworking;Password=your-db-password"
dotnet user-secrets set "Seed:Admin:Password" "your-admin-password"
dotnet user-secrets set "GoogleMaps:ApiKey" "your-google-maps-key"
dotnet user-secrets set "GoogleMaps:MapId" "your-map-id"
```

Open `CoWorkingHub.slnx` and run the project (or `dotnet run`).

### Database and seed data

You don't need to run migrations by hand. On startup the app:

1. Applies all pending EF Core migrations
2. Seeds the admin user, platform settings and amenities
3. Seeds sample data in the Development environment (28 venues in 9 cities, 6 companies, bookings, check-ins and reviews from the last 6 months)

To add a new migration:

```bash
dotnet ef migrations add MigrationName
```

All emails (verification, password reset, invitations) go to smtp4dev at http://localhost:5000.

## Sample Accounts

In the Development environment, every sample account uses the password `Test123!`.

| Role | Email |
|---|---|
| Admin | `admin@coworkinghub.com` (password from `ADMIN_PASSWORD` / user secrets) |
| Venue manager | `manager@ikuoffice.com` |
| Venue manager | `manager@zorluoffice.com` |
| Venue staff | `staff1@zorluoffice.com` |
| Company manager | `manager@novasoftware.com` |
| Company employee | `denizyildiz@novasoftware.com` |
| Customer | `mertkurt@user.com` |

Admins land in the Admin panel, venue staff in the Venue panel, company managers in the Company panel, and customers on the main site.

## Project Structure

```
CoWorkingHub/
├── Areas/
│   ├── Admin/          # Admin panel
│   ├── Company/        # Company panel
│   └── Venue/          # Venue panel
├── Controllers/        # Customer site, account and kiosk
├── Data/               # DbContext, configurations and seeders
├── Hubs/               # SignalR hub for kiosk screens
├── Middleware/         # Refresh token middleware
├── Migrations/         # EF Core migrations
├── Models/             # Entities and enums
├── Services/           # Business logic
├── ViewModels/         # View models
├── Views/              # Razor views
├── wwwroot/            # CSS, JavaScript, libraries and images
├── Dockerfile
└── docker-compose.yml
```

## Author

**Enes Gündoğdu** · [GitHub](https://github.com/gundogduenes)
