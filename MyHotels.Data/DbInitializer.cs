using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyHotels.Data.Constants;
using MyHotels.Data.Entities;
using MyHotels.Data.Identity;

namespace MyHotels.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, string? seedImagesPath = null)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        await SeedRolesAsync(roleManager);
        var activeClient = await SeedUsersAsync(userManager, context);
        await SeedCatalogAndReservationsAsync(context, activeClient, seedImagesPath);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roles = [Roles.Admin, Roles.Employee, Roles.Client];

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to create role '{role}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
                }
            }
        }
    }

    private static async Task<ApplicationUser> SeedUsersAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context)
    {
        await EnsureUserAsync(
            userManager,
            email: "admin@myhotels.com",
            password: "Admin123!",
            firstName: "System",
            lastName: "Administrator",
            role: Roles.Admin,
            status: UserStatus.Active);

        await EnsureUserAsync(
            userManager,
            email: "employee@myhotels.com",
            password: "Employee123!",
            firstName: "Maria",
            lastName: "Silva",
            role: Roles.Employee,
            status: UserStatus.Active);

        var activeClient = await EnsureUserAsync(
            userManager,
            email: "client@myhotels.com",
            password: "Client123!",
            firstName: "Joao",
            lastName: "Costa",
            role: Roles.Client,
            status: UserStatus.Active,
            taxId: "245678901",
            mobilePhone: "912345678");

        if (activeClient.AddressId is null)
        {
            var address = new Address
            {
                Street = "Rua Pedro Nunes 42",
                Locality = "Santo Antonio dos Olivais",
                City = "Coimbra",
                PostalCode = "3030-199",
                Country = "Portugal"
            };

            context.Addresses.Add(address);
            await context.SaveChangesAsync();

            activeClient.AddressId = address.Id;
            await userManager.UpdateAsync(activeClient);
        }

        await EnsureUserAsync(
            userManager,
            email: "pending@myhotels.com",
            password: "Client123!",
            firstName: "Ana",
            lastName: "Pereira",
            role: Roles.Client,
            status: UserStatus.Pending,
            taxId: "265432109",
            mobilePhone: "961234567");

        return activeClient;
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string firstName,
        string lastName,
        string role,
        string status,
        string? taxId = null,
        string? mobilePhone = null)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                TaxId = taxId,
                MobilePhone = mobilePhone,
                Status = status,
                RegisteredAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create user '{email}': {string.Join(", ", createResult.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task SeedCatalogAndReservationsAsync(
        ApplicationDbContext context,
        ApplicationUser activeClient,
        string? seedImagesPath)
    {
        if (await context.Hotels.AnyAsync())
            return;

        // 1. Hotels & Aparthotels
        var lisbonGrand = new Hotel
        {
            Name = "MyHotels Lisbon Grand",
            PropertyType = PropertyTypes.Hotel,
            StarRating = 5,
            Location = "Lisbon, Avenida da Liberdade",
            Description = "Flagship 5-star city hotel with rooftop pool and panoramic Tagus views.",
            ImageFileName = "hotel-lisbon.png",
            Image = LoadImage(seedImagesPath, "hotel-lisbon.png"),
            IsActive = true
        };

        var portoRiverside = new Hotel
        {
            Name = "MyHotels Porto Riverside",
            PropertyType = PropertyTypes.Aparthotel,
            StarRating = 4,
            Location = "Porto, Ribeira",
            Description = "Modern serviced apartments overlooking the Douro riverfront.",
            ImageFileName = "hotel-porto.png",
            Image = LoadImage(seedImagesPath, "hotel-porto.png"),
            IsActive = true
        };

        var algarveSunset = new Hotel
        {
            Name = "MyHotels Algarve Sunset",
            PropertyType = PropertyTypes.Hotel,
            StarRating = 4,
            Location = "Faro, Praia de Faro",
            Description = "Beachfront resort ideal for summer holidays and family getaways.",
            ImageFileName = "hotel-algarve.png",
            Image = LoadImage(seedImagesPath, "hotel-algarve.png"),
            IsActive = true
        };

        var coimbraCentral = new Hotel
        {
            Name = "MyHotels Coimbra Central",
            PropertyType = PropertyTypes.Aparthotel,
            StarRating = 3,
            Location = "Coimbra, Baixa",
            Description = "Comfortable studios and suites steps from the historic university quarter.",
            ImageFileName = "hotel-coimbra.png",
            Image = LoadImage(seedImagesPath, "hotel-coimbra.png"),
            IsActive = true
        };

        context.Hotels.AddRange(lisbonGrand, portoRiverside, algarveSunset, coimbraCentral);

        // 2. Categories
        var standardCat = new Category
        {
            Name = "Standard Room",
            DisplayOrder = 1,
            ImageFileName = "cat-standard.png",
            Image = LoadImage(seedImagesPath, "cat-standard.png"),
            IsActive = true
        };

        var deluxeCat = new Category
        {
            Name = "Deluxe Suite",
            DisplayOrder = 2,
            ImageFileName = "cat-deluxe.png",
            Image = LoadImage(seedImagesPath, "cat-deluxe.png"),
            IsActive = true
        };

        var studioCat = new Category
        {
            Name = "Studio Apartment",
            DisplayOrder = 3,
            ImageFileName = "cat-studio.png",
            Image = LoadImage(seedImagesPath, "cat-studio.png"),
            IsActive = true
        };

        var penthouseCat = new Category
        {
            Name = "Family Penthouse",
            DisplayOrder = 4,
            ImageFileName = "cat-penthouse.png",
            Image = LoadImage(seedImagesPath, "cat-penthouse.png"),
            IsActive = true
        };

        context.Categories.AddRange(standardCat, deluxeCat, studioCat, penthouseCat);

        // 3. Availability Modes
        var roomOnly = new AvailabilityMode { Name = "Room Only", Description = "Accommodation only, flexible dining." };
        var bedAndBreakfast = new AvailabilityMode { Name = "Bed & Breakfast", Description = "Includes daily buffet breakfast." };
        var halfBoard = new AvailabilityMode { Name = "Half-Board", Description = "Includes breakfast and dinner." };
        var allInclusive = new AvailabilityMode { Name = "All-Inclusive", Description = "All meals, snacks, and selected drinks included." };

        context.AvailabilityModes.AddRange(roomOnly, bedAndBreakfast, halfBoard, allInclusive);

        await context.SaveChangesAsync();

        // 4. Accommodations (14 items across all 4 hotels, including 2 non-reservable listings)
        var accommodations = new List<Accommodation>
        {
            // Lisbon Grand
            new()
            {
                Name = "Classic Double Room",
                Description = "Queen-size bed, soundproof windows, espresso machine, and high-speed Wi-Fi.",
                PricePerNight = 145.00m,
                MaxGuests = 2,
                AvailableUnits = 8,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = false,
                IsFeatured = false,
                ImageFileName = "room-lisbon-double.png",
                Image = LoadImage(seedImagesPath, "room-lisbon-double.png"),
                HotelId = lisbonGrand.Id,
                CategoryId = standardCat.Id,
                AvailabilityModeId = bedAndBreakfast.Id
            },
            new()
            {
                Name = "Executive Tagus Suite",
                Description = "Corner suite with private balcony, living lounge, and panoramic city skyline view.",
                PricePerNight = 280.00m,
                MaxGuests = 3,
                AvailableUnits = 4,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = true,
                IsFeatured = true,
                ImageFileName = "room-lisbon-suite.png",
                Image = LoadImage(seedImagesPath, "room-lisbon-suite.png"),
                HotelId = lisbonGrand.Id,
                CategoryId = deluxeCat.Id,
                AvailabilityModeId = halfBoard.Id
            },
            new()
            {
                Name = "Presidential Rooftop Penthouse",
                Description = "Two-bedroom penthouse with private terrace, jacuzzi, and dedicated concierge.",
                PricePerNight = 520.00m,
                MaxGuests = 6,
                AvailableUnits = 2,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = false,
                IsFeatured = true,
                ImageFileName = "room-lisbon-penthouse.png",
                Image = LoadImage(seedImagesPath, "room-lisbon-penthouse.png"),
                HotelId = lisbonGrand.Id,
                CategoryId = penthouseCat.Id,
                AvailabilityModeId = allInclusive.Id
            },
            new()
            {
                Name = "Heritage Garden Room",
                Description = "Quiet courtyard room currently listed for seasonal preview only (not open for booking).",
                PricePerNight = 160.00m,
                MaxGuests = 2,
                AvailableUnits = 0,
                IsActive = true,
                IsAvailableForBooking = false,
                IsPromotion = false,
                IsFeatured = false,
                ImageFileName = "room-lisbon-garden.png",
                Image = LoadImage(seedImagesPath, "room-lisbon-garden.png"),
                HotelId = lisbonGrand.Id,
                CategoryId = standardCat.Id,
                AvailabilityModeId = roomOnly.Id
            },

            // Porto Riverside (Aparthotel)
            new()
            {
                Name = "Douro View Studio",
                Description = "Open-plan studio with full kitchenette, river balcony, and work desk.",
                PricePerNight = 115.00m,
                MaxGuests = 2,
                AvailableUnits = 10,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = true,
                IsFeatured = true,
                ImageFileName = "room-porto-studio.png",
                Image = LoadImage(seedImagesPath, "room-porto-studio.png"),
                HotelId = portoRiverside.Id,
                CategoryId = studioCat.Id,
                AvailabilityModeId = roomOnly.Id
            },
            new()
            {
                Name = "Ribeira One-Bedroom Suite",
                Description = "Separate bedroom and living room with fully equipped kitchen and breakfast delivery.",
                PricePerNight = 175.00m,
                MaxGuests = 4,
                AvailableUnits = 5,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = false,
                IsFeatured = false,
                ImageFileName = "room-porto-suite.png",
                Image = LoadImage(seedImagesPath, "room-porto-suite.png"),
                HotelId = portoRiverside.Id,
                CategoryId = deluxeCat.Id,
                AvailabilityModeId = bedAndBreakfast.Id
            },
            new()
            {
                Name = "Riverfront Family Loft",
                Description = "Duplex apartment for families with dining area, washer-dryer, and two bathrooms.",
                PricePerNight = 240.00m,
                MaxGuests = 5,
                AvailableUnits = 3,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = false,
                IsFeatured = true,
                ImageFileName = "room-porto-loft.png",
                Image = LoadImage(seedImagesPath, "room-porto-loft.png"),
                HotelId = portoRiverside.Id,
                CategoryId = penthouseCat.Id,
                AvailabilityModeId = bedAndBreakfast.Id
            },

            // Algarve Sunset
            new()
            {
                Name = "Atlantic Twin Room",
                Description = "Bright coastal room with two single beds, terrace, and direct pool access.",
                PricePerNight = 125.00m,
                MaxGuests = 2,
                AvailableUnits = 12,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = true,
                IsFeatured = false,
                ImageFileName = "room-algarve-twin.png",
                Image = LoadImage(seedImagesPath, "room-algarve-twin.png"),
                HotelId = algarveSunset.Id,
                CategoryId = standardCat.Id,
                AvailabilityModeId = halfBoard.Id
            },
            new()
            {
                Name = "Oceanfront Sunset Suite",
                Description = "Uninterrupted sea view, king bed, freestanding bathtub, and all-inclusive dining.",
                PricePerNight = 260.00m,
                MaxGuests = 3,
                AvailableUnits = 6,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = true,
                IsFeatured = true,
                ImageFileName = "room-algarve-suite.png",
                Image = LoadImage(seedImagesPath, "room-algarve-suite.png"),
                HotelId = algarveSunset.Id,
                CategoryId = deluxeCat.Id,
                AvailabilityModeId = allInclusive.Id
            },
            new()
            {
                Name = "Beach Club Family Penthouse",
                Description = "Spacious top-floor suite with children's lounge, sun deck, and beach cabanas.",
                PricePerNight = 390.00m,
                MaxGuests = 6,
                AvailableUnits = 2,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = false,
                IsFeatured = true,
                ImageFileName = "room-algarve-penthouse.png",
                Image = LoadImage(seedImagesPath, "room-algarve-penthouse.png"),
                HotelId = algarveSunset.Id,
                CategoryId = penthouseCat.Id,
                AvailabilityModeId = allInclusive.Id
            },
            new()
            {
                Name = "Dune Cabana Showcase",
                Description = "Private beachfront bungalow temporarily closed for winter refurbishment.",
                PricePerNight = 310.00m,
                MaxGuests = 4,
                AvailableUnits = 2,
                IsActive = true,
                IsAvailableForBooking = false,
                IsPromotion = false,
                IsFeatured = false,
                ImageFileName = "room-algarve-cabana.png",
                Image = LoadImage(seedImagesPath, "room-algarve-cabana.png"),
                HotelId = algarveSunset.Id,
                CategoryId = studioCat.Id,
                AvailabilityModeId = halfBoard.Id
            },

            // Coimbra Central (Aparthotel)
            new()
            {
                Name = "University Quarter Standard",
                Description = "Cozy modern room ideal for weekend city breaks and business travelers.",
                PricePerNight = 85.00m,
                MaxGuests = 2,
                AvailableUnits = 9,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = false,
                IsFeatured = false,
                ImageFileName = "room-coimbra-standard.png",
                Image = LoadImage(seedImagesPath, "room-coimbra-standard.png"),
                HotelId = coimbraCentral.Id,
                CategoryId = standardCat.Id,
                AvailabilityModeId = bedAndBreakfast.Id
            },
            new()
            {
                Name = "Mondego Comfort Studio",
                Description = "Self-catering studio apartment with kitchenette, smart TV, and quiet street view.",
                PricePerNight = 98.00m,
                MaxGuests = 2,
                AvailableUnits = 7,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = true,
                IsFeatured = true,
                ImageFileName = "room-coimbra-studio.png",
                Image = LoadImage(seedImagesPath, "room-coimbra-studio.png"),
                HotelId = coimbraCentral.Id,
                CategoryId = studioCat.Id,
                AvailabilityModeId = roomOnly.Id
            },
            new()
            {
                Name = "Academic Deluxe Suite",
                Description = "Spacious suite with lounge area, balcony overlooking the old town, and breakfast.",
                PricePerNight = 140.00m,
                MaxGuests = 3,
                AvailableUnits = 4,
                IsActive = true,
                IsAvailableForBooking = true,
                IsPromotion = false,
                IsFeatured = false,
                ImageFileName = "room-coimbra-suite.png",
                Image = LoadImage(seedImagesPath, "room-coimbra-suite.png"),
                HotelId = coimbraCentral.Id,
                CategoryId = deluxeCat.Id,
                AvailabilityModeId = bedAndBreakfast.Id
            }
        };

        context.Accommodations.AddRange(accommodations);
        await context.SaveChangesAsync();

        // 5. Sample Reservations (single-hotel rule, multiple statuses)
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Reservation 1: Confirmed + Paid, 2 different room types in Lisbon Grand (3 nights)
        var res1CheckIn = today.AddDays(10);
        var res1CheckOut = today.AddDays(13);
        var res1Nights = res1CheckOut.DayNumber - res1CheckIn.DayNumber;
        var lisbonDouble = accommodations[0];
        var lisbonSuite = accommodations[1];

        var reservation1 = new Reservation
        {
            UserId = activeClient.Id,
            HotelId = lisbonGrand.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-2),
            CheckInDate = res1CheckIn,
            CheckOutDate = res1CheckOut,
            Status = ReservationStatus.Confirmed,
            IsPaid = true,
            PaidAt = DateTime.UtcNow.AddDays(-2),
            TotalAmount = ((1 * lisbonDouble.PricePerNight) + (1 * lisbonSuite.PricePerNight)) * res1Nights,
            Items =
            [
                new ReservationItem
                {
                    AccommodationId = lisbonDouble.Id,
                    Quantity = 1,
                    UnitPricePerNight = lisbonDouble.PricePerNight
                },
                new ReservationItem
                {
                    AccommodationId = lisbonSuite.Id,
                    Quantity = 1,
                    UnitPricePerNight = lisbonSuite.PricePerNight
                }
            ]
        };

        // Reservation 2: Pending + Paid, 2 units of Douro View Studio in Porto Riverside (4 nights)
        var res2CheckIn = today.AddDays(20);
        var res2CheckOut = today.AddDays(24);
        var res2Nights = res2CheckOut.DayNumber - res2CheckIn.DayNumber;
        var portoStudio = accommodations[4];

        var reservation2 = new Reservation
        {
            UserId = activeClient.Id,
            HotelId = portoRiverside.Id,
            CreatedAt = DateTime.UtcNow.AddHours(-6),
            CheckInDate = res2CheckIn,
            CheckOutDate = res2CheckOut,
            Status = ReservationStatus.Pending,
            IsPaid = true,
            PaidAt = DateTime.UtcNow.AddHours(-6),
            TotalAmount = (2 * portoStudio.PricePerNight) * res2Nights,
            Items =
            [
                new ReservationItem
                {
                    AccommodationId = portoStudio.Id,
                    Quantity = 2,
                    UnitPricePerNight = portoStudio.PricePerNight
                }
            ]
        };

        // Reservation 3: Dispatched + Paid, Oceanfront Sunset Suite in Algarve Sunset (2 nights)
        var res3CheckIn = today.AddDays(5);
        var res3CheckOut = today.AddDays(7);
        var res3Nights = res3CheckOut.DayNumber - res3CheckIn.DayNumber;
        var algarveSuite = accommodations[8];

        var reservation3 = new Reservation
        {
            UserId = activeClient.Id,
            HotelId = algarveSunset.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-5),
            CheckInDate = res3CheckIn,
            CheckOutDate = res3CheckOut,
            Status = ReservationStatus.Dispatched,
            IsPaid = true,
            PaidAt = DateTime.UtcNow.AddDays(-5),
            DispatchedAt = DateTime.UtcNow.AddDays(-4),
            TotalAmount = (1 * algarveSuite.PricePerNight) * res3Nights,
            Items =
            [
                new ReservationItem
                {
                    AccommodationId = algarveSuite.Id,
                    Quantity = 1,
                    UnitPricePerNight = algarveSuite.PricePerNight
                }
            ]
        };

        context.Reservations.AddRange(reservation1, reservation2, reservation3);

        // 6. Sample Favorites
        context.Favorites.AddRange(
            new Favorite { UserId = activeClient.Id, AccommodationId = lisbonSuite.Id },
            new Favorite { UserId = activeClient.Id, AccommodationId = algarveSuite.Id }
        );

        await context.SaveChangesAsync();
    }

    private static byte[]? LoadImage(string? folderPath, string fileName)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            return null;

        var fullPath = Path.Combine(folderPath, fileName);
        return File.Exists(fullPath) ? File.ReadAllBytes(fullPath) : null;
    }
}