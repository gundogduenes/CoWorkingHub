using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Payments;
using CoWorkingHub.Services.Subscriptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Data;

// Sample venues, companies, bookings and check-ins of the last 6 months. Runs once, only in Development.
public static class SampleDataSeeder
{
    private const string Password = "Test123!";
    private const int HistoryDays = 180;
    private const int FutureDays = 30;

    private static Random random = new(2026);
    private static DateTime now;
    private static DateOnly today;
    private static string uploadsRoot = string.Empty;
    private static string photoFolder = string.Empty;
    private static string passwordHash = string.Empty;
    private static decimal bookingRate;
    private static decimal subscriptionRate;
    private static readonly Dictionary<string, int> photoCounters = new();
    private static User? admin;
    private static Dictionary<string, Amenity> amenitiesByName = new();

    // Venue details used while the bookings are generated
    private static readonly Dictionary<Guid, string> venueSlugs = new();
    private static readonly Dictionary<Guid, int> venuePopularity = new();
    private static readonly Dictionary<Guid, List<User>> venueTeams = new();
    private static readonly Dictionary<Guid, KioskDevice> venueKiosks = new();
    private static readonly Dictionary<Guid, DateOnly> venueLastDays = new();

    // Customers, their home city and their cards
    private static readonly List<User> customers = new();
    private static readonly Dictionary<Guid, string> homeCities = new();
    private static readonly Dictionary<Guid, PaymentMethod> personalCards = new();
    private static readonly Dictionary<Guid, CompanyMembership> memberships = new();
    private static readonly Dictionary<Guid, Company> companiesById = new();
    private static readonly Dictionary<Guid, PaymentMethod> companyCards = new();

    // Subscriptions, the last day they were in use, and the desks and offices they hold
    private static readonly List<Subscription> subscriptions = new();
    private static readonly Dictionary<Guid, DateOnly> subscriptionLastDays = new();
    private static readonly List<(Guid SpaceId, Guid CompanyId, DateOnly Start, DateOnly End)> reservations = new();

    // Times that are already taken, so the generated bookings never overlap
    private static readonly Dictionary<Guid, List<(DateTime Start, DateTime End)>> spaceTimes = new();
    private static readonly Dictionary<Guid, List<(DateTime Start, DateTime End)>> userTimes = new();
    // Package hours used per subscription month, and company money spent per member and month
    private static readonly Dictionary<string, int> usedPackageHours = new();
    private static readonly Dictionary<string, decimal> memberSpending = new();

    // Payments and desk allocations kept by id, so they can be changed later
    private static readonly Dictionary<Guid, Payment> bookingPayments = new();
    private static readonly Dictionary<Guid, Payment> subscriptionPayments = new();
    private static readonly Dictionary<Guid, List<DeskAllocation>> subscriptionAllocations = new();

    private static readonly List<Booking> bookings = new();
    private static readonly List<Booking> checkedInBookings = new();
    private static readonly List<Booking> movedBookings = new();

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var environment = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(SampleDataSeeder));

        if (!environment.IsDevelopment())
        {
            return;
        }

        if (await db.Users.AnyAsync(u => u.Email == "manager@ikuoffice.com"))
        {
            return;
        }

        ClearLists();
        random = new Random(2026);
        now = DateTime.UtcNow;
        today = TurkeyTime.Today;
        uploadsRoot = Path.Combine(environment.WebRootPath, "uploads");
        photoFolder = Path.Combine(environment.ContentRootPath, "Data", "SeedPhotos");
        admin = await db.Users.FirstOrDefaultAsync(u => u.IsSystemAdmin);
        amenitiesByName = await db.Amenities.ToDictionaryAsync(a => a.Name);

        var settings = await db.PlatformSettings.FirstAsync();
        bookingRate = settings.BookingCommissionRate;
        subscriptionRate = settings.SubscriptionCommissionRate;

        // All sample users share the same password, so it is hashed once
        passwordHash = passwordHasher.HashPassword(new User(), Password);

        logger.LogInformation("Creating sample data, this takes a minute...");

        var venues = CreateVenues(db);
        CreateCustomers(db);
        var companies = CreateCompanies(db);
        CreateSubscriptions(db, venues, companies);
        CreateRentals(db, venues, companies);
        CreateNowBookings(db, venues);
        GenerateBookings(db, venues);
        CreateSubscriptionCheckIns(db, venues);
        CreateReviews(db);
        CreateNotifications(db, venues);
        CreateApplications(db, venues);
        CreateInvitations(db, venues, companies);
        CreateContactMessages(db);

        await db.SaveChangesAsync();
        logger.LogInformation("Sample data created: {Venues} venues, {Bookings} bookings. Password: {Password}",
            venues.Count, bookings.Count, Password);
    }

    private static void ClearLists()
    {
        photoCounters.Clear();
        bookingPayments.Clear();
        subscriptionPayments.Clear();
        subscriptionAllocations.Clear();
        venueSlugs.Clear();
        venuePopularity.Clear();
        venueTeams.Clear();
        venueKiosks.Clear();
        venueLastDays.Clear();
        customers.Clear();
        homeCities.Clear();
        personalCards.Clear();
        memberships.Clear();
        companiesById.Clear();
        companyCards.Clear();
        subscriptions.Clear();
        subscriptionLastDays.Clear();
        reservations.Clear();
        spaceTimes.Clear();
        userTimes.Clear();
        usedPackageHours.Clear();
        memberSpending.Clear();
        bookings.Clear();
        checkedInBookings.Clear();
        movedBookings.Clear();
    }

    // ---------- Venues ----------

    private static List<Venue> CreateVenues(AppDbContext db)
    {
        var venues = new List<Venue>();

        // İstanbul
        var iku = AddVenue(venues, "ikuoffice", "İKÜ Office", "İstanbul", "Bakırköy", "Ataköy 7-8-9-10. Kısım Mah. E-5 Karayolu Üzeri No:3",
            40.9917, 28.8336, "0212 498 41 00", 3, 210,
            "A busy study and work space next to the university campus. Long tables for students, quiet desks for freelancers and small rooms for group work.");
        iku.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Printer", "Monitors", "Whiteboard", "Power Outlets", "Air Conditioning", "Heating", "Phone Booths", "Lockers", "Accessible", "Bike Parking", "Reception");
        SetDetails(iku, "IKU-Office", 1000, "iku2026", 24, 50);
        AddWorkingHours(iku, 8, 22, 9, 18, null, null);
        var ikuLibrary = AddZone(iku, "Library Floor");
        AddDesks(iku, ikuLibrary, 101, 12, 150);
        var ikuGarden = AddZone(iku, "Garden Floor");
        AddDesks(iku, ikuGarden, 201, 8, 120);
        AddMeetingRoom(iku, ikuGarden, "Atatürk Meeting Room", 8, 550, 4);
        AddMeetingRoom(iku, ikuGarden, "Study Room", 4, 250, 3);
        var ikuExecutive = AddZone(iku, "Executive Corner");
        AddOffice(iku, ikuExecutive, "Private Office 1", 4, 25000);
        AddOffice(iku, ikuExecutive, "Private Office 2", 2, 18000);
        var ikuSilentStudy = AddZone(iku, "Silent Study");
        AddDesks(iku, ikuSilentStudy, 301, 6, 180);
        AddPackage(iku, "Solo Desk", "One reserved desk on the library floor.", "#2563eb", 1, 0, 0, (1, 9000), (3, 25500), (6, 48600));
        AddPackage(iku, "Team Desk", "Four reserved desks in one zone and monthly meeting room hours.", "#0f766e", 4, 10, 0, (1, 39500), (3, 112050));
        AddPackage(iku, "Office Suite", "A private office, two reserved desks and meeting room hours.", "#7c3aed", 2, 8, 1, (3, 123000), (6, 233100), (12, 439800));
        AddPackage(iku, "Summer Pass", "One reserved desk during the summer break.", "#f59e0b", 1, 0, 0, (1, 9000)).IsActive = false;
        AddTeam(db, iku, "manager@ikuoffice.com", "Merve", "Gün", VenueStaffRole.Manager);
        AddTeam(db, iku, "2300009405@ikuoffice.com", "Enes", "Gündoğdu", VenueStaffRole.Staff);
        AddTeam(db, iku, "2300005683@ikuoffice.com", "Emirhan", "Tüysüz", VenueStaffRole.Staff);
        AddTeam(db, iku, "2200005108@ikuoffice.com", "Muhammed Taha", "Faruk", VenueStaffRole.Staff);
        AddTeam(db, iku, "2500007022@ikuoffice.com", "Burak", "Özdemir", VenueStaffRole.Staff);

        var zorlu = AddVenue(venues, "zorluoffice", "Zorlu Center Office", "İstanbul", "Beşiktaş", "Levazım Mah. Koru Sok. No:2 Zorlu Center",
            41.0675, 29.0170, "0212 924 10 20", 3, 205,
            "Premium offices inside Zorlu Center with a Bosphorus view. Executive floors, a large board room and direct access to the metro.");
        zorlu.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Snacks & Drinks", "Printer", "Monitors", "Projector", "Video Conferencing", "Phone Booths", "Power Outlets", "Air Conditioning", "Heating", "Parking", "EV Charging", "Lockers", "Accessible", "Reception", "Security", "Mail Handling", "Event Space", "Outdoor Terrace");
        SetDetails(zorlu, "Zorlu-Business", 1000, "zorlu2026", 48, 25);
        AddWorkingHours(zorlu, 7, 23, 7, 23, 7, 23);
        var zorluAtrium = AddZone(zorlu, "Atrium");
        AddDesks(zorlu, zorluAtrium, 101, 10, 300);
        var zorluTerrace = AddZone(zorlu, "Terrace Floor");
        AddDesks(zorlu, zorluTerrace, 201, 8, 350);
        AddMeetingRoom(zorlu, zorluTerrace, "Bosphorus Room", 12, 1450, 6);
        AddMeetingRoom(zorlu, zorluTerrace, "Skyline Room", 6, 850, 4).Access = CustomerAccess.CorporateOnly;
        var zorluExecutive = AddZone(zorlu, "Executive Floor");
        AddDesks(zorlu, zorluExecutive, 301, 6, 400);
        AddMeetingRoom(zorlu, zorluExecutive, "Board Room", 18, 2100, null);
        AddOffice(zorlu, zorluExecutive, "Executive Office 1", 4, 54000);
        AddOffice(zorlu, zorluExecutive, "Executive Office 2", 6, 66000);
        AddOffice(zorlu, zorluExecutive, "Executive Office 3", 3, 45000);
        var zorluWindowLounge = AddZone(zorlu, "Window Lounge");
        AddDesks(zorlu, zorluWindowLounge, 401, 6, 330);
        AddPackage(zorlu, "Team", "Four reserved desks and ten meeting room hours every month.", "#0f766e", 4, 10, 0, (3, 161550), (6, 306000));
        AddPackage(zorlu, "Scale", "Six reserved desks, an executive office and twenty meeting room hours.", "#b45309", 6, 20, 1, (6, 744900), (12, 1407600));
        AddPackage(zorlu, "Meeting Pass", "Meeting room hours for teams that work remotely.", "#7c3aed", 0, 15, 0, (1, 13000), (3, 37050));
        AddTeam(db, zorlu, "manager@zorluoffice.com", "Kaan", "Erdem", VenueStaffRole.Manager);
        AddTeam(db, zorlu, "staff1@zorluoffice.com", "Selin", "Aydın", VenueStaffRole.Staff);
        AddTeam(db, zorlu, "staff2@zorluoffice.com", "Oğuz", "Aksoy", VenueStaffRole.Staff);

        var moda = AddVenue(venues, "modaoffice", "Moda Office", "İstanbul", "Kadıköy", "Caferağa Mah. Moda Cad. No:42",
            40.9869, 29.0262, "0216 345 12 40", 2, 200,
            "A bright space a few steps from the Moda seaside. Quiet desks, fast internet and a small garden for breaks.");
        moda.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Printer", "Power Outlets", "Air Conditioning", "Bike Parking", "Outdoor Terrace");
        SetDetails(moda, "ModaOffice", 100, "moda2026", 24, 50);
        AddWorkingHours(moda, 8, 20, 10, 18, null, null);
        var modaGround = AddZone(moda, "Ground Floor");
        AddDesks(moda, modaGround, 101, 10, 150);
        AddMeetingRoom(moda, modaGround, "Galata Meeting Room", 8, 550, 4);
        var modaQuiet = AddZone(moda, "Quiet Zone");
        AddDesks(moda, modaQuiet, 201, 6, 190);
        foreach (var desk in modaQuiet.Spaces)
        {
            desk.MinBookingHours = 2;
        }
        AddOffice(moda, modaQuiet, "Private Office", 4, 25000);
        var modaWindowSide = AddZone(moda, "Window Side");
        AddDesks(moda, modaWindowSide, 301, 4, 160);
        SetMaintenance(moda, "Desk 105", "The chair is being replaced.");
        AddPackage(moda, "Solo Desk", "One reserved desk for a month.", "#2563eb", 1, 0, 0, (1, 9000), (3, 25500));
        AddPackage(moda, "Team Desk", "Three reserved desks in one zone with meeting room hours.", "#0f766e", 3, 10, 0, (1, 30500), (3, 86550), (6, 163500));
        AddTeam(db, moda, "manager@modaoffice.com", "Ahmet", "Yılmaz", VenueStaffRole.Manager);
        AddTeam(db, moda, "staff1@modaoffice.com", "Burak", "Koç", VenueStaffRole.Staff);

        var levent = AddVenue(venues, "leventoffice", "Levent Office", "İstanbul", "Beşiktaş", "Levent Mah. Büyükdere Cad. No:185",
            41.0786, 29.0107, "0212 280 55 10", 3, 200,
            "A business lounge in the heart of Levent, close to the metro. Meeting rooms with screens and private offices for small teams.");
        levent.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Snacks & Drinks", "Printer", "Monitors", "Projector", "Video Conferencing", "Phone Booths", "Power Outlets", "Air Conditioning", "Heating", "Parking", "Lockers", "Reception", "Security", "Mail Handling");
        SetDetails(levent, "LeventOffice", 1000, "levent2026", 48, 25);
        AddWorkingHours(levent, 7, 22, 7, 22, 7, 22);
        var leventMain = AddZone(levent, "Main Floor");
        AddDesks(levent, leventMain, 101, 8, 240);
        AddMeetingRoom(levent, leventMain, "Bosphorus Meeting Room", 10, 900, 6);
        AddMeetingRoom(levent, leventMain, "Galata Meeting Room", 4, 500, null);
        var leventExecutive = AddZone(levent, "Executive Floor");
        AddMeetingRoom(levent, leventExecutive, "Board Room", 16, 1450, null).Access = CustomerAccess.CorporateOnly;
        AddOffice(levent, leventExecutive, "Executive Office A", 3, 36000);
        AddOffice(levent, leventExecutive, "Executive Office B", 6, 45000);
        var leventQuietZone = AddZone(levent, "Quiet Zone");
        AddDesks(levent, leventQuietZone, 201, 6, 290);
        var leventFocusPods = AddZone(levent, "Focus Pods");
        AddDesks(levent, leventFocusPods, 301, 4, 310);
        AddPackage(levent, "Meeting Plus", "A private office and monthly meeting room hours for teams without desks.", "#7c3aed", 0, 20, 1, (3, 123000), (6, 233400));
        AddPackage(levent, "Meeting Basic", "Ten meeting room hours every month.", "#0891b2", 0, 10, 0, (3, 15450));
        AddPackage(levent, "Executive", "Four reserved desks, a private office and plenty of meeting room hours.", "#b45309", 4, 30, 1, (6, 521400), (12, 985200));
        AddTeam(db, levent, "manager@leventoffice.com", "Elif", "Kaya", VenueStaffRole.Manager);
        AddTeam(db, levent, "staff1@leventoffice.com", "Mehmet", "Er", VenueStaffRole.Staff);
        AddTeam(db, levent, "staff2@leventoffice.com", "Sena", "Uçar", VenueStaffRole.Staff);

        var karakoy = AddVenue(venues, "karakoyoffice", "Karaköy Office", "İstanbul", "Beyoğlu", "Kemankeş Karamustafa Paşa Mah. Kemankeş Cad. No:31",
            41.0225, 28.9770, "0212 252 70 31", 2, 195,
            "A loft in an old Karaköy building with high ceilings and brick walls. Popular with designers and small creative studios.");
        karakoy.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Snacks & Drinks", "Power Outlets", "Air Conditioning", "Whiteboard", "Event Space", "Game Room");
        SetDetails(karakoy, "Karakoy-Loft", 100, "karakoy2026", 24, 0);
        AddWorkingHours(karakoy, 9, 21, 10, 20, 10, 20);
        var karakoyLoft = AddZone(karakoy, "Loft");
        AddDesks(karakoy, karakoyLoft, 101, 14, 180);
        AddMeetingRoom(karakoy, karakoyLoft, "Port Room", 6, 450, 3);
        var karakoyMezzanine = AddZone(karakoy, "Mezzanine");
        AddDesks(karakoy, karakoyMezzanine, 201, 6, 200);
        var karakoyCommonArea = AddZone(karakoy, "Common Area");
        AddDesks(karakoy, karakoyCommonArea, 301, 8, 150);
        AddPackage(karakoy, "Creative Desk", "Two reserved desks in the loft.", "#db2777", 2, 0, 0, (1, 18000), (3, 51450));
        AddPackage(karakoy, "Loft Team", "Four reserved desks in the loft and meeting room hours.", "#0f766e", 4, 8, 0, (1, 38000), (3, 109050), (6, 206100));
        AddTeam(db, karakoy, "manager@karakoyoffice.com", "Can", "Şahin", VenueStaffRole.Manager);
        AddTeam(db, karakoy, "staff1@karakoyoffice.com", "Derya", "Koral", VenueStaffRole.Staff);

        var maslak = AddVenue(venues, "maslakoffice", "Maslak Office", "İstanbul", "Sarıyer", "Maslak Mah. Büyükdere Cad. No:255",
            41.1086, 29.0200, "0212 346 25 50", 3, 200,
            "Open day and night between the Maslak towers. Two floors of desks, sprint rooms for software teams and an office for startups.");
        maslak.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Snacks & Drinks", "Monitors", "Video Conferencing", "Phone Booths", "Power Outlets", "Air Conditioning", "Parking", "EV Charging", "Lockers", "24/7 Access", "Security", "Game Room");
        SetDetails(maslak, "Maslak-24", 1000, "maslak2026", 12, 0);
        AddWorkingHours(maslak, 0, 24, 0, 24, 0, 24);
        var maslakTower1 = AddZone(maslak, "Tower 1");
        AddDesks(maslak, maslakTower1, 101, 12, 220);
        var maslakTower2 = AddZone(maslak, "Tower 2");
        AddDesks(maslak, maslakTower2, 201, 10, 220);
        AddMeetingRoom(maslak, maslakTower2, "Sprint Room", 8, 650, null);
        AddMeetingRoom(maslak, maslakTower2, "Focus Room", 4, 350, 2);
        AddOffice(maslak, maslakTower2, "Office 21", 5, 42000);
        var maslakNightLounge = AddZone(maslak, "Night Lounge");
        AddDesks(maslak, maslakNightLounge, 301, 6, 200);
        AddPackage(maslak, "Night & Day", "Two reserved desks you can use at any hour.", "#0891b2", 2, 5, 0, (1, 26000), (3, 73950));
        AddPackage(maslak, "Startup", "Five desks, an office and meeting room hours for growing teams.", "#dc2626", 5, 15, 1, (3, 295500), (6, 559500), (12, 1057200));
        AddTeam(db, maslak, "manager@maslakoffice.com", "Tolga", "Demirtaş", VenueStaffRole.Manager);
        AddTeam(db, maslak, "staff1@maslakoffice.com", "İlker", "Sönmez", VenueStaffRole.Staff);
        AddTeam(db, maslak, "staff2@maslakoffice.com", "Aslı", "Bal", VenueStaffRole.Staff);

        var atasehir = AddVenue(venues, "atasehiroffice", "Ataşehir Office", "İstanbul", "Ataşehir", "Barbaros Mah. Begonya Sok. No:3",
            40.9923, 29.1244, "0216 688 44 03", 2, 190,
            "A calm floor in the Ataşehir finance district. Good for accountants, consultants and anyone who needs a quiet private office.");
        atasehir.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Printer", "Monitors", "Video Conferencing", "Power Outlets", "Air Conditioning", "Parking", "Accessible", "Reception", "Mail Handling");
        SetDetails(atasehir, "Atasehir-Work", 100, "atasehir2026", 24, 50);
        AddWorkingHours(atasehir, 8, 20, 9, 17, null, null);
        var atasehirFloor = AddZone(atasehir, "Finance Floor");
        AddDesks(atasehir, atasehirFloor, 101, 10, 190);
        AddMeetingRoom(atasehir, atasehirFloor, "Atlas Room", 10, 750, 5);
        AddOffice(atasehir, atasehirFloor, "Private Office A", 4, 31000);
        AddOffice(atasehir, atasehirFloor, "Private Office B", 2, 22500);
        var atasehirQuietZone = AddZone(atasehir, "Quiet Zone");
        AddDesks(atasehir, atasehirQuietZone, 201, 6, 230);
        var atasehirWindowSide = AddZone(atasehir, "Window Side");
        AddDesks(atasehir, atasehirWindowSide, 301, 4, 210);
        AddPackage(atasehir, "Flex", "One reserved desk and a few meeting room hours.", "#16a34a", 1, 4, 0, (1, 11000), (6, 58500));
        AddPackage(atasehir, "Office Team", "A private office, two reserved desks and meeting room hours.", "#7c3aed", 2, 6, 1, (3, 138450), (6, 262500), (12, 495600));
        AddTeam(db, atasehir, "manager@atasehiroffice.com", "Gökhan", "Er", VenueStaffRole.Manager);
        AddTeam(db, atasehir, "staff1@atasehiroffice.com", "Nur", "Ateş", VenueStaffRole.Staff);

        // Ankara
        var kizilay = AddVenue(venues, "kizilayoffice", "Kızılay Office", "Ankara", "Çankaya", "Kızılay Mah. Atatürk Bulvarı No:121",
            39.9208, 32.8541, "0312 417 21 30", 3, 200,
            "Right in the middle of Kızılay and open day and night. Shared desks on three floors, a meeting room and cafes around the building.");
        kizilay.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Power Outlets", "Heating", "Lockers", "24/7 Access", "Security");
        SetDetails(kizilay, "Kizilay-24", 100, "ankara2026", 12, 0);
        AddWorkingHours(kizilay, 0, 24, 0, 24, 0, 24);
        var kizilayFirst = AddZone(kizilay, "First Floor");
        AddDesks(kizilay, kizilayFirst, 101, 8, 100);
        var kizilaySecond = AddZone(kizilay, "Second Floor");
        AddDesks(kizilay, kizilaySecond, 201, 8, 100);
        AddMeetingRoom(kizilay, kizilaySecond, "Ankara Meeting Room", 6, 350, null);
        AddOffice(kizilay, kizilaySecond, "Private Office", 3, 19000);
        var kizilayTerrace = AddZone(kizilay, "Terrace");
        AddDesks(kizilay, kizilayTerrace, 301, 4, 120);
        var kizilayQuietRoom = AddZone(kizilay, "Quiet Room");
        AddDesks(kizilay, kizilayQuietRoom, 401, 4, 120);
        SetMaintenance(kizilay, "Desk 103", "The desk lamp is broken.");
        AddPackage(kizilay, "Night Owl", "Two reserved desks, open day and night.", "#0891b2", 2, 5, 0, (1, 15000), (3, 43050));
        AddPackage(kizilay, "Meeting Pack", "Ten meeting room hours every month, no desks.", "#7c3aed", 0, 10, 0, (1, 2000), (3, 6000));
        AddTeam(db, kizilay, "manager@kizilayoffice.com", "Hande", "Yurt", VenueStaffRole.Manager);
        AddTeam(db, kizilay, "staff1@kizilayoffice.com", "Kadir", "Öz", VenueStaffRole.Staff);
        AddTeam(db, kizilay, "staff2@kizilayoffice.com", "Ece", "Sevim", VenueStaffRole.Staff);

        var bilkent = AddVenue(venues, "bilkentoffice", "Bilkent Office", "Ankara", "Çankaya", "Üniversiteler Mah. 1606. Cad. No:4 Cyberpark",
            39.8710, 32.7610, "0312 265 06 04", 2, 195,
            "Inside the Cyberpark technology campus. Lab rooms for demos, a large presentation room and desks for R&D teams.");
        bilkent.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Printer", "Monitors", "Projector", "Whiteboard", "Video Conferencing", "Power Outlets", "Air Conditioning", "Parking", "Bike Parking");
        SetDetails(bilkent, "Cyberpark-Guest", 1000, "bilkent2026", 24, 50);
        AddWorkingHours(bilkent, 8, 20, null, null, null, null);
        var bilkentPark = AddZone(bilkent, "Cyberpark");
        AddDesks(bilkent, bilkentPark, 101, 12, 110);
        AddMeetingRoom(bilkent, bilkentPark, "Lab Room", 8, 400, null);
        AddMeetingRoom(bilkent, bilkentPark, "Demo Room", 14, 750, 4);
        var bilkentOpenLab = AddZone(bilkent, "Open Lab");
        AddDesks(bilkent, bilkentOpenLab, 201, 8, 90);
        var bilkentQuietZone = AddZone(bilkent, "Quiet Zone");
        AddDesks(bilkent, bilkentQuietZone, 301, 4, 130);
        AddPackage(bilkent, "R&D Team", "Four reserved desks and meeting room hours for product teams.", "#4f46e5", 4, 12, 0, (3, 88050), (6, 167100));
        AddPackage(bilkent, "Solo Desk", "One reserved desk in the Cyberpark.", "#2563eb", 1, 0, 0, (1, 7000), (3, 19950));
        AddTeam(db, bilkent, "manager@bilkentoffice.com", "Serdar", "Ilgın", VenueStaffRole.Manager);
        AddTeam(db, bilkent, "staff1@bilkentoffice.com", "Pınar", "Tok", VenueStaffRole.Staff);

        var ostim = AddVenue(venues, "ostimoffice", "Ostim Office", "Ankara", "Yenimahalle", "Ostim OSB Mah. 100. Yıl Bulvarı No:55",
            39.9700, 32.7450, "0312 385 10 55", 1, 190,
            "A practical office in the Ostim industrial zone. Big workshop room, simple desks and small offices for logistics and trade companies.");
        ostim.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Printer", "Power Outlets", "Heating", "Parking");
        SetDetails(ostim, "Ostim-Office", 50, "ostim2026", 24, 25);
        AddWorkingHours(ostim, 8, 18, 9, 14, null, null);
        var ostimHall = AddZone(ostim, "Main Hall");
        AddDesks(ostim, ostimHall, 101, 8, 80);
        AddMeetingRoom(ostim, ostimHall, "Workshop Room", 10, 300, null);
        AddOffice(ostim, ostimHall, "Office 1", 4, 15000);
        AddOffice(ostim, ostimHall, "Office 2", 3, 14000);
        var ostimWindowSide = AddZone(ostim, "Window Side");
        AddDesks(ostim, ostimWindowSide, 201, 4, 90);
        AddPackage(ostim, "Logistics Team", "Three reserved desks and a few meeting room hours.", "#ea580c", 3, 6, 0, (1, 22000), (3, 63000));
        AddPackage(ostim, "Office Plus", "A private office, one reserved desk and meeting room hours.", "#7c3aed", 1, 4, 1, (1, 21000), (3, 60450), (6, 114600));
        AddTeam(db, ostim, "manager@ostimoffice.com", "Recep", "Gür", VenueStaffRole.Manager);

        // İzmir
        var alsancak = AddVenue(venues, "alsancakoffice", "Alsancak Office", "İzmir", "Konak", "Alsancak Mah. Kıbrıs Şehitleri Cad. No:88",
            38.4370, 27.1440, "0232 464 18 20", 3, 205,
            "Coworking near the Kordon with a sea view floor and a green courtyard. A relaxed place for freelancers and small studios.");
        alsancak.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Snacks & Drinks", "Phone Booths", "Power Outlets", "Air Conditioning", "Outdoor Terrace", "Event Space");
        SetDetails(alsancak, "Alsancak-Guest", 100, "izmir2026", 24, 50);
        AddWorkingHours(alsancak, 9, 21, 10, 18, 10, 18);
        var alsancakSea = AddZone(alsancak, "Sea View");
        AddDesks(alsancak, alsancakSea, 101, 12, 120);
        AddMeetingRoom(alsancak, alsancakSea, "Kordon Room", 8, 450, 4);
        var alsancakCourtyard = AddZone(alsancak, "Courtyard");
        AddDesks(alsancak, alsancakCourtyard, 201, 6, 100);
        AddOffice(alsancak, alsancakCourtyard, "Studio Office", 4, 21000);
        var alsancakCommonArea = AddZone(alsancak, "Common Area");
        AddDesks(alsancak, alsancakCommonArea, 301, 6, 100);
        AddPackage(alsancak, "Creative Desk", "Three reserved desks and meeting room hours.", "#db2777", 3, 6, 0, (3, 64500), (6, 122100));
        AddPackage(alsancak, "Freelancer", "One reserved desk with a sea view.", "#16a34a", 1, 0, 0, (1, 7000));
        AddTeam(db, alsancak, "manager@alsancakoffice.com", "Deniz", "Akar", VenueStaffRole.Manager);
        AddTeam(db, alsancak, "staff1@alsancakoffice.com", "Mert", "Ural", VenueStaffRole.Staff);
        AddTeam(db, alsancak, "staff2@alsancakoffice.com", "Gül", "Tan", VenueStaffRole.Staff);

        var bostanli = AddVenue(venues, "bostanlioffice", "Bostanlı Office", "İzmir", "Karşıyaka", "Bostanlı Mah. Cemal Gürsel Cad. No:410",
            38.4570, 27.0960, "0232 336 41 00", 2, 195,
            "On the Bostanlı seaside, close to the ferry pier. Bright desks, a small meeting room and an office for local teams.");
        bostanli.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Power Outlets", "Air Conditioning", "Bike Parking", "Outdoor Terrace");
        SetDetails(bostanli, "Bostanli-Office", 100, "bostanli2026", 24, 50);
        AddWorkingHours(bostanli, 8, 20, 10, 16, null, null);
        var bostanliBay = AddZone(bostanli, "Bay Floor");
        AddDesks(bostanli, bostanliBay, 101, 10, 110);
        AddMeetingRoom(bostanli, bostanliBay, "Pier Room", 6, 350, null);
        AddOffice(bostanli, bostanliBay, "Office 1", 4, 17500);
        var bostanliQuietZone = AddZone(bostanli, "Quiet Zone");
        AddDesks(bostanli, bostanliQuietZone, 201, 4, 130);
        var bostanliGarden = AddZone(bostanli, "Garden");
        AddDesks(bostanli, bostanliGarden, 301, 4, 120);
        AddPackage(bostanli, "Starter", "Two reserved desks and a few meeting room hours.", "#16a34a", 2, 4, 0, (3, 42450));
        AddPackage(bostanli, "Growth", "Four reserved desks and more meeting room hours.", "#0f766e", 4, 12, 0, (3, 87000), (6, 165000));
        AddTeam(db, bostanli, "manager@bostanlioffice.com", "Levent", "Koca", VenueStaffRole.Manager);
        AddTeam(db, bostanli, "staff1@bostanlioffice.com", "Banu", "Er", VenueStaffRole.Staff);

        var bornova = AddVenue(venues, "bornovaoffice", "Bornova Office", "İzmir", "Bornova", "Kazımdirik Mah. 372. Sok. No:12",
            38.4600, 27.2150, "0232 343 72 12", 1, 190,
            "A low-cost study space near the Bornova campuses. Long opening hours and one meeting room for project groups.");
        bornova.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Whiteboard", "Power Outlets", "Lockers", "Bike Parking", "Game Room");
        SetDetails(bornova, "Bornova-Study", 50, "bornova2026", 12, 0);
        AddWorkingHours(bornova, 8, 22, 10, 18, 10, 18);
        var bornovaCampus = AddZone(bornova, "Campus");
        AddDesks(bornova, bornovaCampus, 101, 10, 90);
        AddMeetingRoom(bornova, bornovaCampus, "Ege Room", 6, 300, null);
        var bornovaSilentStudy = AddZone(bornova, "Silent Study");
        AddDesks(bornova, bornovaSilentStudy, 201, 6, 110);
        var bornovaGroupTables = AddZone(bornova, "Group Tables");
        AddDesks(bornova, bornovaGroupTables, 301, 6, 80);
        AddPackage(bornova, "Student", "One reserved desk for students.", "#2563eb", 1, 0, 0, (1, 7000), (3, 19950));
        AddPackage(bornova, "Group Study", "Three reserved desks and meeting room hours for project groups.", "#0f766e", 3, 6, 0, (1, 22000), (3, 63000));
        AddTeam(db, bornova, "manager@bornovaoffice.com", "Taner", "Bilgin", VenueStaffRole.Manager);

        // Ordu
        var altinordu = AddVenue(venues, "altinorduoffice", "Altınordu Office", "Ordu", "Altınordu", "Akyazı Mah. Atatürk Bulvarı No:140",
            40.9830, 37.8900, "0452 225 14 40", 1, 190,
            "A seaside office in the Ordu city center with a view of Boztepe. Quiet desks and a meeting room for local businesses.");
        altinordu.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Printer", "Power Outlets", "Air Conditioning", "Heating");
        SetDetails(altinordu, "Ordu-Office", 100, "ordu2026", 24, 50);
        AddWorkingHours(altinordu, 9, 19, 10, 15, null, null);
        var altinorduSea = AddZone(altinordu, "Sea Side");
        AddDesks(altinordu, altinorduSea, 101, 8, 70);
        AddMeetingRoom(altinordu, altinorduSea, "Boztepe Room", 6, 300, null);
        var altinorduQuietZone = AddZone(altinordu, "Quiet Zone");
        AddDesks(altinordu, altinorduQuietZone, 201, 4, 80);
        AddPackage(altinordu, "Local Team", "Two reserved desks and meeting room hours.", "#0f766e", 2, 4, 0, (1, 9500), (3, 27450));
        AddPackage(altinordu, "Solo", "One reserved desk by the sea.", "#2563eb", 1, 0, 0, (1, 4500), (3, 13050));
        AddTeam(db, altinordu, "manager@altinorduoffice.com", "Hüseyin", "Kara", VenueStaffRole.Manager);
        AddTeam(db, altinordu, "staff1@altinorduoffice.com", "Kübra", "Yalçın", VenueStaffRole.Staff);

        // Offline: set up but never published, to test "Go live"
        var fatsa = AddVenue(venues, "fatsaoffice", "Fatsa Office", "Ordu", "Fatsa", "Mustafa Kemal Paşa Mah. Sahil Cad. No:21",
            41.0310, 37.5000, "0452 423 10 21", 1, 25,
            "A new small office on the Fatsa coast road. Six desks, a meeting room and one private office.");
        fatsa.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Power Outlets", "Heating", "Parking", "Whiteboard");
        SetDetails(fatsa, "Fatsa-Office", 50, "fatsa2026", 24, 0);
        AddWorkingHours(fatsa, 9, 18, 10, 14, null, null);
        var fatsaOpen = AddZone(fatsa, "Open Area");
        AddDesks(fatsa, fatsaOpen, 101, 6, 60);
        AddMeetingRoom(fatsa, fatsaOpen, "Bolaman Room", 4, 250, null);
        AddOffice(fatsa, fatsaOpen, "Office 1", 3, 11000);
        var fatsaWindowSide = AddZone(fatsa, "Window Side");
        AddDesks(fatsa, fatsaWindowSide, 201, 3, 70);
        AddPackage(fatsa, "Starter", "Two reserved desks and a few meeting room hours.", "#16a34a", 2, 2, 0, (1, 9500), (3, 26550));
        AddTeam(db, fatsa, "manager@fatsaoffice.com", "Yasin", "Çakır", VenueStaffRole.Manager);

        // Erzurum
        var palandoken = AddVenue(venues, "palandokenoffice", "Palandöken Office", "Erzurum", "Palandöken", "Yunus Emre Mah. Cumhuriyet Cad. No:64",
            39.8900, 41.2600, "0442 316 40 64", 2, 200,
            "A warm office with a view of the Palandöken mountains. Desks, a meeting room and two private offices for energy and trade teams.");
        palandoken.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Printer", "Power Outlets", "Heating", "Parking", "Lockers");
        SetDetails(palandoken, "Palandoken-Work", 100, "erzurum2026", 24, 50);
        AddWorkingHours(palandoken, 8, 20, 9, 17, null, null);
        var palandokenView = AddZone(palandoken, "Mountain View");
        AddDesks(palandoken, palandokenView, 101, 10, 80);
        AddMeetingRoom(palandoken, palandokenView, "Kayak Room", 8, 300, null);
        AddOffice(palandoken, palandokenView, "Office A", 4, 14500);
        AddOffice(palandoken, palandokenView, "Office B", 2, 10000);
        var palandokenFireplaceLounge = AddZone(palandoken, "Fireplace Lounge");
        AddDesks(palandoken, palandokenFireplaceLounge, 201, 6, 90);
        AddPackage(palandoken, "Annual", "Two reserved desks, a private office and meeting room hours.", "#b45309", 2, 8, 1, (6, 126900), (12, 239400));
        AddPackage(palandoken, "Solo Desk", "One reserved desk and two meeting room hours.", "#2563eb", 1, 2, 0, (1, 5000), (3, 13950), (6, 26100));
        AddTeam(db, palandoken, "manager@palandokenoffice.com", "Erkan", "Doğru", VenueStaffRole.Manager);
        AddTeam(db, palandoken, "staff1@palandokenoffice.com", "Sibel", "Kılınç", VenueStaffRole.Staff);

        // Samsun
        var atakum = AddVenue(venues, "atakumoffice", "Atakum Office", "Samsun", "Atakum", "Atakent Mah. Atatürk Bulvarı No:212",
            41.3300, 36.2700, "0362 438 22 12", 2, 195,
            "Coworking on the Atakum coast with long tables and a meeting room. Open on weekends for students and remote workers.");
        atakum.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Power Outlets", "Air Conditioning", "Bike Parking", "Outdoor Terrace");
        SetDetails(atakum, "Atakum-Guest", 100, "samsun2026", 24, 50);
        AddWorkingHours(atakum, 8, 20, 10, 18, 10, 18);
        var atakumCoast = AddZone(atakum, "Coast Floor");
        AddDesks(atakum, atakumCoast, 101, 12, 80);
        AddMeetingRoom(atakum, atakumCoast, "Amisos Room", 8, 300, null);
        var atakumQuietZone = AddZone(atakum, "Quiet Zone");
        AddDesks(atakum, atakumQuietZone, 201, 4, 100);
        var atakumCommonArea = AddZone(atakum, "Common Area");
        AddDesks(atakum, atakumCommonArea, 301, 6, 70);
        AddPackage(atakum, "Coastline", "Two reserved desks and meeting room hours.", "#0891b2", 2, 6, 0, (1, 10000), (3, 28500), (6, 54600));
        AddPackage(atakum, "Solo", "One reserved desk on the coast floor.", "#2563eb", 1, 0, 0, (1, 4500), (3, 13050));
        AddTeam(db, atakum, "manager@atakumoffice.com", "Okan", "Şimşek", VenueStaffRole.Manager);
        AddTeam(db, atakum, "staff1@atakumoffice.com", "Tuğba", "Er", VenueStaffRole.Staff);
        AddTeam(db, atakum, "staff2@atakumoffice.com", "Emre", "Şan", VenueStaffRole.Staff);

        var ilkadim = AddVenue(venues, "ilkadimoffice", "İlkadım Office", "Samsun", "İlkadım", "Kale Mah. Cumhuriyet Meydanı No:5",
            41.2870, 36.3340, "0362 431 05 05", 1, 185,
            "A simple office on the central square of Samsun. Eight desks and a meeting room, easy to reach by tram.");
        ilkadim.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Printer", "Power Outlets", "Heating", "Accessible");
        SetDetails(ilkadim, "Ilkadim-Office", 50, "ilkadim2026", 24, 0);
        AddWorkingHours(ilkadim, 9, 19, null, null, null, null);
        var ilkadimCenter = AddZone(ilkadim, "City Center");
        AddDesks(ilkadim, ilkadimCenter, 101, 8, 70);
        AddMeetingRoom(ilkadim, ilkadimCenter, "Bandırma Room", 6, 250, null);
        var ilkadimWindowSide = AddZone(ilkadim, "Window Side");
        AddDesks(ilkadim, ilkadimWindowSide, 201, 4, 80);
        AddPackage(ilkadim, "City Desk", "One reserved desk in the city center.", "#2563eb", 1, 0, 0, (1, 4500), (3, 13050));
        AddPackage(ilkadim, "Small Team", "Three reserved desks and meeting room hours.", "#0f766e", 3, 4, 0, (1, 14000), (3, 40050), (6, 75900));
        AddTeam(db, ilkadim, "manager@ilkadimoffice.com", "İsmail", "Oruç", VenueStaffRole.Manager);

        var canik = AddVenue(venues, "canikoffice", "Canik Office", "Samsun", "Canik", "Hacı Osman Mah. Sahil Yolu No:30",
            41.2700, 36.3600, "0362 233 30 30", 1, 185,
            "A small office on the Canik hill with a view of the port. Six desks and one private office.");
        canik.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Power Outlets", "Heating", "Parking", "Whiteboard");
        SetDetails(canik, "Canik-Office", 50, "canik2026", 24, 0);
        AddWorkingHours(canik, 8, 18, 9, 13, null, null);
        var canikHill = AddZone(canik, "Hill Side");
        AddDesks(canik, canikHill, 101, 6, 60);
        AddOffice(canik, canikHill, "Office 1", 3, 10500);
        var canikCommonArea = AddZone(canik, "Common Area");
        AddDesks(canik, canikCommonArea, 201, 4, 50);
        AddPackage(canik, "Solo", "One reserved desk for a month.", "#2563eb", 1, 0, 0, (1, 4500));
        AddPackage(canik, "Office Plus", "A private office with one reserved desk.", "#7c3aed", 1, 0, 1, (1, 14000), (3, 40050), (6, 75600));
        AddTeam(db, canik, "manager@canikoffice.com", "Nihat", "Bayram", VenueStaffRole.Manager);

        // Trabzon
        var ortahisar = AddVenue(venues, "ortahisaroffice", "Ortahisar Office", "Trabzon", "Ortahisar", "Kemerkaya Mah. Kahramanmaraş Cad. No:17",
            41.0050, 39.7270, "0462 321 17 17", 2, 195,
            "In the old city center, a short walk from Uzun Sokak. Desks, a meeting room and an office for teams in Trabzon.");
        ortahisar.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Printer", "Power Outlets", "Air Conditioning", "Heating");
        SetDetails(ortahisar, "Ortahisar-Work", 100, "trabzon2026", 24, 50);
        AddWorkingHours(ortahisar, 8, 20, 10, 16, null, null);
        var ortahisarStreet = AddZone(ortahisar, "Uzun Sokak");
        AddDesks(ortahisar, ortahisarStreet, 101, 10, 80);
        AddMeetingRoom(ortahisar, ortahisarStreet, "Sümela Room", 6, 350, null);
        AddOffice(ortahisar, ortahisarStreet, "Office 1", 4, 14500);
        var ortahisarQuietZone = AddZone(ortahisar, "Quiet Zone");
        AddDesks(ortahisar, ortahisarQuietZone, 201, 4, 100);
        AddPackage(ortahisar, "Team Desk", "Three reserved desks and meeting room hours.", "#0f766e", 3, 6, 0, (1, 15000), (3, 42000));
        AddPackage(ortahisar, "Solo", "One reserved desk near Uzun Sokak.", "#2563eb", 1, 0, 0, (1, 4500), (3, 13050));
        AddTeam(db, ortahisar, "manager@ortahisaroffice.com", "Cengiz", "Topal", VenueStaffRole.Manager);
        AddTeam(db, ortahisar, "staff1@ortahisaroffice.com", "Elif", "Haliloğlu", VenueStaffRole.Staff);

        // Nevşehir
        var urgup = AddVenue(venues, "urgupoffice", "Ürgüp Office", "Nevşehir", "Ürgüp", "Dutlu Cami Mah. Kayseri Cad. No:22",
            38.6310, 34.9120, "0384 341 22 22", 1, 190,
            "A stone house turned into a work space in Ürgüp. Desks in a cool cave hall, made for digital nomads visiting Cappadocia.");
        urgup.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Snacks & Drinks", "Power Outlets", "Outdoor Terrace");
        SetDetails(urgup, "Urgup-Cave", 50, "urgup2026", 24, 50);
        AddWorkingHours(urgup, 9, 19, 9, 19, 9, 19);
        var urgupHall = AddZone(urgup, "Cave Hall");
        AddDesks(urgup, urgupHall, 101, 8, 90);
        AddMeetingRoom(urgup, urgupHall, "Fairy Room", 6, 350, null);
        var urgupCourtyard = AddZone(urgup, "Courtyard");
        AddDesks(urgup, urgupCourtyard, 201, 4, 100);
        AddPackage(urgup, "Nomad", "One reserved desk for long stays in Cappadocia.", "#ea580c", 1, 0, 0, (1, 4500), (3, 13050));
        AddPackage(urgup, "Nomad Team", "Two reserved desks and meeting room hours for small teams.", "#0f766e", 2, 4, 0, (1, 10000), (3, 28050));
        AddTeam(db, urgup, "manager@urgupoffice.com", "Gülay", "Ekşi", VenueStaffRole.Manager);
        AddTeam(db, urgup, "staff1@urgupoffice.com", "Ahmet", "Taşkın", VenueStaffRole.Staff);

        var goreme = AddVenue(venues, "goremeoffice", "Göreme Office", "Nevşehir", "Merkez", "Göreme Kasabası Müze Cad. No:10",
            38.6430, 34.8290, "0384 271 10 10", 1, 185,
            "Work on a terrace with a view of the balloons in the morning. Six desks and a small meeting room in Göreme.");
        goreme.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Snacks & Drinks", "Power Outlets", "Outdoor Terrace", "Heating");
        SetDetails(goreme, "Goreme-Terrace", 50, "goreme2026", 12, 0);
        AddWorkingHours(goreme, 8, 20, 8, 20, 8, 20);
        var goremeTerrace = AddZone(goreme, "Balloon Terrace");
        AddDesks(goreme, goremeTerrace, 101, 6, 100);
        AddMeetingRoom(goreme, goremeTerrace, "Valley Room", 4, 300, 3);
        var goremeIndoorHall = AddZone(goreme, "Indoor Hall");
        AddDesks(goreme, goremeIndoorHall, 201, 4, 90);
        AddPackage(goreme, "Balloon Desk", "One reserved desk on the terrace.", "#ea580c", 1, 0, 0, (1, 4500), (3, 13050));
        AddPackage(goreme, "Valley Team", "Two reserved desks and meeting room hours.", "#0f766e", 2, 3, 0, (1, 9500), (3, 27000));
        AddTeam(db, goreme, "manager@goremeoffice.com", "Ramazan", "Uslu", VenueStaffRole.Manager);

        // A newer venue with a shorter history
        var avanos = AddVenue(venues, "avanosoffice", "Avanos Office", "Nevşehir", "Avanos", "Orta Mah. Atatürk Cad. No:9",
            38.7150, 34.8470, "0384 511 09 09", 1, 70,
            "A riverside office next to the pottery workshops of Avanos. Eight desks and one private office.");
        avanos.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Power Outlets", "Heating", "Parking", "Outdoor Terrace");
        SetDetails(avanos, "Avanos-River", 50, "avanos2026", 24, 0);
        AddWorkingHours(avanos, 9, 18, 10, 16, null, null);
        var avanosRiver = AddZone(avanos, "Riverside");
        AddDesks(avanos, avanosRiver, 101, 8, 70);
        AddOffice(avanos, avanosRiver, "Pottery Office", 3, 10000);
        var avanosWorkshopCorner = AddZone(avanos, "Workshop Corner");
        AddDesks(avanos, avanosWorkshopCorner, 201, 4, 60);
        AddPackage(avanos, "Riverside Desk", "One reserved desk by the river.", "#16a34a", 1, 0, 0, (1, 4500), (6, 24600));
        AddPackage(avanos, "Pottery Team", "A private office and two reserved desks.", "#7c3aed", 2, 0, 1, (3, 51450), (6, 96900));
        AddTeam(db, avanos, "manager@avanosoffice.com", "Dilek", "Kızıl", VenueStaffRole.Manager);

        // Antalya
        var lara = AddVenue(venues, "laraoffice", "Lara Office", "Antalya", "Muratpaşa", "Güzeloba Mah. Lara Cad. No:301",
            36.8600, 30.7600, "0242 349 30 01", 3, 205,
            "A big coworking space close to Lara beach. Two zones, a garden and meeting rooms for remote teams spending the winter in Antalya.");
        lara.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Snacks & Drinks", "Printer", "Video Conferencing", "Phone Booths", "Power Outlets", "Air Conditioning", "Parking", "Accessible", "Outdoor Terrace", "Event Space");
        SetDetails(lara, "Lara-Office", 1000, "lara2026", 24, 50);
        AddWorkingHours(lara, 8, 22, 8, 22, 8, 22);
        var laraBeach = AddZone(lara, "Beach Floor");
        AddDesks(lara, laraBeach, 101, 12, 140);
        AddMeetingRoom(lara, laraBeach, "Lara Room", 10, 600, 5);
        AddMeetingRoom(lara, laraBeach, "Palm Room", 4, 300, null);
        var laraGarden = AddZone(lara, "Garden");
        AddDesks(lara, laraGarden, 201, 6, 120);
        AddOffice(lara, laraGarden, "Studio Office", 4, 24000);
        var laraQuietZone = AddZone(lara, "Quiet Zone");
        AddDesks(lara, laraQuietZone, 301, 6, 170);
        AddPackage(lara, "Studio", "Three reserved desks in the garden and meeting room hours.", "#db2777", 3, 8, 0, (3, 67950), (6, 129000));
        AddPackage(lara, "Freelancer", "One reserved desk near the beach.", "#16a34a", 1, 0, 0, (1, 7000));
        AddTeam(db, lara, "manager@laraoffice.com", "Cansu", "Özer", VenueStaffRole.Manager);
        AddTeam(db, lara, "staff1@laraoffice.com", "Ufuk", "Sezer", VenueStaffRole.Staff);
        AddTeam(db, lara, "staff2@laraoffice.com", "Ezgi", "Akdağ", VenueStaffRole.Staff);

        var konyaalti = AddVenue(venues, "konyaaltioffice", "Konyaaltı Office", "Antalya", "Konyaaltı", "Liman Mah. Akdeniz Bulvarı No:142",
            36.8620, 30.6350, "0242 259 14 42", 2, 195,
            "Open 24 hours near the Konyaaltı marina. Desks with a mountain view and a meeting room for late calls.");
        konyaalti.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Power Outlets", "Air Conditioning", "Lockers", "24/7 Access", "Security", "Bike Parking");
        SetDetails(konyaalti, "Marina-24", 100, "konyaalti2026", 12, 0);
        AddWorkingHours(konyaalti, 0, 24, 0, 24, 0, 24);
        var konyaaltiMarina = AddZone(konyaalti, "Marina");
        AddDesks(konyaalti, konyaaltiMarina, 101, 10, 110);
        AddMeetingRoom(konyaalti, konyaaltiMarina, "Olympos Room", 8, 450, null);
        var konyaaltiQuietZone = AddZone(konyaalti, "Quiet Zone");
        AddDesks(konyaalti, konyaaltiQuietZone, 201, 4, 130);
        var konyaaltiWindowSide = AddZone(konyaalti, "Window Side");
        AddDesks(konyaalti, konyaaltiWindowSide, 301, 4, 120);
        AddPackage(konyaalti, "Day & Night", "Two reserved desks you can use at any hour.", "#0891b2", 2, 4, 0, (1, 15000), (3, 43050));
        AddPackage(konyaalti, "Solo", "One reserved desk at the marina.", "#2563eb", 1, 0, 0, (1, 7000), (3, 19950), (6, 38100));
        AddTeam(db, konyaalti, "manager@konyaaltioffice.com", "Tarık", "Erol", VenueStaffRole.Manager);
        AddTeam(db, konyaalti, "staff1@konyaaltioffice.com", "Yeliz", "Can", VenueStaffRole.Staff);

        var kaleici = AddVenue(venues, "kaleicioffice", "Kaleiçi Office", "Antalya", "Muratpaşa", "Barbaros Mah. Hesapçı Sok. No:16",
            36.8840, 30.7060, "0242 247 16 16", 2, 195,
            "An old Ottoman house in Kaleiçi with a courtyard office. Desks under wooden ceilings and a meeting room near Hadrian's Gate.");
        kaleici.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Power Outlets", "Air Conditioning", "Outdoor Terrace", "Event Space");
        SetDetails(kaleici, "Kaleici-House", 100, "kaleici2026", 24, 50);
        AddWorkingHours(kaleici, 9, 21, 9, 21, 9, 21);
        var kaleiciTown = AddZone(kaleici, "Old Town");
        AddDesks(kaleici, kaleiciTown, 101, 8, 120);
        AddMeetingRoom(kaleici, kaleiciTown, "Hadrian Room", 6, 400, null);
        AddOffice(kaleici, kaleiciTown, "Courtyard Office", 3, 20000);
        var kaleiciCourtyard = AddZone(kaleici, "Courtyard");
        AddDesks(kaleici, kaleiciCourtyard, 201, 4, 130);
        AddPackage(kaleici, "Old Town Team", "Two reserved desks and meeting room hours.", "#b45309", 2, 5, 0, (1, 15000), (3, 43500));
        AddPackage(kaleici, "Courtyard Suite", "The courtyard office, one reserved desk and meeting room hours.", "#7c3aed", 1, 4, 1, (3, 73950), (6, 140100));
        AddTeam(db, kaleici, "manager@kaleicioffice.com", "Bora", "Kalkan", VenueStaffRole.Manager);
        AddTeam(db, kaleici, "staff1@kaleicioffice.com", "Sevgi", "Dere", VenueStaffRole.Staff);

        var alanya = AddVenue(venues, "alanyaoffice", "Alanya Office", "Antalya", "Alanya", "Saray Mah. Atatürk Cad. No:77",
            36.5440, 31.9990, "0242 513 77 77", 2, 190,
            "A sunny office with a view of the Alanya castle. Desks for remote workers and a meeting room near Damlataş beach.");
        alanya.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Kitchen", "Power Outlets", "Air Conditioning", "Outdoor Terrace", "Parking");
        SetDetails(alanya, "Alanya-Castle", 100, "alanya2026", 24, 25);
        AddWorkingHours(alanya, 8, 20, 10, 18, 10, 18);
        var alanyaCastle = AddZone(alanya, "Castle View");
        AddDesks(alanya, alanyaCastle, 101, 10, 100);
        AddMeetingRoom(alanya, alanyaCastle, "Damlataş Room", 6, 350, null);
        var alanyaCommonArea = AddZone(alanya, "Common Area");
        AddDesks(alanya, alanyaCommonArea, 201, 6, 80);
        AddPackage(alanya, "Remote Worker", "One reserved desk and two meeting room hours.", "#2563eb", 1, 2, 0, (1, 7500), (3, 21000));
        AddPackage(alanya, "Team", "Three reserved desks and meeting room hours.", "#0f766e", 3, 4, 0, (1, 22000), (3, 61950), (6, 117900));
        AddTeam(db, alanya, "manager@alanyaoffice.com", "Halil", "Öncü", VenueStaffRole.Manager);
        AddTeam(db, alanya, "staff1@alanyaoffice.com", "Ayten", "Yüce", VenueStaffRole.Staff);

        // Suspended by the admin 20 days ago
        var kas = AddVenue(venues, "kasoffice", "Kaş Office", "Antalya", "Kaş", "Andifli Mah. Hükümet Cad. No:8",
            36.2020, 29.6380, "0242 836 08 08", 1, 190,
            "A tiny office by the Kaş harbour. Six desks and a meeting room with a view of the Greek island of Meis.");
        kas.Amenities = PickAmenities("Wi-Fi", "Coffee & Tea", "Power Outlets", "Air Conditioning", "Outdoor Terrace", "Snacks & Drinks");
        SetDetails(kas, "Kas-Harbour", 50, "kas2026", 24, 0);
        AddWorkingHours(kas, 9, 19, 9, 19, 9, 19);
        var kasHarbour = AddZone(kas, "Harbour");
        AddDesks(kas, kasHarbour, 101, 6, 100);
        AddMeetingRoom(kas, kasHarbour, "Meis Room", 4, 300, null);
        var kasTerrace = AddZone(kas, "Terrace");
        AddDesks(kas, kasTerrace, 201, 3, 110);
        AddPackage(kas, "Harbour Desk", "One reserved desk by the harbour.", "#0891b2", 1, 0, 0, (1, 4500), (3, 13050));
        AddTeam(db, kas, "manager@kasoffice.com", "Selim", "Aydoğan", VenueStaffRole.Manager);

        foreach (var venue in venues)
        {
            venue.PhotoUrls = CopyVenuePhotos(venues.IndexOf(venue), $"venues/{venue.Id}");
            venueLastDays[venue.Id] = today.AddDays(FutureDays);
            AddKiosks(venue);
            db.Venues.Add(venue);
        }

        fatsa.Status = VenueStatus.Inactive;
        fatsa.PublishedAt = null;
        var fatsaKiosk = fatsa.KioskDevices.First();
        fatsaKiosk.Status = KioskStatus.PendingPairing;
        fatsaKiosk.DeviceKeyHash = null;
        fatsaKiosk.PairedAt = null;
        fatsaKiosk.LastSeenAt = null;

        kas.Status = VenueStatus.Suspended;
        kas.SuspensionReason = "The fire safety inspection is not completed.";
        kas.KioskDevices.First().Status = KioskStatus.Revoked;
        venueLastDays[kas.Id] = today.AddDays(-21);

        return venues;
    }

    private static Venue AddVenue(List<Venue> venues, string slug, string name, string city, string district, string address,
        double latitude, double longitude, string phone, int popularity, int ageDays, string description)
    {
        var createdAt = now.AddDays(-ageDays);
        var venue = new Venue
        {
            Name = name,
            City = city,
            District = district,
            Address = address,
            Latitude = latitude,
            Longitude = longitude,
            Phone = phone,
            Email = $"info@{slug}.com",
            Description = description,
            Status = VenueStatus.Active,
            CreatedAt = createdAt,
            PublishedAt = createdAt.AddDays(3)
        };

        venues.Add(venue);
        venueSlugs[venue.Id] = slug;
        venuePopularity[venue.Id] = popularity;
        venueTeams[venue.Id] = new List<User>();
        return venue;
    }

    private static void SetDetails(Venue venue, string wifiName, int wifiSpeed, string wifiPassword,
        int freeCancellationHours, int lateRefundPercent)
    {
        venue.WifiName = wifiName;
        venue.WifiSpeedMbps = wifiSpeed;
        venue.WifiPassword = wifiPassword;
        venue.FreeCancellationHours = freeCancellationHours;
        venue.LateCancellationRefundPercent = lateRefundPercent;
    }

    // Hours are whole hours, 24 means open until midnight; null means closed that day
    private static void AddWorkingHours(Venue venue, int weekdayOpen, int weekdayClose,
        int? saturdayOpen, int? saturdayClose, int? sundayOpen, int? sundayClose)
    {
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            int? open = weekdayOpen;
            int? close = weekdayClose;
            if (day == DayOfWeek.Saturday)
            {
                open = saturdayOpen;
                close = saturdayClose;
            }
            else if (day == DayOfWeek.Sunday)
            {
                open = sundayOpen;
                close = sundayClose;
            }

            var hour = new WorkingHour { DayOfWeek = day, CreatedAt = venue.CreatedAt };
            if (open is null || close is null)
            {
                hour.IsClosed = true;
                hour.OpenTime = TimeOnly.MinValue;
                hour.CloseTime = TimeOnly.MinValue;
            }
            else
            {
                hour.OpenTime = new TimeOnly(open.Value, 0);
                hour.CloseTime = WorkingHourTime.ToTime(close.Value);
            }

            venue.WorkingHours.Add(hour);
        }
    }

    private static Zone AddZone(Venue venue, string name)
    {
        var zone = new Zone { VenueId = venue.Id, Name = name, SortOrder = venue.Zones.Count, CreatedAt = venue.CreatedAt };
        venue.Zones.Add(zone);
        return zone;
    }

    // Desks with the same price, named "Desk 101", "Desk 102"...
    private static void AddDesks(Venue venue, Zone zone, int firstNumber, int count, decimal price)
    {
        for (var i = 0; i < count; i++)
        {
            AddSpace(venue, zone, $"Desk {firstNumber + i}", SpaceType.Desk, 1, price, "desk-");
        }
    }

    private static Space AddMeetingRoom(Venue venue, Zone zone, string name, int capacity, decimal price, int? maxHours)
    {
        var room = AddSpace(venue, zone, name, SpaceType.MeetingRoom, capacity, price, "meeting-");
        room.MaxBookingHours = maxHours;
        room.Description = $"Meeting room for up to {capacity} people with a screen and a whiteboard.";
        return room;
    }

    private static Space AddOffice(Venue venue, Zone zone, string name, int capacity, decimal monthlyPrice)
    {
        var office = AddSpace(venue, zone, name, SpaceType.PrivateOffice, capacity, 0, "office-");
        office.MonthlyPrice = monthlyPrice;
        office.Description = $"A lockable office for {capacity} people, rented by the month.";
        return office;
    }

    private static Space AddSpace(Venue venue, Zone zone, string name, SpaceType type, int capacity, decimal price, string photoPrefix)
    {
        var space = new Space
        {
            VenueId = venue.Id,
            ZoneId = zone.Id,
            Zone = zone,
            Name = name,
            Type = type,
            Capacity = capacity,
            HourlyPrice = price,
            PositionIndex = venue.Spaces.Count,
            CreatedAt = venue.CreatedAt
        };
        space.PhotoUrls = CopySpacePhoto(photoPrefix, $"venues/{venue.Id}/spaces/{space.Id}");

        venue.Spaces.Add(space);
        zone.Spaces.Add(space);
        return space;
    }

    private static void SetMaintenance(Venue venue, string spaceName, string note)
    {
        var space = venue.Spaces.First(s => s.Name == spaceName);
        space.Status = SpaceStatus.Maintenance;
        space.StatusNote = note;
    }

    private static Package AddPackage(Venue venue, string name, string description, string color,
        int deskCount, int meetingRoomHours, int privateOfficeCount, params (int Months, decimal Price)[] prices)
    {
        var package = new Package
        {
            VenueId = venue.Id,
            Venue = venue,
            Name = name,
            Description = description,
            Color = color,
            DeskCount = deskCount,
            MeetingRoomHoursPerMonth = meetingRoomHours,
            PrivateOfficeCount = privateOfficeCount,
            CreatedAt = venue.CreatedAt.AddDays(1)
        };
        foreach (var price in prices)
        {
            package.Prices.Add(new PackagePrice { Months = price.Months, Price = price.Price });
        }

        venue.Packages.Add(package);
        return package;
    }

    private static void AddTeam(AppDbContext db, Venue venue, string email, string firstName, string lastName, VenueStaffRole role)
    {
        var user = CreateUser(db, email, firstName, lastName, venue.CreatedAt.AddDays(-5));
        venue.Staff.Add(new VenueStaff { UserId = user.Id, Role = role, CreatedAt = venue.CreatedAt.AddDays(1) });
        venueTeams[venue.Id].Add(user);
    }

    private static void AddKiosks(Venue venue)
    {
        var main = CreateKiosk(venue, "Entrance Kiosk");
        venueKiosks[venue.Id] = main;

        if (venuePopularity[venue.Id] == 3)
        {
            CreateKiosk(venue, "Second Floor Kiosk");
        }

        if (venueSlugs[venue.Id] == "modaoffice")
        {
            CreateKiosk(venue, "Old Tablet").Status = KioskStatus.Revoked;
        }
    }

    private static KioskDevice CreateKiosk(Venue venue, string name)
    {
        var kiosk = new KioskDevice
        {
            VenueId = venue.Id,
            Name = name,
            Status = KioskStatus.Active,
            DeviceKeyHash = TokenHasher.Hash(TokenHasher.NewToken()),
            PairedAt = venue.CreatedAt.AddDays(2),
            LastSeenAt = now.AddMinutes(-random.Next(1, 30)),
            CreatedAt = venue.CreatedAt.AddDays(2)
        };
        venue.KioskDevices.Add(kiosk);
        return kiosk;
    }

    // ---------- Users and companies ----------

    private static User CreateUser(AppDbContext db, string email, string firstName, string lastName, DateTime createdAt)
    {
        var user = new User
        {
            FirstName = firstName,
            LastName = lastName,
            Email = EmailNormalizer.Normalize(email),
            PasswordHash = passwordHash,
            Phone = $"05{random.Next(30, 56)} {random.Next(100, 999)} {random.Next(10, 99)} {random.Next(10, 99)}",
            EmailConfirmedAt = createdAt,
            CreatedAt = createdAt
        };
        db.Users.Add(user);
        return user;
    }

    // "Mert Kurt" becomes "mertkurt"
    private static string ToEmailName(string firstName, string lastName)
    {
        var text = (firstName + lastName).Replace(" ", "");
        var letters = new Dictionary<char, char>
        {
            ['ç'] = 'c', ['Ç'] = 'c', ['ğ'] = 'g', ['Ğ'] = 'g', ['ı'] = 'i', ['İ'] = 'i',
            ['ö'] = 'o', ['Ö'] = 'o', ['ş'] = 's', ['Ş'] = 's', ['ü'] = 'u', ['Ü'] = 'u'
        };

        var result = "";
        foreach (var letter in text)
        {
            result += letters.TryGetValue(letter, out var plain) ? plain : char.ToLowerInvariant(letter);
        }

        return result;
    }

    private static void CreateCustomers(AppDbContext db)
    {
        var people = new (string FirstName, string LastName, string City)[]
        {
            ("Mert", "Kurt", "İstanbul"),
            ("Ece", "Polat", "İstanbul"),
            ("Can", "Yılmaz", "İstanbul"),
            ("Zeynep", "Kaya", "İstanbul"),
            ("Ali", "Şahin", "İstanbul"),
            ("Elif", "Demir", "İstanbul"),
            ("Burak", "Çelik", "Ankara"),
            ("Ayşe", "Arslan", "Ankara"),
            ("Emre", "Özkan", "Ankara"),
            ("Selin", "Yıldız", "İzmir"),
            ("Onur", "Koç", "İzmir"),
            ("Damla", "Aydın", "İzmir"),
            ("Hakan", "Turan", "Antalya"),
            ("Buse", "Erdoğan", "Antalya"),
            ("Kemal", "Aksoy", "Antalya"),
            ("Gamze", "Kurtoğlu", "Samsun"),
            ("Yiğit", "Ersoy", "Ordu"),
            ("Sinem", "Uzun", "Trabzon"),
            ("Ahmet", "Bulut", "Erzurum"),
            ("Melis", "Ekinci", "Nevşehir")
        };

        foreach (var person in people)
        {
            var email = $"{ToEmailName(person.FirstName, person.LastName)}@user.com";
            var user = CreateUser(db, email, person.FirstName, person.LastName, now.AddDays(-random.Next(185, 260)));
            customers.Add(user);
            homeCities[user.Id] = person.City;

            // Kemal is a new user without a card and without bookings
            if (person.FirstName == "Kemal")
            {
                user.CreatedAt = now.AddDays(-3);
                user.EmailConfirmedAt = user.CreatedAt;
                customers.Remove(user);
                continue;
            }

            var brand = random.Next(3) switch
            {
                0 => CardBrands.Visa,
                1 => CardBrands.Mastercard,
                _ => CardBrands.Troy
            };
            personalCards[user.Id] = AddCard(db, user.Id, null, brand, random.Next(1000, 9999).ToString(), user.FullName, true, user.CreatedAt);
        }

        // Mert has a second card, Onur has an old card that expired
        var mert = customers.First(u => u.FirstName == "Mert");
        AddCard(db, mert.Id, null, CardBrands.Mastercard, "4444", mert.FullName, false, mert.CreatedAt.AddDays(20));
        var onur = customers.First(u => u.FirstName == "Onur");
        var expired = AddCard(db, onur.Id, null, CardBrands.Visa, "0341", onur.FullName, false, onur.CreatedAt);
        expired.ExpMonth = 3;
        expired.ExpYear = today.Year - 1;
    }

    private static List<Company> CreateCompanies(AppDbContext db)
    {
        var nova = AddCompany(db, "Nova Software", "novasoftware.com", "1234567890", "İstanbul", 230, ("Zeynep", "Çelik"),
            CardBrands.Visa, "1111",
            ("Emre", "Öztürk", null, false), ("Deniz", "Yıldız", 4500m, true), ("Cem", "Bulut", 9000m, true),
            ("Gizem", "Şen", 3000m, true), ("Barış", "Kılıç", null, false));
        AddCard(db, null, nova.Id, CardBrands.Mastercard, "5100", nova.Name, false, nova.CreatedAt.AddDays(40));

        var atlas = AddCompany(db, "Atlas Consulting", "atlasconsulting.com", "2345678901", "İstanbul", 220, ("Serkan", "Yavuz"),
            CardBrands.Mastercard, "5454",
            ("İrem", "Doğan", 6000m, true), ("Berk", "Tekin", 1500m, false), ("Nazlı", "Karaca", null, false), ("Alper", "Kurt", 4500m, false));

        var pera = AddCompany(db, "Pera Design", "peradesign.com", "3456789012", "İzmir", 215, ("Ayşe", "Kurtuluş"),
            CardBrands.Troy, "0005",
            ("Kerem", "Güneş", null, true), ("Derya", "Acar", 3600m, false), ("Eren", "Bozkurt", 2400m, false));

        var mavi = AddCompany(db, "Mavi Logistics", "mavilogistics.com", "4567890123", "Ankara", 210, ("Volkan", "Taş"),
            CardBrands.Visa, "7788",
            ("Seda", "Ekinci", 4500m, true), ("Murat", "Polat", null, false), ("Ozan", "Duman", 1800m, false));
        // The only company card of Mavi expired last month, so the renewal payment fails
        var maviCard = companyCards[mavi.Id];
        var lastMonth = today.AddMonths(-1);
        maviCard.ExpMonth = lastMonth.Month;
        maviCard.ExpYear = lastMonth.Year;

        var kuzey = AddCompany(db, "Kuzey Energy", "kuzeyenergy.com", "5678901234", "Erzurum", 200, ("Fatih", "Yazıcı"),
            CardBrands.Visa, "2468",
            ("Esra", "Koçak", 7500m, true), ("Yusuf", "Akın", null, false), ("Melike", "Sarı", 3000m, false));

        var ege = AddCompany(db, "Ege Marketing", "egemarketing.com", "6789012345", "İzmir", 190, ("Ceren", "Uysal"),
            CardBrands.Mastercard, "1357",
            ("Tuna", "Ergin", null, false), ("Pelin", "Oral", 6000m, true), ("Arda", "Kaplan", 3000m, false), ("İpek", "Tunç", 1500m, false));

        // A former Nova employee: left two months ago and now books on his own
        var tolga = CreateUser(db, "tolgaucar@novasoftware.com", "Tolga", "Uçar", nova.CreatedAt.AddDays(1));
        var oldMembership = new CompanyMembership
        {
            CompanyId = nova.Id,
            UserId = tolga.Id,
            Role = CompanyRole.Employee,
            MonthlySpendingLimit = 3000,
            StartedAt = nova.CreatedAt.AddDays(1),
            EndedAt = now.AddDays(-60),
            CreatedAt = nova.CreatedAt.AddDays(1)
        };
        nova.Memberships.Add(oldMembership);
        memberships[tolga.Id] = oldMembership;
        customers.Add(tolga);
        homeCities[tolga.Id] = "İstanbul";
        personalCards[tolga.Id] = AddCard(db, tolga.Id, null, CardBrands.Visa, "9090", tolga.FullName, true, tolga.CreatedAt);

        return [nova, atlas, pera, mavi, kuzey, ege];
    }

    private static Company AddCompany(AppDbContext db, string name, string domain, string taxNumber, string city, int ageDays,
        (string FirstName, string LastName) manager, string cardBrand, string cardLast4,
        params (string FirstName, string LastName, decimal? Limit, bool HasPersonalCard)[] employees)
    {
        var company = new Company { Name = name, TaxNumber = taxNumber, CreatedAt = now.AddDays(-ageDays) };
        db.Companies.Add(company);
        companiesById[company.Id] = company;
        companyCards[company.Id] = AddCard(db, null, company.Id, cardBrand, cardLast4, name, true, company.CreatedAt);

        var admin = CreateUser(db, $"manager@{domain}", manager.FirstName, manager.LastName, company.CreatedAt.AddDays(-1));
        AddMember(company, admin, CompanyRole.Admin, null, company.CreatedAt, city);

        var dayOffset = 2;
        foreach (var employee in employees)
        {
            var email = $"{ToEmailName(employee.FirstName, employee.LastName)}@{domain}";
            var user = CreateUser(db, email, employee.FirstName, employee.LastName, company.CreatedAt.AddDays(dayOffset - 1));
            AddMember(company, user, CompanyRole.Employee, employee.Limit, company.CreatedAt.AddDays(dayOffset), city);
            if (employee.HasPersonalCard)
            {
                personalCards[user.Id] = AddCard(db, user.Id, null, CardBrands.Visa, random.Next(1000, 9999).ToString(), user.FullName, true, user.CreatedAt);
            }

            dayOffset += 3;
        }

        return company;
    }

    private static void AddMember(Company company, User user, CompanyRole role, decimal? limit, DateTime startedAt, string city)
    {
        var membership = new CompanyMembership
        {
            CompanyId = company.Id,
            UserId = user.Id,
            Role = role,
            MonthlySpendingLimit = limit,
            StartedAt = startedAt,
            CreatedAt = startedAt
        };
        company.Memberships.Add(membership);
        memberships[user.Id] = membership;
        customers.Add(user);
        homeCities[user.Id] = city;
    }

    private static PaymentMethod AddCard(AppDbContext db, Guid? userId, Guid? companyId, string brand, string last4,
        string holderName, bool isDefault, DateTime createdAt)
    {
        var card = new PaymentMethod
        {
            UserId = userId,
            CompanyId = companyId,
            ProviderToken = "tok_" + Guid.NewGuid().ToString("N"),
            Brand = brand,
            Last4 = last4,
            ExpMonth = random.Next(1, 13),
            ExpYear = today.Year + random.Next(2, 5),
            HolderName = holderName,
            IsDefault = isDefault,
            CreatedAt = createdAt
        };
        db.PaymentMethods.Add(card);
        return card;
    }

    private static User FindUser(Company company, string email)
    {
        var membership = company.Memberships.First(m => customers.Any(u => u.Id == m.UserId && u.Email == email));
        return customers.First(u => u.Id == membership.UserId);
    }

    private static User CompanyAdmin(Company company)
    {
        var membership = company.Memberships.First(m => m.Role == CompanyRole.Admin);
        return customers.First(u => u.Id == membership.UserId);
    }

    // ---------- Subscriptions ----------

    private static void CreateSubscriptions(AppDbContext db, List<Venue> venues, List<Company> companies)
    {
        var nova = companies[0];
        var atlas = companies[1];
        var pera = companies[2];
        var mavi = companies[3];
        var kuzey = companies[4];
        var ege = companies[5];

        // Nova at Zorlu: Team for 3 months, renewed once, then upgraded to Scale a month ago
        var zorlu = FindVenue(venues, "zorluoffice");
        var zorluDesks = Desks(zorlu, "Terrace Floor");
        var team1 = AddSubscription(db, nova, FindPackage(zorlu, "Team"), 3, today.AddDays(-170), SubscriptionStatus.Expired, zorluDesks.Take(4));
        team1.Renewed = true;
        var team2 = AddSubscription(db, nova, FindPackage(zorlu, "Team"), 3, team1.EndDate.AddDays(1), SubscriptionStatus.Cancelled, zorluDesks.Take(4));
        team2.PreviousSubscriptionId = team1.Id;
        team2.AutoRenew = false;
        var upgradeDay = today.AddDays(-30);
        var credit = GetCredit(team2, upgradeDay);
        var scale = AddSubscription(db, nova, FindPackage(zorlu, "Scale"), 6, upgradeDay, SubscriptionStatus.Active,
            zorluDesks.Take(6).Append(zorlu.Spaces.First(s => s.Name == "Executive Office 1")));
        scale.PreviousSubscriptionId = team2.Id;
        EndEarly(db, team2, upgradeDay.AddDays(-1));
        SetPaidAmount(db, scale, scale.Price - credit);

        // Nova at İKÜ: a monthly desk that renews by itself every month
        var iku = FindVenue(venues, "ikuoffice");
        AddRenewingChain(db, nova, FindPackage(iku, "Solo Desk"), today.AddDays(-100), Desks(iku, "Library Floor").Skip(11).Take(1));

        // Atlas at Levent: active now, a smaller package is scheduled for the next period
        var levent = FindVenue(venues, "leventoffice");
        var meetingPlus = AddSubscription(db, atlas, FindPackage(levent, "Meeting Plus"), 3, today.AddDays(-60), SubscriptionStatus.Active,
            levent.Spaces.Where(s => s.Name == "Executive Office A"));
        meetingPlus.AutoRenew = false;
        var basic = AddSubscription(db, atlas, FindPackage(levent, "Meeting Basic"), 3, meetingPlus.EndDate.AddDays(1), SubscriptionStatus.Scheduled, []);
        basic.PreviousSubscriptionId = meetingPlus.Id;

        // Atlas at Karaköy: an old one month package
        var karakoy = FindVenue(venues, "karakoyoffice");
        AddSubscription(db, atlas, FindPackage(karakoy, "Creative Desk"), 1, today.AddDays(-150), SubscriptionStatus.Expired,
            Desks(karakoy, "Loft").Take(2)).AutoRenew = false;

        // Pera: ended at Alsancak, now at Lara
        var alsancak = FindVenue(venues, "alsancakoffice");
        AddSubscription(db, pera, FindPackage(alsancak, "Creative Desk"), 3, today.AddDays(-175), SubscriptionStatus.Expired,
            Desks(alsancak, "Courtyard").Take(3)).AutoRenew = false;
        var lara = FindVenue(venues, "laraoffice");
        AddSubscription(db, pera, FindPackage(lara, "Studio"), 6, today.AddDays(-80), SubscriptionStatus.Active, Desks(lara, "Garden").Take(3));

        // Mavi at Ostim: renewed monthly, the last renewal failed because the card expired
        var ostim = FindVenue(venues, "ostimoffice");
        var ostimDesks = Desks(ostim, "Main Hall").Take(3).ToList();
        var graceStart = today.AddDays(-3);
        var mavi2Start = graceStart.AddMonths(-1);
        var mavi1 = AddSubscription(db, mavi, FindPackage(ostim, "Logistics Team"), 1, mavi2Start.AddMonths(-1), SubscriptionStatus.Expired, ostimDesks);
        mavi1.Renewed = true;
        var mavi2 = AddSubscription(db, mavi, FindPackage(ostim, "Logistics Team"), 1, mavi2Start, SubscriptionStatus.Expired, ostimDesks);
        mavi2.PreviousSubscriptionId = mavi1.Id;
        mavi2.Renewed = true;
        var mavi3 = AddSubscription(db, mavi, FindPackage(ostim, "Logistics Team"), 1, graceStart, SubscriptionStatus.GracePeriod, ostimDesks);
        mavi3.PreviousSubscriptionId = mavi2.Id;
        mavi3.GraceUntil = graceStart.AddDays(SubscriptionRenewalService.GraceDays - 1);
        RemovePayment(db, mavi3);
        for (var day = graceStart; day < today; day = day.AddDays(1))
        {
            db.Payments.Add(new Payment
            {
                Type = PaymentType.Subscription,
                Status = PaymentStatus.Failed,
                Amount = mavi3.Price,
                PaymentMethodId = companyCards[mavi.Id].Id,
                CompanyId = mavi.Id,
                VenueId = ostim.Id,
                SubscriptionId = mavi3.Id,
                FailureReason = "The company has no valid card.",
                CreatedAt = TurkeyTime.ToUtc(day, 3)
            });
        }

        // Kuzey: a year at Palandöken, an old month at Ortahisar
        var palandoken = FindVenue(venues, "palandokenoffice");
        AddSubscription(db, kuzey, FindPackage(palandoken, "Annual"), 12, today.AddDays(-150), SubscriptionStatus.Active,
            Desks(palandoken, "Mountain View").Take(2).Append(palandoken.Spaces.First(s => s.Name == "Office A")));
        var ortahisar = FindVenue(venues, "ortahisaroffice");
        AddSubscription(db, kuzey, FindPackage(ortahisar, "Team Desk"), 1, today.AddDays(-120), SubscriptionStatus.Expired,
            Desks(ortahisar, "Uzun Sokak").Take(3)).AutoRenew = false;

        // Ege: Starter ended at Bostanlı, Growth started later; meeting hours at Kızılay renew every month
        var bostanli = FindVenue(venues, "bostanlioffice");
        AddSubscription(db, ege, FindPackage(bostanli, "Starter"), 3, today.AddDays(-115), SubscriptionStatus.Expired,
            Desks(bostanli, "Bay Floor").Take(2)).AutoRenew = false;
        AddSubscription(db, ege, FindPackage(bostanli, "Growth"), 3, today.AddDays(-20), SubscriptionStatus.Active, Desks(bostanli, "Bay Floor").Take(4));
        var kizilay = FindVenue(venues, "kizilayoffice");
        AddRenewingChain(db, ege, FindPackage(kizilay, "Meeting Pack"), today.AddDays(-75), []);

        // More packages in use: Atlas at Maslak, an old month of Pera at Kaleiçi, a monthly desk of Ege at Alsancak
        var maslak = FindVenue(venues, "maslakoffice");
        AddSubscription(db, atlas, FindPackage(maslak, "Night & Day"), 3, today.AddDays(-40), SubscriptionStatus.Active, Desks(maslak, "Tower 1").Take(2));
        var kaleici = FindVenue(venues, "kaleicioffice");
        AddSubscription(db, pera, FindPackage(kaleici, "Old Town Team"), 1, today.AddDays(-90), SubscriptionStatus.Expired,
            Desks(kaleici, "Old Town").Take(2)).AutoRenew = false;
        AddRenewingChain(db, ege, FindPackage(alsancak, "Freelancer"), today.AddDays(-50), Desks(alsancak, "Sea View").Skip(11).Take(1));
    }

    // Monthly periods one after the other; the last one covers today
    private static void AddRenewingChain(AppDbContext db, Company company, Package package, DateOnly startDate, IEnumerable<Space> spaces)
    {
        var spaceList = spaces.ToList();
        Subscription? previous = null;
        var start = startDate;
        while (true)
        {
            var endDate = SubscriptionMonth.GetEndDate(start, 1);
            var status = endDate < today ? SubscriptionStatus.Expired : SubscriptionStatus.Active;
            var subscription = AddSubscription(db, company, package, 1, start, status, spaceList);
            subscription.PreviousSubscriptionId = previous?.Id;
            if (status == SubscriptionStatus.Active)
            {
                return;
            }

            subscription.Renewed = true;
            previous = subscription;
            start = endDate.AddDays(1);
        }
    }

    private static Subscription AddSubscription(AppDbContext db, Company company, Package package, int months, DateOnly startDate,
        SubscriptionStatus status, IEnumerable<Space> spaces)
    {
        var option = package.Prices.First(p => p.Months == months);
        var endDate = SubscriptionMonth.GetEndDate(startDate, months);
        var subscription = SubscriptionService.FromPackage(company.Id, package, option, subscriptionRate, startDate, endDate, true, status);
        subscription.CreatedAt = TurkeyTime.ToUtc(startDate, 9);
        if (status == SubscriptionStatus.Active || status == SubscriptionStatus.Scheduled)
        {
            subscription.CreatedAt = subscription.CreatedAt > now ? now.AddDays(-2) : subscription.CreatedAt;
        }

        db.Subscriptions.Add(subscription);
        subscriptions.Add(subscription);
        subscriptionLastDays[subscription.Id] = endDate;
        subscriptionAllocations[subscription.Id] = new List<DeskAllocation>();

        foreach (var space in spaces)
        {
            var allocation = new DeskAllocation
            {
                SubscriptionId = subscription.Id,
                SpaceId = space.Id,
                StartDate = startDate,
                EndDate = endDate,
                CreatedAt = subscription.CreatedAt
            };
            db.DeskAllocations.Add(allocation);
            subscriptionAllocations[subscription.Id].Add(allocation);
            reservations.Add((space.Id, company.Id, startDate, endDate));
        }

        // A scheduled package is paid when it starts
        if (status != SubscriptionStatus.Scheduled)
        {
            var payment = new Payment
            {
                Type = PaymentType.Subscription,
                Status = PaymentStatus.Succeeded,
                Amount = option.Price,
                CommissionAmount = PaymentMath.Commission(option.Price, subscriptionRate),
                PaymentMethodId = companyCards[company.Id].Id,
                PayerUserId = CompanyAdmin(company).Id,
                CompanyId = company.Id,
                VenueId = package.VenueId,
                SubscriptionId = subscription.Id,
                ProviderReference = "ch_" + Guid.NewGuid().ToString("N"),
                CreatedAt = subscription.CreatedAt
            };
            db.Payments.Add(payment);
            subscriptionPayments[subscription.Id] = payment;
        }

        return subscription;
    }

    // An upgraded subscription keeps its desks only until the day before the upgrade
    private static void EndEarly(AppDbContext db, Subscription subscription, DateOnly lastDay)
    {
        subscriptionLastDays[subscription.Id] = lastDay;
        foreach (var allocation in subscriptionAllocations[subscription.Id])
        {
            allocation.EndDate = lastDay;
        }

        for (var i = 0; i < reservations.Count; i++)
        {
            var item = reservations[i];
            if (item.CompanyId == subscription.CompanyId && item.Start == subscription.StartDate && item.End == subscription.EndDate)
            {
                reservations[i] = (item.SpaceId, item.CompanyId, item.Start, lastDay);
            }
        }
    }

    // The current month counts as used; the months not started yet are credited
    private static decimal GetCredit(Subscription subscription, DateOnly day)
    {
        var usedMonths = SubscriptionMonth.Index(subscription.StartDate, day) + 1;
        var unstartedMonths = Math.Max(0, subscription.DurationMonths - usedMonths);
        return PaymentMath.Share(subscription.Price, unstartedMonths, subscription.DurationMonths);
    }

    private static void SetPaidAmount(AppDbContext db, Subscription subscription, decimal amount)
    {
        var payment = subscriptionPayments[subscription.Id];
        payment.Amount = amount;
        payment.CommissionAmount = PaymentMath.Commission(amount, subscriptionRate);
    }

    private static void RemovePayment(AppDbContext db, Subscription subscription)
    {
        db.Payments.Remove(subscriptionPayments[subscription.Id]);
    }

    private static Venue FindVenue(List<Venue> venues, string slug)
    {
        return venues.First(v => venueSlugs[v.Id] == slug);
    }

    private static Package FindPackage(Venue venue, string name)
    {
        return venue.Packages.First(p => p.Name == name);
    }

    private static List<Space> Desks(Venue venue, string zoneName)
    {
        return venue.Spaces.Where(s => s.Type == SpaceType.Desk && s.Zone!.Name == zoneName).ToList();
    }

    // The subscription of the company at the venue that covers the day
    private static Subscription? FindSubscription(Guid companyId, Guid venueId, DateOnly day)
    {
        return subscriptions.FirstOrDefault(s => s.CompanyId == companyId && s.VenueId == venueId
            && s.StartDate <= day && subscriptionLastDays[s.Id] >= day);
    }

    private static Guid? GetReservingCompany(Guid spaceId, DateOnly day)
    {
        foreach (var item in reservations)
        {
            if (item.SpaceId == spaceId && item.Start <= day && item.End >= day)
            {
                return item.CompanyId;
            }
        }

        return null;
    }

    // ---------- Office rentals ----------

    private static void CreateRentals(AppDbContext db, List<Venue> venues, List<Company> companies)
    {
        var nova = companies[0];
        var atlas = companies[1];
        var pera = companies[2];
        var mavi = companies[3];
        var kuzey = companies[4];
        var ege = companies[5];

        AddRental(db, FindVenue(venues, "leventoffice"), "Executive Office B", FindUser(atlas, "nazlikaraca@atlasconsulting.com"),
            today.AddDays(-130), 2, true);
        AddRental(db, FindVenue(venues, "modaoffice"), "Private Office", FindUser(nova, "emreozturk@novasoftware.com"),
            today.AddDays(-40), 3, true);
        AddRental(db, FindVenue(venues, "zorluoffice"), "Executive Office 2", FindUser(nova, "bariskilic@novasoftware.com"),
            today.AddDays(-20), 3, true);
        AddRental(db, FindVenue(venues, "laraoffice"), "Studio Office", FindUser(pera, "keremgunes@peradesign.com"),
            today.AddDays(-15), 1, false);
        AddRental(db, FindVenue(venues, "alsancakoffice"), "Studio Office", FindUser(ege, "tunaergin@egemarketing.com"),
            today.AddDays(5), 2, true);
        AddRental(db, FindVenue(venues, "ortahisaroffice"), "Office 1", FindUser(kuzey, "esrakocak@kuzeyenergy.com"),
            today.AddDays(-70), 1, false);
        AddRental(db, FindVenue(venues, "ostimoffice"), "Office 2", FindUser(mavi, "muratpolat@mavilogistics.com"),
            today.AddDays(-50), 1, true);
        AddRental(db, FindVenue(venues, "palandokenoffice"), "Office B", FindUser(kuzey, "yusufakin@kuzeyenergy.com"),
            today.AddDays(-100), 6, true);

        // Cancelled in time, so the whole amount was refunded
        var cancelled = AddRental(db, FindVenue(venues, "ikuoffice"), "Private Office 2", FindUser(nova, "gizemsen@novasoftware.com"),
            today.AddDays(10), 1, false);
        CancelBooking(db, cancelled, cancelled.ChargedAmount, "Cancelled by the customer.", now.AddDays(-1));
    }

    private static Booking AddRental(AppDbContext db, Venue venue, string officeName, User user, DateOnly startDate, int months, bool paidByCompany)
    {
        var office = venue.Spaces.First(s => s.Name == officeName);
        var membership = memberships[user.Id];
        var amount = office.MonthlyPrice!.Value * months;
        var startAt = TurkeyTime.ToUtc(startDate, 0);
        var endDate = SubscriptionMonth.GetEndDate(startDate, months);
        var createdAt = startAt.AddDays(-random.Next(2, 6));
        if (createdAt > now)
        {
            createdAt = now.AddDays(-2);
        }

        var card = paidByCompany ? companyCards[membership.CompanyId] : personalCards[user.Id];
        var booking = new Booking
        {
            SpaceId = office.Id,
            VenueId = venue.Id,
            UserId = user.Id,
            StartAt = startAt,
            EndAt = TurkeyTime.ToUtc(endDate.AddDays(1), 0),
            RentalMonths = months,
            MonthlyPrice = office.MonthlyPrice,
            ChargedAmount = amount,
            PaymentMethodId = card.Id,
            CompanyId = paidByCompany ? membership.CompanyId : null,
            PaidByCompany = paidByCompany,
            CommissionRate = bookingRate,
            CommissionAmount = PaymentMath.Commission(amount, bookingRate),
            CreatedAt = createdAt
        };
        AddBookingAndPayment(db, booking, user.Id);
        if (paidByCompany)
        {
            AddSpending(user.Id, createdAt, amount);
        }

        // Daily check-ins on the last open days of the rental
        var lastDay = endDate < today ? endDate : today;
        var firstDay = lastDay.AddDays(-14) > startDate ? lastDay.AddDays(-14) : startDate;
        for (var day = firstDay; day <= lastDay; day = day.AddDays(1))
        {
            var hours = GetOpenHours(venue, day);
            if (hours is null || random.Next(100) < 25)
            {
                continue;
            }

            var inHour = Math.Max(hours.Value.Open, 9);
            var outHour = Math.Min(hours.Value.Close, inHour + random.Next(6, 10));
            if (outHour <= inHour)
            {
                continue;
            }

            var checkInAt = TurkeyTime.ToUtc(day, inHour).AddMinutes(random.Next(0, 50));
            var checkOutAt = TurkeyTime.ToUtc(day, outHour).AddMinutes(-random.Next(0, 40));
            if (checkInAt > now)
            {
                continue;
            }

            MarkTime(userTimes, user.Id, checkInAt, checkOutAt);
            AddCheckIn(db, booking, venue, checkInAt, checkOutAt, null);
        }

        return booking;
    }

    // ---------- Bookings ----------

    // Bookings that are going on right now at the venues open 24 hours
    private static void CreateNowBookings(AppDbContext db, List<Venue> venues)
    {
        var hour = TurkeyTime.Now.Hour;
        var startHour = Math.Max(0, hour - 2);
        var endHour = Math.Min(24, hour + 2);
        var scenarios = new (string Venue, string Email, int Breaks, bool OnBreak)[]
        {
            ("kizilayoffice", "mertkurt@user.com", 0, false),
            ("maslakoffice", "ecepolat@user.com", 1, true),
            ("konyaaltioffice", "canyilmaz@user.com", 1, false),
            ("maslakoffice", "zeynepkaya@user.com", 2, false),
            ("kizilayoffice", "burakcelik@user.com", 1, true)
        };

        foreach (var scenario in scenarios)
        {
            var venue = FindVenue(venues, scenario.Venue);
            var user = customers.First(u => u.Email == scenario.Email);
            var desk = venue.Spaces.First(s => s.Type == SpaceType.Desk && s.Status == SpaceStatus.Active
                && !IsBusy(spaceTimes, s.Id, TurkeyTime.ToUtc(today, startHour), TurkeyTime.ToUtc(today, endHour)));
            var booking = CreateBooking(db, venue, desk, user, today, startHour, endHour - startHour, now.AddHours(-20), null, null, 0, personalCards[user.Id], false);

            var checkInAt = booking.StartAt.AddMinutes(random.Next(0, 10));
            if (checkInAt > now)
            {
                checkInAt = now.AddMinutes(-1);
            }

            var checkIn = StartCheckIn(db, booking, venue, checkInAt, null);
            var breakStart = checkInAt.AddMinutes(20);
            for (var i = 0; i < scenario.Breaks; i++)
            {
                var breakEnd = breakStart.AddMinutes(15);
                if (breakEnd > now.AddMinutes(-5))
                {
                    break;
                }

                AddBreak(db, checkIn, breakStart, breakEnd);
                breakStart = breakEnd.AddMinutes(20);
            }

            if (scenario.OnBreak && now.AddMinutes(-15) > checkInAt)
            {
                checkIn.BreakStartedAt = now.AddMinutes(-random.Next(3, 15));
                AddActivity(db, checkIn, BookingActivityType.BreakStarted, null, null, checkIn.BreakStartedAt.Value);
            }

            checkedInBookings.Add(booking);
        }

        // Mert also has a meeting later today at Maslak
        if (endHour + 2 <= 24)
        {
            var maslak = FindVenue(venues, "maslakoffice");
            var mert = customers.First(u => u.Email == "mertkurt@user.com");
            var room = maslak.Spaces.First(s => s.Name == "Sprint Room");
            CreateBooking(db, maslak, room, mert, today, endHour, 2, now.AddDays(-1), null, null, 0, personalCards[mert.Id], false);
        }
    }

    private static void GenerateBookings(AppDbContext db, List<Venue> venues)
    {
        foreach (var venue in venues)
        {
            if (venue.PublishedAt is null)
            {
                continue;
            }

            var firstDay = DateOnly.FromDateTime(TurkeyTime.ToLocal(venue.PublishedAt.Value));
            if (firstDay < today.AddDays(-HistoryDays))
            {
                firstDay = today.AddDays(-HistoryDays);
            }

            for (var day = firstDay; day <= venueLastDays[venue.Id]; day = day.AddDays(1))
            {
                var hours = GetOpenHours(venue, day);
                if (hours is null)
                {
                    continue;
                }

                var count = GetBookingCount(venue, day);
                for (var i = 0; i < count; i++)
                {
                    TryAddBooking(db, venue, day, hours.Value.Open, hours.Value.Close);
                }
            }
        }
    }

    private static int GetBookingCount(Venue venue, DateOnly day)
    {
        var count = venuePopularity[venue.Id] switch
        {
            3 => random.Next(3, 7),
            2 => random.Next(1, 4),
            _ => random.Next(0, 3)
        };

        if (day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday)
        {
            count = count / 2;
        }

        // Fewer bookings the further the day is in the future
        if (day > today)
        {
            var daysAhead = day.DayNumber - today.DayNumber;
            count = (int)Math.Round(count * (FutureDays + 5 - daysAhead) / (double)(FutureDays + 5));
        }

        return count;
    }

    private static void TryAddBooking(AppDbContext db, Venue venue, DateOnly day, int open, int close)
    {
        var user = PickUser(venue, day);
        if (user is null)
        {
            return;
        }

        CompanyMembership? membership = null;
        if (memberships.TryGetValue(user.Id, out var found) && IsMemberOn(found, day))
        {
            membership = found;
        }

        var subscription = membership is null ? null : FindSubscription(membership.CompanyId, venue.Id, day);
        var rooms = venue.Spaces.Where(s => s.Type == SpaceType.MeetingRoom && s.Status == SpaceStatus.Active).ToList();
        var isMeeting = rooms.Count > 0 && random.Next(100) < (subscription is not null && subscription.MeetingRoomHoursPerMonth > 0 ? 50 : 28);

        // Most bookings are during the day, also at the 24 hour venues
        var firstHour = close - open == 24 && random.Next(100) < 90 ? 7 : open;
        var lastHour = close - open == 24 && random.Next(100) < 90 ? 23 : close;

        int hours;
        Space? space;
        if (isMeeting)
        {
            space = rooms[random.Next(rooms.Count)];
            if (space.Access == CustomerAccess.CorporateOnly && subscription is null)
            {
                return;
            }

            hours = random.Next(1, Math.Min(space.MaxBookingHours ?? 4, 4) + 1);
        }
        else
        {
            hours = random.Next(100) < 35 ? random.Next(6, 10) : random.Next(2, 6);
            space = null;
        }

        hours = Math.Min(hours, lastHour - firstHour);
        if (hours < 1)
        {
            return;
        }

        var startHour = random.Next(firstHour, lastHour - hours + 1);
        var startAt = TurkeyTime.ToUtc(day, startHour);
        var endAt = TurkeyTime.ToUtc(day, startHour + hours);
        if (IsBusy(userTimes, user.Id, startAt, endAt))
        {
            return;
        }

        var hasReservedDesk = false;
        if (space is null)
        {
            space = PickDesk(venue, day, startAt, endAt, membership?.CompanyId, hours);
            if (space is null)
            {
                return;
            }

            hasReservedDesk = subscription is not null && GetReservingCompany(space.Id, day) == membership!.CompanyId;
        }
        else if (IsBusy(spaceTimes, space.Id, startAt, endAt))
        {
            return;
        }

        var createdAt = startAt.AddHours(-random.Next(3, 24 * 12));
        if (createdAt > now)
        {
            createdAt = now.AddHours(-random.Next(1, 48));
        }

        if (createdAt < user.CreatedAt || createdAt < venue.PublishedAt)
        {
            return;
        }

        // Who pays: the company package first, then the company card or the user's own card
        Company? company = null;
        var coveredHours = 0;
        if (subscription is not null)
        {
            company = companiesById[membership!.CompanyId];
            coveredHours = hasReservedDesk ? hours : (isMeeting ? Math.Min(hours, GetHoursLeft(subscription, day)) : 0);
        }
        else if (membership is not null && random.Next(100) < 55)
        {
            company = companiesById[membership.CompanyId];
        }

        PaymentMethod? card = null;
        var amount = space.HourlyPrice * (hours - coveredHours);
        if (company is not null && amount > 0)
        {
            var companyCard = companyCards[company.Id];
            if (IsCardValidOn(companyCard, createdAt) && amount <= GetLimitLeft(membership!, createdAt))
            {
                card = companyCard;
            }
            else
            {
                // The company can't pay, so the user pays everything with their own card
                company = null;
                subscription = null;
                coveredHours = 0;
            }
        }

        if (company is null)
        {
            subscription = null;
            coveredHours = 0;
            if (!personalCards.TryGetValue(user.Id, out card))
            {
                return;
            }
        }

        var booking = CreateBooking(db, venue, space, user, day, startHour, hours, createdAt, company, subscription, coveredHours, card);
        if (booking.Status == BookingStatus.Cancelled || booking.StartAt > now)
        {
            return;
        }

        if (space.Type == SpaceType.Desk && random.Next(100) < 4)
        {
            AddMove(db, venue, booking, space);
        }

        AddBookingCheckIns(db, venue, booking);
    }

    private static Booking CreateBooking(AppDbContext db, Venue venue, Space space, User user, DateOnly day, int startHour, int hours,
        DateTime createdAt, Company? company, Subscription? subscription, int coveredHours, PaymentMethod? card, bool canCancel = true)
    {
        var amount = space.HourlyPrice * (hours - coveredHours);
        var booking = new Booking
        {
            SpaceId = space.Id,
            VenueId = venue.Id,
            UserId = user.Id,
            StartAt = TurkeyTime.ToUtc(day, startHour),
            EndAt = TurkeyTime.ToUtc(day, startHour + hours),
            HourlyPrice = space.HourlyPrice,
            TotalHours = hours,
            CoveredHours = coveredHours,
            ChargedAmount = amount,
            PaymentMethodId = amount > 0 ? card?.Id : null,
            CompanyId = company?.Id,
            SubscriptionId = subscription?.Id,
            PaidByCompany = company is not null,
            CommissionRate = bookingRate,
            CommissionAmount = PaymentMath.Commission(amount, bookingRate),
            CreatedAt = createdAt
        };
        if (booking.StartAt <= now)
        {
            booking.ReminderSentAt = booking.StartAt.AddHours(-2) > createdAt ? booking.StartAt.AddHours(-2) : createdAt;
        }

        AddBookingAndPayment(db, booking, user.Id);

        // About one in twelve bookings is cancelled before it starts
        if (canCancel && random.Next(100) < 8 && TryCancel(db, venue, booking))
        {
            if (company is not null)
            {
                AddSpending(user.Id, createdAt, booking.ChargedAmount - booking.RefundedAmount);
            }

            return booking;
        }

        MarkTime(spaceTimes, space.Id, booking.StartAt, booking.EndAt);
        MarkTime(userTimes, user.Id, booking.StartAt, booking.EndAt);
        if (company is not null)
        {
            AddSpending(user.Id, createdAt, amount);
        }

        if (subscription is not null && space.Type == SpaceType.MeetingRoom && coveredHours > 0)
        {
            var key = HoursKey(subscription, day);
            usedPackageHours[key] = usedPackageHours.GetValueOrDefault(key) + coveredHours;
        }

        return booking;
    }

    private static void AddBookingAndPayment(AppDbContext db, Booking booking, Guid payerId)
    {
        db.Bookings.Add(booking);
        bookings.Add(booking);
        if (booking.ChargedAmount <= 0)
        {
            return;
        }

        var payment = new Payment
        {
            Type = PaymentType.Booking,
            Status = PaymentStatus.Succeeded,
            Amount = booking.ChargedAmount,
            CommissionAmount = booking.CommissionAmount,
            PaymentMethodId = booking.PaymentMethodId,
            PayerUserId = payerId,
            CompanyId = booking.CompanyId,
            VenueId = booking.VenueId,
            BookingId = booking.Id,
            ProviderReference = "ch_" + Guid.NewGuid().ToString("N"),
            CreatedAt = booking.CreatedAt
        };
        db.Payments.Add(payment);
        bookingPayments[booking.Id] = payment;
    }

    // Free, late or by the venue; returns false when the cancel time would be in the future
    private static bool TryCancel(AppDbContext db, Venue venue, Booking booking)
    {
        var deadline = TurkeyTime.FreeCancellationDeadline(booking.StartAt, venue.FreeCancellationHours);
        var roll = random.Next(100);

        if (roll < 20)
        {
            var cancelledAt = RandomTime(booking.CreatedAt, booking.StartAt.AddHours(-1));
            if (cancelledAt > now)
            {
                return false;
            }

            var reasons = new[]
            {
                "The air conditioning is broken in this area.",
                "Water damage after the storm.",
                "The space is closed for a private event.",
                "Electricity works in the building."
            };
            CancelBooking(db, booking, booking.ChargedAmount, $"Cancelled by the venue: {reasons[random.Next(reasons.Length)]}", cancelledAt);
            return true;
        }

        if (roll < 65 && deadline > booking.CreatedAt.AddMinutes(30))
        {
            var cancelledAt = RandomTime(booking.CreatedAt, deadline);
            if (cancelledAt > now)
            {
                return false;
            }

            CancelBooking(db, booking, booking.ChargedAmount, "Cancelled by the customer.", cancelledAt);
            return true;
        }

        var lateFrom = deadline > booking.CreatedAt ? deadline : booking.CreatedAt;
        var lateCancelledAt = RandomTime(lateFrom, booking.StartAt.AddMinutes(-10));
        if (lateCancelledAt > now || lateCancelledAt <= booking.CreatedAt)
        {
            return false;
        }

        var refund = PaymentMath.Percent(booking.ChargedAmount, venue.LateCancellationRefundPercent);
        CancelBooking(db, booking, refund, "Cancelled by the customer.", lateCancelledAt);
        return true;
    }

    // Cancels a booking and saves the refund payment, like BookingService does
    private static void CancelBooking(AppDbContext db, Booking booking, decimal refund, string reason, DateTime cancelledAt)
    {
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = cancelledAt;
        booking.CancelReason = reason;
        booking.RefundedAmount = refund;
        booking.ReminderSentAt = null;

        if (refund <= 0 || booking.ChargedAmount <= 0)
        {
            return;
        }

        var payment = bookingPayments[booking.Id];
        db.Payments.Add(new Payment
        {
            Type = PaymentType.Refund,
            Status = PaymentStatus.Succeeded,
            Amount = refund,
            CommissionAmount = PaymentMath.Share(payment.CommissionAmount, refund, payment.Amount),
            PaymentMethodId = payment.PaymentMethodId,
            PayerUserId = payment.PayerUserId,
            CompanyId = payment.CompanyId,
            VenueId = payment.VenueId,
            BookingId = booking.Id,
            OriginalPaymentId = payment.Id,
            ProviderReference = "re_" + Guid.NewGuid().ToString("N"),
            CreatedAt = cancelledAt
        });
    }

    // Users from the venue's city and members of a subscribed company come more often
    private static User? PickUser(Venue venue, DateOnly day)
    {
        var weights = new List<int>();
        var total = 0;
        foreach (var user in customers)
        {
            var weight = 1;
            if (homeCities[user.Id] == venue.City)
            {
                weight = 6;
            }

            if (memberships.TryGetValue(user.Id, out var membership) && IsMemberOn(membership, day)
                && FindSubscription(membership.CompanyId, venue.Id, day) is not null)
            {
                weight = 14;
            }

            weights.Add(weight);
            total += weight;
        }

        var pick = random.Next(total);
        for (var i = 0; i < customers.Count; i++)
        {
            pick -= weights[i];
            if (pick < 0)
            {
                return customers[i];
            }
        }

        return null;
    }

    private static bool IsMemberOn(CompanyMembership membership, DateOnly day)
    {
        var start = DateOnly.FromDateTime(TurkeyTime.ToLocal(membership.StartedAt));
        var end = membership.EndedAt is null ? DateOnly.MaxValue : DateOnly.FromDateTime(TurkeyTime.ToLocal(membership.EndedAt.Value));
        return start <= day && day < end;
    }

    // The first free desk of a random zone; the company's own reserved desk comes first
    private static Space? PickDesk(Venue venue, DateOnly day, DateTime startAt, DateTime endAt, Guid? companyId, int hours)
    {
        var zones = venue.Zones.Where(z => z.Spaces.Any(s => s.Type == SpaceType.Desk)).ToList();
        if (zones.Count == 0)
        {
            return null;
        }

        var zone = zones[random.Next(zones.Count)];
        var desks = zone.Spaces
            .Where(s => s.Type == SpaceType.Desk && s.Status == SpaceStatus.Active && s.MinBookingHours <= hours)
            .OrderByDescending(s => companyId is not null && GetReservingCompany(s.Id, day) == companyId)
            .ToList();

        foreach (var desk in desks)
        {
            var reservedBy = GetReservingCompany(desk.Id, day);
            if (reservedBy is not null && reservedBy != companyId)
            {
                continue;
            }

            if (!IsBusy(spaceTimes, desk.Id, startAt, endAt))
            {
                return desk;
            }
        }

        return null;
    }

    private static int GetHoursLeft(Subscription subscription, DateOnly day)
    {
        return Math.Max(0, subscription.MeetingRoomHoursPerMonth - usedPackageHours.GetValueOrDefault(HoursKey(subscription, day)));
    }

    private static string HoursKey(Subscription subscription, DateOnly day)
    {
        return $"{subscription.Id}:{SubscriptionMonth.Index(subscription.StartDate, day)}";
    }

    private static decimal GetLimitLeft(CompanyMembership membership, DateTime at)
    {
        if (membership.MonthlySpendingLimit is null)
        {
            return decimal.MaxValue;
        }

        var spent = memberSpending.GetValueOrDefault(SpendingKey(membership.UserId, at));
        return membership.MonthlySpendingLimit.Value - spent;
    }

    private static void AddSpending(Guid userId, DateTime at, decimal amount)
    {
        var key = SpendingKey(userId, at);
        memberSpending[key] = memberSpending.GetValueOrDefault(key) + amount;
    }

    private static string SpendingKey(Guid userId, DateTime at)
    {
        var local = TurkeyTime.ToLocal(at);
        return $"{userId}:{local.Year}-{local.Month}";
    }

    private static bool IsCardValidOn(PaymentMethod card, DateTime at)
    {
        var local = TurkeyTime.ToLocal(at);
        return card.ExpYear > local.Year || (card.ExpYear == local.Year && card.ExpMonth >= local.Month);
    }

    // Staff moved the booking to this desk from another desk of the zone
    private static void AddMove(AppDbContext db, Venue venue, Booking booking, Space desk)
    {
        var team = venueTeams[venue.Id];
        var other = desk.Zone!.Spaces.FirstOrDefault(s => s.Type == SpaceType.Desk && s.Id != desk.Id);
        if (team.Count == 0 || other is null)
        {
            return;
        }

        booking.TransferredFromSpaceId = other.Id;
        var movedAt = RandomTime(booking.CreatedAt, booking.StartAt);
        db.BookingActivities.Add(new BookingActivity
        {
            BookingId = booking.Id,
            Type = BookingActivityType.Moved,
            StaffUserId = team[random.Next(team.Count)].Id,
            Note = $"{other.Name} → {desk.Name}",
            CreatedAt = movedAt
        });
        movedBookings.Add(booking);
    }

    // ---------- Check-ins ----------

    // Different visits: on time or late, with breaks, checked out by hand or automatically, or never came
    private static void AddBookingCheckIns(AppDbContext db, Venue venue, Booking booking)
    {
        if (random.Next(100) < 12)
        {
            return;
        }

        var checkInAt = random.Next(100) < 75
            ? booking.StartAt.AddMinutes(-random.Next(0, 15))
            : booking.StartAt.AddMinutes(random.Next(5, 40));
        if (checkInAt > now)
        {
            return;
        }

        var team = venueTeams[venue.Id];
        var staff = team.Count > 0 && random.Next(100) < 12 ? team[random.Next(team.Count)] : null;
        var checkIn = StartCheckIn(db, booking, venue, checkInAt, staff);
        checkedInBookings.Add(booking);

        var lastTime = checkInAt;
        var breakCount = booking.TotalHours < 2 ? 0 : random.Next(100) switch
        {
            < 45 => 0,
            < 80 => 1,
            _ => 2
        };

        for (var i = 0; i < breakCount; i++)
        {
            var breakStart = lastTime.AddMinutes(random.Next(40, 120));
            var breakEnd = breakStart.AddMinutes(random.Next(10, 46));
            if (breakEnd >= booking.EndAt.AddMinutes(-10))
            {
                break;
            }

            if (breakStart > now)
            {
                break;
            }

            if (breakEnd > now)
            {
                // Still on the break right now
                checkIn.BreakStartedAt = breakStart;
                AddActivity(db, checkIn, BookingActivityType.BreakStarted, venueKiosks[venue.Id].Id, null, breakStart);
                return;
            }

            AddBreak(db, checkIn, breakStart, breakEnd);
            lastTime = breakEnd;
        }

        if (booking.EndAt <= now)
        {
            if (random.Next(100) < 30)
            {
                CheckOut(db, checkIn, booking.EndAt, true);
            }
            else
            {
                var checkOutAt = booking.EndAt.AddMinutes(-random.Next(0, 45));
                CheckOut(db, checkIn, checkOutAt > lastTime ? checkOutAt : lastTime.AddMinutes(5), false);
            }
        }
        else if (random.Next(100) < 10 && now > lastTime.AddMinutes(10))
        {
            // Left early, the booking is still going on
            CheckOut(db, checkIn, RandomTime(lastTime.AddMinutes(5), now), false);
        }
    }

    private static CheckIn StartCheckIn(AppDbContext db, Booking booking, Venue venue, DateTime checkInAt, User? staff)
    {
        var checkIn = new CheckIn
        {
            VenueId = venue.Id,
            UserId = booking.UserId,
            KioskDeviceId = venueKiosks[venue.Id].Id,
            BookingId = booking.Id,
            CompanyId = booking.CompanyId,
            CheckedInAt = checkInAt,
            CreatedAt = checkInAt
        };
        db.CheckIns.Add(checkIn);
        AddActivity(db, checkIn, BookingActivityType.CheckedIn, checkIn.KioskDeviceId, staff?.Id, checkInAt);
        return checkIn;
    }

    // A whole visit of a rental day
    private static void AddCheckIn(AppDbContext db, Booking booking, Venue venue, DateTime checkInAt, DateTime checkOutAt, User? staff)
    {
        var checkIn = StartCheckIn(db, booking, venue, checkInAt, staff);
        var breakStart = checkInAt.AddMinutes(random.Next(120, 240));
        var breakEnd = breakStart.AddMinutes(random.Next(20, 61));
        if (breakEnd < checkOutAt && breakEnd < now)
        {
            AddBreak(db, checkIn, breakStart, breakEnd);
        }

        if (checkOutAt <= now)
        {
            CheckOut(db, checkIn, checkOutAt, false);
        }
    }

    private static void AddBreak(AppDbContext db, CheckIn checkIn, DateTime breakStart, DateTime breakEnd)
    {
        var minutes = (int)(breakEnd - breakStart).TotalMinutes;
        checkIn.TotalBreakMinutes += minutes;
        AddActivity(db, checkIn, BookingActivityType.BreakStarted, checkIn.KioskDeviceId, null, breakStart);
        AddActivity(db, checkIn, BookingActivityType.BreakEnded, checkIn.KioskDeviceId, null, breakEnd, $"{minutes} min");
    }

    private static void CheckOut(AppDbContext db, CheckIn checkIn, DateTime at, bool auto)
    {
        checkIn.CheckedOutAt = at;
        checkIn.AutoCheckedOut = auto;
        AddActivity(db, checkIn, auto ? BookingActivityType.AutoCheckedOut : BookingActivityType.CheckedOut,
            auto ? null : checkIn.KioskDeviceId, null, at);
    }

    private static void AddActivity(AppDbContext db, CheckIn checkIn, BookingActivityType type, Guid? kioskId, Guid? staffId,
        DateTime at, string? note = null)
    {
        if (checkIn.BookingId is null)
        {
            return;
        }

        db.BookingActivities.Add(new BookingActivity
        {
            BookingId = checkIn.BookingId.Value,
            Type = type,
            KioskDeviceId = kioskId,
            StaffUserId = staffId,
            Note = note,
            CreatedAt = at
        });
    }

    // Members with reserved desks also check in without a booking, based on the subscription
    private static void CreateSubscriptionCheckIns(AppDbContext db, List<Venue> venues)
    {
        foreach (var subscription in subscriptions.Where(s => s.DeskCount > 0))
        {
            var venue = venues.First(v => v.Id == subscription.VenueId);
            var members = customers.Where(u => memberships.TryGetValue(u.Id, out var m) && m.CompanyId == subscription.CompanyId).ToList();
            var firstDay = subscription.StartDate > today.AddDays(-60) ? subscription.StartDate : today.AddDays(-60);
            var lastDay = subscriptionLastDays[subscription.Id] < today ? subscriptionLastDays[subscription.Id] : today;

            for (var day = firstDay; day <= lastDay; day = day.AddDays(1))
            {
                var hours = GetOpenHours(venue, day);
                if (hours is null || random.Next(100) < 50)
                {
                    continue;
                }

                var user = members[random.Next(members.Count)];
                if (!IsMemberOn(memberships[user.Id], day))
                {
                    continue;
                }

                var open = Math.Max(hours.Value.Open, 8);
                var close = Math.Min(hours.Value.Close, 22);
                if (close - open < 4)
                {
                    continue;
                }

                var checkInAt = TurkeyTime.ToUtc(day, open + random.Next(0, 2)).AddMinutes(random.Next(0, 50));
                var checkOutAt = checkInAt.AddHours(random.Next(3, 8));
                var closesAt = TurkeyTime.ToUtc(day, close);
                if (checkOutAt > closesAt)
                {
                    checkOutAt = closesAt;
                }

                if (checkInAt > now || IsBusy(userTimes, user.Id, checkInAt, checkOutAt))
                {
                    continue;
                }

                MarkTime(userTimes, user.Id, checkInAt, checkOutAt);
                var checkIn = new CheckIn
                {
                    VenueId = venue.Id,
                    UserId = user.Id,
                    KioskDeviceId = venueKiosks[venue.Id].Id,
                    SubscriptionId = subscription.Id,
                    CompanyId = subscription.CompanyId,
                    CheckedInAt = checkInAt,
                    TotalBreakMinutes = random.Next(100) < 50 ? random.Next(15, 60) : 0,
                    CreatedAt = checkInAt
                };

                // Past visits are closed; the venue's closing time checks out the forgotten ones
                if (checkOutAt <= now)
                {
                    checkIn.CheckedOutAt = checkOutAt;
                    checkIn.AutoCheckedOut = checkOutAt == closesAt;
                }
                else
                {
                    checkIn.TotalBreakMinutes = 0;
                }

                db.CheckIns.Add(checkIn);
            }
        }
    }

    // ---------- Reviews, notifications, applications, invitations ----------

    private static void CreateReviews(AppDbContext db)
    {
        var comments = new (int Rating, string? Comment)[]
        {
            (5, "Quiet floor, fast Wi-Fi and the QR check-in takes two seconds. I come here three times a week now."),
            (4, "The meeting room was clean and the screen worked well. The coffee machine was empty in the afternoon."),
            (5, "Great location and friendly staff. Booking by the hour is perfect for freelancers."),
            (3, "Good desk but it got noisy after lunch."),
            (5, null),
            (4, "Comfortable chairs and lots of daylight. Parking is a bit hard."),
            (5, "Our team uses the company package here. Everyone books on their own, very easy."),
            (2, "The air conditioning was too cold and nobody could change it."),
            (4, null),
            (5, "The view is amazing and the staff helped me with the printer."),
            (3, "Wi-Fi dropped two times during my call."),
            (4, "Clean kitchen and good tea. I would like more power sockets."),
            (5, "Perfect for a full day of focus work."),
            (1, "My desk was not ready when I arrived and I had to wait 20 minutes."),
            (4, "Nice meeting room, the whiteboard markers were dry though."),
            (5, "I took a break at the cafe next door and came back with the kiosk in seconds."),
            (3, null),
            (4, "Good value for the price."),
            (5, "Friendly community and a calm atmosphere.")
        };

        foreach (var booking in checkedInBookings.Where(b => b.RentalMonths is null && b.EndAt <= now))
        {
            if (random.Next(100) >= 30)
            {
                continue;
            }

            var createdAt = booking.EndAt.AddHours(random.Next(1, 96));
            if (createdAt > now)
            {
                continue;
            }

            var review = comments[random.Next(comments.Length)];
            db.VenueReviews.Add(new VenueReview
            {
                BookingId = booking.Id,
                VenueId = booking.VenueId,
                UserId = booking.UserId,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = createdAt
            });
        }
    }

    // Notifications of the last two weeks; older ones are read
    private static void CreateNotifications(AppDbContext db, List<Venue> venues)
    {
        var from = now.AddDays(-14);
        foreach (var booking in bookings.Where(b => b.CreatedAt >= from))
        {
            var venue = venues.First(v => v.Id == booking.VenueId);
            var space = venue.Spaces.First(s => s.Id == booking.SpaceId);
            var start = TurkeyTime.ToLocal(booking.StartAt);
            var end = TurkeyTime.ToLocal(booking.EndAt);
            var when = booking.RentalMonths is null
                ? $"on {start:dd.MM.yyyy}, {start:HH}:00-{(end.Hour == 0 ? 24 : end.Hour):00}:00"
                : $"from {start:dd.MM.yyyy} to {end.AddDays(-1):dd.MM.yyyy}";
            var paidBy = booking.CompanyId is null ? "" : $" Paid by {companiesById[booking.CompanyId.Value].Name}.";
            AddNotification(db, booking.UserId, "Booking confirmed", $"{space.Name} at {venue.Name} {when}.{paidBy}", booking.CreatedAt);

            if (booking.CancelledAt is not null)
            {
                var title = booking.CancelReason!.StartsWith("Cancelled by the venue") ? "Booking cancelled by the venue" : "Booking cancelled";
                AddNotification(db, booking.UserId, title,
                    $"{space.Name} at {venue.Name} on {start:dd.MM.yyyy}. ₺{booking.RefundedAmount:N2} will be refunded.", booking.CancelledAt.Value);
            }
        }

        foreach (var booking in movedBookings.Where(b => b.CreatedAt >= from))
        {
            var venue = venues.First(v => v.Id == booking.VenueId);
            var oldSpace = venue.Spaces.First(s => s.Id == booking.TransferredFromSpaceId);
            var newSpace = venue.Spaces.First(s => s.Id == booking.SpaceId);
            var start = TurkeyTime.ToLocal(booking.StartAt);
            AddNotification(db, booking.UserId, "Your booking was moved",
                $"{oldSpace.Name} → {newSpace.Name} at {venue.Name} on {start:dd.MM.yyyy HH:mm}.", booking.CreatedAt.AddHours(1));
        }

        foreach (var subscription in subscriptions)
        {
            var company = companiesById[subscription.CompanyId];
            var venue = venues.First(v => v.Id == subscription.VenueId);
            var adminId = CompanyAdmin(company).Id;
            var dates = $"{subscription.StartDate:dd.MM.yyyy} - {subscription.EndDate:dd.MM.yyyy}";
            if (subscription.Status == SubscriptionStatus.GracePeriod)
            {
                AddNotification(db, adminId, "Subscription payment failed",
                    $"{subscription.PackageName} at {venue.Name}: The company has no valid card. We will try again daily until {subscription.GraceUntil:dd.MM.yyyy}.",
                    TurkeyTime.ToUtc(subscription.StartDate, 3));
            }
            else if (subscription.Status == SubscriptionStatus.Scheduled)
            {
                AddNotification(db, adminId, "Package changed", $"{subscription.PackageName} at {venue.Name} starts on {subscription.StartDate:dd.MM.yyyy}.",
                    subscription.CreatedAt);
            }
            else if (subscription.PreviousSubscriptionId is not null && subscription.Status == SubscriptionStatus.Active
                && subscriptions.First(s => s.Id == subscription.PreviousSubscriptionId).Status == SubscriptionStatus.Cancelled)
            {
                var old = subscriptions.First(s => s.Id == subscription.PreviousSubscriptionId);
                AddNotification(db, adminId, "Package changed", $"{old.PackageName} → {subscription.PackageName} at {venue.Name}, {dates}.",
                    subscription.CreatedAt);
                var manager = venueTeams[venue.Id][0];
                AddNotification(db, manager.Id, "Subscriber changed package", $"{company.Name}: {old.PackageName} → {subscription.PackageName}, {dates}.",
                    subscription.CreatedAt);
            }
            else if (subscription.Status == SubscriptionStatus.Active)
            {
                AddNotification(db, adminId, "Subscription started", $"{subscription.PackageName} at {venue.Name}, {dates}.", subscription.CreatedAt);
                var manager = venueTeams[venue.Id][0];
                AddNotification(db, manager.Id, "New subscriber", $"{company.Name} subscribed to {subscription.PackageName}, {dates}.", subscription.CreatedAt);
            }
        }
    }

    private static void AddNotification(AppDbContext db, Guid userId, string title, string message, DateTime createdAt)
    {
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            IsRead = createdAt < now.AddDays(-3),
            CreatedAt = createdAt
        });
    }

    // The approved application of every venue, and a few that are still open
    private static void CreateApplications(AppDbContext db, List<Venue> venues)
    {
        foreach (var venue in venues)
        {
            var application = CreateApplication(venueTeams[venue.Id][0], venue.Name, venue.Description, venue.Address, venue.City, venue.District,
                venue.Phone, venue.Email, venue.Latitude, venue.Longitude, venue.Amenities.ToList(), venue.CreatedAt.AddDays(-4));
            application.SharedDeskCount = venue.Spaces.Count(s => s.Type == SpaceType.Desk);
            application.MeetingRoomCount = venue.Spaces.Count(s => s.Type == SpaceType.MeetingRoom);
            application.PrivateOfficeCount = venue.Spaces.Count(s => s.Type == SpaceType.PrivateOffice);
            application.Status = ApplicationStatus.Approved;
            application.ReviewedAt = venue.CreatedAt;
            application.ReviewedById = admin?.Id;
            application.VenueId = venue.Id;
            application.PhotoUrls = CopyVenuePhotos(venues.IndexOf(venue), $"applications/{application.Id}");
            db.VenueApplications.Add(application);
        }

        var ali = customers.First(u => u.Email == "alisahin@user.com");
        var pending = CreateApplication(ali, "Beşiktaş Corner Office", "A small corner office near the Beşiktaş fish market with eight desks and one meeting room.",
            "Sinanpaşa Mah. Şair Nefi Sok. No:4", "İstanbul", "Beşiktaş", "0212 258 04 04", "info@besiktascorner.com", 41.0430, 29.0050,
            PickAmenities("Wi-Fi", "Coffee & Tea", "Air Conditioning"), now.AddDays(-2));
        pending.SharedDeskCount = 8;
        pending.MeetingRoomCount = 1;
        pending.Status = ApplicationStatus.Pending;
        pending.PhotoUrls = CopySpacePhoto("meeting-", $"applications/{pending.Id}").Concat(CopySpacePhoto("desk-", $"applications/{pending.Id}")).ToList();
        db.VenueApplications.Add(pending);

        var elif = customers.First(u => u.Email == "elifdemir@user.com");
        var revision = CreateApplication(elif, "Moda Garden Office", "A garden office in Moda with six desks.",
            "Osmanağa Mah. Söğütlüçeşme Cad. No:70", "İstanbul", "Kadıköy", "0216 330 70 70", "info@modagarden.com", 40.9900, 29.0280,
            PickAmenities("Wi-Fi", "Kitchen"), now.AddDays(-9));
        revision.SharedDeskCount = 6;
        revision.Status = ApplicationStatus.RevisionRequested;
        revision.ReviewNote = "Please add photos of the desks and write the real opening hours in the description.";
        revision.ReviewedAt = now.AddDays(-7);
        revision.ReviewedById = admin?.Id;
        revision.PhotoUrls = CopySpacePhoto("desk-", $"applications/{revision.Id}");
        db.VenueApplications.Add(revision);

        var hakan = customers.First(u => u.Email == "hakanturan@user.com");
        var rejected = CreateApplication(hakan, "Kuşadası Beach Office", "Desks on the beach in Kuşadası during the summer.",
            "Türkmen Mah. Atatürk Bulvarı No:1", "Aydın", "Kuşadası", "0256 614 01 01", "info@kusadasibeach.com", 37.8600, 27.2600,
            PickAmenities("Wi-Fi"), now.AddDays(-30));
        rejected.SharedDeskCount = 20;
        rejected.Status = ApplicationStatus.Rejected;
        rejected.ReviewNote = "The address could not be verified and the photos show a hotel lobby.";
        rejected.ReviewedAt = now.AddDays(-27);
        rejected.ReviewedById = admin?.Id;
        rejected.PhotoUrls = CopySpacePhoto("desk-", $"applications/{rejected.Id}");
        db.VenueApplications.Add(rejected);

        var buse = customers.First(u => u.Email == "buseerdogan@user.com");
        var draft = CreateApplication(buse, "Side Old Town Office", "Not finished yet.",
            "Side Mah. Liman Cad. No:12", "Antalya", "Manavgat", "0242 753 12 12", "info@sideoffice.com", 36.7670, 31.3890,
            PickAmenities("Wi-Fi"), now.AddDays(-1));
        draft.Status = ApplicationStatus.Draft;
        draft.SubmittedAt = null;
        db.VenueApplications.Add(draft);
    }

    // Amenities by name; DbSeeder adds them before this seeder runs
    private static List<Amenity> PickAmenities(params string[] names)
    {
        return names.Select(name => amenitiesByName[name]).ToList();
    }

    private static VenueApplication CreateApplication(User applicant, string name, string description, string address, string city,
        string district, string phone, string email, double? latitude, double? longitude, List<Amenity> amenities, DateTime submittedAt)
    {
        return new VenueApplication
        {
            ApplicantId = applicant.Id,
            Name = name,
            Description = description,
            Address = address,
            City = city,
            District = district,
            Phone = phone,
            Email = email,
            Latitude = latitude,
            Longitude = longitude,
            Amenities = amenities.ToList(),
            SubmittedAt = submittedAt,
            CreatedAt = submittedAt.AddDays(-1)
        };
    }

    private static void CreateInvitations(AppDbContext db, List<Venue> venues, List<Company> companies)
    {
        var nova = companies[0];
        var atlas = companies[1];
        var pera = companies[2];
        var ege = companies[5];

        AddInvitation(db, nova, "buseerdogan@user.com", 3000, InvitationStatus.Pending, now.AddDays(-1));
        AddInvitation(db, ege, "kemalaksoy@user.com", 1500, InvitationStatus.Pending, now.AddHours(-5));
        AddInvitation(db, atlas, "selinyildiz@user.com", 4500, InvitationStatus.Rejected, now.AddDays(-20));
        AddInvitation(db, pera, "aysearslan@user.com", null, InvitationStatus.Expired, now.AddDays(-40));
        AddInvitation(db, nova, "gizemsen@novasoftware.com", 3000, InvitationStatus.Accepted, nova.CreatedAt.AddDays(10));
        AddInvitation(db, atlas, "newhire@atlasconsulting.com", 2400, InvitationStatus.Cancelled, now.AddDays(-12));

        var moda = FindVenue(venues, "modaoffice");
        var lara = FindVenue(venues, "laraoffice");
        var zorlu = FindVenue(venues, "zorluoffice");
        AddStaffInvitation(db, moda, "onurkoc@user.com", InvitationStatus.Pending, now.AddDays(-1));
        AddStaffInvitation(db, lara, "staff3@laraoffice.com", InvitationStatus.Pending, now.AddDays(-2));
        AddStaffInvitation(db, zorlu, "damlaaydin@user.com", InvitationStatus.Expired, now.AddDays(-30));
        AddStaffInvitation(db, zorlu, "staff2@zorluoffice.com", InvitationStatus.Accepted, zorlu.CreatedAt);
    }

    private static void AddInvitation(AppDbContext db, Company company, string email, decimal? limit, InvitationStatus status, DateTime createdAt)
    {
        db.Invitations.Add(new Invitation
        {
            CompanyId = company.Id,
            InvitedById = CompanyAdmin(company).Id,
            Email = email,
            MonthlySpendingLimit = limit,
            Status = status,
            ExpiresAt = createdAt.AddDays(7),
            RespondedAt = status == InvitationStatus.Pending || status == InvitationStatus.Expired ? null : createdAt.AddDays(1),
            CreatedAt = createdAt
        });
    }

    private static void AddStaffInvitation(AppDbContext db, Venue venue, string email, InvitationStatus status, DateTime createdAt)
    {
        db.StaffInvitations.Add(new StaffInvitation
        {
            VenueId = venue.Id,
            InvitedById = venueTeams[venue.Id][0].Id,
            Email = email,
            Status = status,
            ExpiresAt = createdAt.AddDays(7),
            RespondedAt = status == InvitationStatus.Accepted ? createdAt.AddDays(1) : null,
            CreatedAt = createdAt
        });
    }

    private static void CreateContactMessages(AppDbContext db)
    {
        var mert = customers.First(u => u.Email == "mertkurt@user.com");
        AddContactMessage(db, mert, "Mert Kurt", mert.Email, "Invoice for my bookings", ContactUserType.Individual,
            "Hello, can I get one invoice for all my bookings of last month?", now.AddDays(-2), false);
        AddContactMessage(db, null, "Okan Er", "okan.er@example.com", "Listing my venue", ContactUserType.VenueOwner,
            "I have a coworking space in Eskişehir with 30 desks. How can I list it on CoWorkingHub?", now.AddDays(-5), false);
        AddContactMessage(db, null, "Leyla Sönmez", "leyla@example.com", "Company package question", ContactUserType.Company,
            "We are a team of 12 people. Can we use one package at two venues?", now.AddDays(-9), true);
        AddContactMessage(db, null, "Cenk Arı", "cenk.ari@example.com", "Check-in problem", ContactUserType.Individual,
            "The QR code on the kiosk did not work for me this morning at Kızılay Office.", now.AddDays(-1), false);
        AddContactMessage(db, null, "Pelin Demirel", "pelin.demirel@example.com", "Partnership", ContactUserType.Company,
            "We would like to offer your venues to our employees. Who can I talk to?", now.AddDays(-20), true);
    }

    private static void AddContactMessage(AppDbContext db, User? user, string fullName, string email, string subject, ContactUserType type,
        string message, DateTime createdAt, bool isRead)
    {
        db.ContactMessages.Add(new ContactMessage
        {
            UserId = user?.Id,
            FullName = fullName,
            Email = email,
            Phone = user?.Phone,
            Subject = subject,
            UserType = type,
            Message = message,
            CreatedAt = createdAt,
            ReadAt = isRead ? createdAt.AddHours(5) : null
        });
    }

    // ---------- Helpers ----------

    // Opening and closing hour of the day; 24 means midnight; null when closed
    private static (int Open, int Close)? GetOpenHours(Venue venue, DateOnly day)
    {
        var hour = venue.WorkingHours.First(h => h.DayOfWeek == day.DayOfWeek);
        if (hour.IsClosed)
        {
            return null;
        }

        return (hour.OpenTime.Hour, WorkingHourTime.ToHour(hour.CloseTime));
    }

    private static bool IsBusy(Dictionary<Guid, List<(DateTime Start, DateTime End)>> times, Guid id, DateTime start, DateTime end)
    {
        if (!times.TryGetValue(id, out var list))
        {
            return false;
        }

        foreach (var item in list)
        {
            if (item.Start < end && item.End > start)
            {
                return true;
            }
        }

        return false;
    }

    private static void MarkTime(Dictionary<Guid, List<(DateTime Start, DateTime End)>> times, Guid id, DateTime start, DateTime end)
    {
        if (!times.TryGetValue(id, out var list))
        {
            list = new List<(DateTime Start, DateTime End)>();
            times[id] = list;
        }

        list.Add((start, end));
    }

    private static DateTime RandomTime(DateTime from, DateTime to)
    {
        if (to <= from)
        {
            return from;
        }

        var minutes = (int)(to - from).TotalMinutes;
        return from.AddMinutes(random.Next(0, minutes + 1));
    }

    // Three photos from the shared set in Data/SeedPhotos/venues; venues next to each other get different covers
    private static List<string> CopyVenuePhotos(int venueIndex, string folder)
    {
        var urls = new List<string>();
        var directory = Path.Combine(photoFolder, "venues");
        if (!Directory.Exists(directory))
        {
            return urls;
        }

        var photos = Directory.GetFiles(directory, "venue-*.jpg").Order().ToList();
        var count = Math.Min(3, photos.Count);
        for (var i = 0; i < count; i++)
        {
            var url = CopyPhoto(photos[(venueIndex * 3 + i) % photos.Count], folder);
            if (url is not null)
            {
                urls.Add(url);
            }
        }

        return urls;
    }

    // Desk, meeting room and office photos come from a shared set, used in turn
    private static List<string> CopySpacePhoto(string prefix, string folder)
    {
        var directory = Path.Combine(photoFolder, "spaces");
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var photos = Directory.GetFiles(directory, prefix + "*.jpg").Order().ToList();
        if (photos.Count == 0)
        {
            return [];
        }

        var counter = photoCounters.GetValueOrDefault(prefix);
        var url = CopyPhoto(photos[counter % photos.Count], folder);
        photoCounters[prefix] = counter + 1;
        return url is null ? [] : [url];
    }

    private static string? CopyPhoto(string source, string folder)
    {
        if (!File.Exists(source))
        {
            return null;
        }

        var directory = Path.Combine(uploadsRoot, folder);
        Directory.CreateDirectory(directory);
        var fileName = Guid.NewGuid().ToString("N") + ".jpg";
        File.Copy(source, Path.Combine(directory, fileName));
        return $"/uploads/{folder}/{fileName}";
    }
}
