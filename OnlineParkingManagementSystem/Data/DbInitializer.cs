using OnlineParkingManagementSystem.Models;

namespace OnlineParkingManagementSystem.Data
{
    public static class DbInitializer
    {
        public static void Initialize(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. Seed / Update Admin Account
            var existingAdmin = context.Admins.FirstOrDefault(a => a.Email == "admin@example.com");
            if (existingAdmin != null)
            {
                existingAdmin.Email = "admin@gmail.com";
            }
            else if (!context.Admins.Any(a => a.Email == "admin@gmail.com"))
            {
                context.Admins.Add(new Admin
                {
                    Name = "System Administrator",
                    Email = "admin@gmail.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    CreatedAt = DateTime.Now
                });
            }

            // 2. Seed / Update Ticket Checker Account
            var existingChecker = context.TicketCheckers.FirstOrDefault(tc => tc.Email == "checker@example.com");
            if (existingChecker != null)
            {
                existingChecker.Email = "checker@gmail.com";
            }
            else if (!context.TicketCheckers.Any(tc => tc.Email == "checker@gmail.com"))
            {
                context.TicketCheckers.Add(new TicketChecker
                {
                    Name = "Security Guard / Ticket Checker",
                    Email = "checker@gmail.com",
                    MobileNumber = "9988776655",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Checker@123"),
                    IsActive = true,
                    CreatedAt = DateTime.Now
                });
            }

            // 3. Seed / Update Sample Customer Account
            var existingOldUser = context.Users.FirstOrDefault(u => u.Email == "user@example.com");
            if (existingOldUser != null)
            {
                existingOldUser.Email = "user@gmail.com";
                context.SaveChanges();
            }

            User? sampleUser = context.Users.FirstOrDefault(u => u.Email == "user@gmail.com");
            if (sampleUser == null)
            {
                sampleUser = new User
                {
                    Name = "Sample Customer",
                    Email = "user@gmail.com",
                    MobileNumber = "9876543210",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("User@123"),
                    CreatedAt = DateTime.Now
                };
                context.Users.Add(sampleUser);
                context.SaveChanges();
            }

            context.SaveChanges();

            // 4. Seed Comprehensive Parking Slots (Car, Bike, SUV, EV)
            if (!context.ParkingSlots.Any())
            {
                var slots = new List<ParkingSlot>
                {
                    new ParkingSlot { SlotNumber = "A-01", VehicleType = "Car", HourlyRate = 50.00m, Status = "Available", LocationFloor = "Ground Floor - Section A" },
                    new ParkingSlot { SlotNumber = "A-02", VehicleType = "Car", HourlyRate = 50.00m, Status = "Available", LocationFloor = "Ground Floor - Section A" },
                    new ParkingSlot { SlotNumber = "A-03", VehicleType = "Car", HourlyRate = 50.00m, Status = "Available", LocationFloor = "Ground Floor - Section A" },
                    new ParkingSlot { SlotNumber = "A-04", VehicleType = "Car", HourlyRate = 50.00m, Status = "Available", LocationFloor = "Ground Floor - Section A" },
                    new ParkingSlot { SlotNumber = "B-01", VehicleType = "Bike", HourlyRate = 20.00m, Status = "Available", LocationFloor = "Ground Floor - Section B" },
                    new ParkingSlot { SlotNumber = "B-02", VehicleType = "Bike", HourlyRate = 20.00m, Status = "Available", LocationFloor = "Ground Floor - Section B" },
                    new ParkingSlot { SlotNumber = "B-03", VehicleType = "Bike", HourlyRate = 20.00m, Status = "Available", LocationFloor = "Ground Floor - Section B" },
                    new ParkingSlot { SlotNumber = "C-01", VehicleType = "SUV", HourlyRate = 80.00m, Status = "Available", LocationFloor = "First Floor - Premium" },
                    new ParkingSlot { SlotNumber = "C-02", VehicleType = "SUV", HourlyRate = 80.00m, Status = "Available", LocationFloor = "First Floor - Premium" },
                    new ParkingSlot { SlotNumber = "D-01", VehicleType = "Car", HourlyRate = 60.00m, Status = "Available", LocationFloor = "Basement - EV Charging Bay" },
                    new ParkingSlot { SlotNumber = "D-02", VehicleType = "Car", HourlyRate = 60.00m, Status = "Available", LocationFloor = "Basement - EV Charging Bay" }
                };

                context.ParkingSlots.AddRange(slots);
                context.SaveChanges();
            }

            // 5. Seed Sample Bookings, Payments, and Tickets (if none exist)
            if (!context.Bookings.Any())
            {
                var slotA2 = context.ParkingSlots.FirstOrDefault(s => s.SlotNumber == "A-02");
                var slotB1 = context.ParkingSlots.FirstOrDefault(s => s.SlotNumber == "B-01");
                var slotA3 = context.ParkingSlots.FirstOrDefault(s => s.SlotNumber == "A-03");

                var today = DateTime.Today;

                // Sample 1: Active inside parking (Parked in Bay A-02)
                if (slotA2 != null)
                {
                    slotA2.Status = "Occupied";
                    var booking1 = new Booking
                    {
                        UserId = sampleUser.UserId,
                        SlotId = slotA2.SlotId,
                        VehicleNumber = "MH-12-AB-1234",
                        VehicleType = "Car",
                        BookingDate = today,
                        EntryTime = today.AddHours(10),
                        ExitTime = today.AddHours(13),
                        DurationHours = 3,
                        TotalAmount = 150.00m,
                        BookingStatus = "Confirmed",
                        PaymentStatus = "Success",
                        CreatedAt = today.AddHours(9)
                    };
                    context.Bookings.Add(booking1);
                    context.SaveChanges();

                    var payment1 = new Payment
                    {
                        BookingId = booking1.BookingId,
                        RazorpayOrderId = "order_sim_" + Guid.NewGuid().ToString("N")[..14],
                        RazorpayPaymentId = "pay_sim_" + Guid.NewGuid().ToString("N")[..14],
                        Amount = 150.00m,
                        Currency = "INR",
                        PaymentStatus = "Success",
                        PaymentDate = today.AddHours(9).AddMinutes(10)
                    };
                    context.Payments.Add(payment1);

                    var ticket1 = new Ticket
                    {
                        BookingId = booking1.BookingId,
                        TicketNumber = $"TKT-{today:yyyyMMdd}-{booking1.BookingId:D4}",
                        GeneratedAt = today.AddHours(9).AddMinutes(11),
                        IsVehicleEntered = true,
                        VehicleEnteredAt = today.AddHours(10).AddMinutes(5),
                        IsVehicleExited = false,
                        CheckedBy = "Security Guard / Ticket Checker"
                    };
                    context.Tickets.Add(ticket1);
                }

                // Sample 2: Upcoming arrival today (Reserved in Bay B-01)
                if (slotB1 != null)
                {
                    slotB1.Status = "Booked";
                    var booking2 = new Booking
                    {
                        UserId = sampleUser.UserId,
                        SlotId = slotB1.SlotId,
                        VehicleNumber = "MH-14-CC-5678",
                        VehicleType = "Bike",
                        BookingDate = today,
                        EntryTime = today.AddHours(15),
                        ExitTime = today.AddHours(18),
                        DurationHours = 3,
                        TotalAmount = 60.00m,
                        BookingStatus = "Confirmed",
                        PaymentStatus = "Success",
                        CreatedAt = today.AddHours(11)
                    };
                    context.Bookings.Add(booking2);
                    context.SaveChanges();

                    var payment2 = new Payment
                    {
                        BookingId = booking2.BookingId,
                        RazorpayOrderId = "order_sim_" + Guid.NewGuid().ToString("N")[..14],
                        RazorpayPaymentId = "pay_sim_" + Guid.NewGuid().ToString("N")[..14],
                        Amount = 60.00m,
                        Currency = "INR",
                        PaymentStatus = "Success",
                        PaymentDate = today.AddHours(11).AddMinutes(5)
                    };
                    context.Payments.Add(payment2);

                    var ticket2 = new Ticket
                    {
                        BookingId = booking2.BookingId,
                        TicketNumber = $"TKT-{today:yyyyMMdd}-{booking2.BookingId:D4}",
                        GeneratedAt = today.AddHours(11).AddMinutes(6),
                        IsVehicleEntered = false,
                        IsVehicleExited = false
                    };
                    context.Tickets.Add(ticket2);
                }

                // Sample 3: Completed past reservation yesterday (Slot A-03)
                if (slotA3 != null)
                {
                    var yesterday = today.AddDays(-1);
                    var booking3 = new Booking
                    {
                        UserId = sampleUser.UserId,
                        SlotId = slotA3.SlotId,
                        VehicleNumber = "DL-01-XY-9999",
                        VehicleType = "Car",
                        BookingDate = yesterday,
                        EntryTime = yesterday.AddHours(14),
                        ExitTime = yesterday.AddHours(17),
                        DurationHours = 3,
                        TotalAmount = 150.00m,
                        BookingStatus = "Completed",
                        PaymentStatus = "Success",
                        CreatedAt = yesterday.AddHours(13)
                    };
                    context.Bookings.Add(booking3);
                    context.SaveChanges();

                    var payment3 = new Payment
                    {
                        BookingId = booking3.BookingId,
                        RazorpayOrderId = "order_sim_" + Guid.NewGuid().ToString("N")[..14],
                        RazorpayPaymentId = "pay_sim_" + Guid.NewGuid().ToString("N")[..14],
                        Amount = 150.00m,
                        Currency = "INR",
                        PaymentStatus = "Success",
                        PaymentDate = yesterday.AddHours(13).AddMinutes(12)
                    };
                    context.Payments.Add(payment3);

                    var ticket3 = new Ticket
                    {
                        BookingId = booking3.BookingId,
                        TicketNumber = $"TKT-{yesterday:yyyyMMdd}-{booking3.BookingId:D4}",
                        GeneratedAt = yesterday.AddHours(13).AddMinutes(13),
                        IsVehicleEntered = true,
                        VehicleEnteredAt = yesterday.AddHours(14).AddMinutes(2),
                        IsVehicleExited = true,
                        VehicleExitedAt = yesterday.AddHours(16).AddMinutes(58),
                        CheckedBy = "Security Guard / Ticket Checker"
                    };
                    context.Tickets.Add(ticket3);
                }

                context.SaveChanges();
            }

            context.SaveChanges();
        }
    }
}
