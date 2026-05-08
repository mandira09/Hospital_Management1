using Hospital_Management.Data;
using Hospital_Management.DTOs;
using Hospital_Management.Models;
using Hospital_Management.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Security.Claims;

namespace Hospital_Management.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/billing")]
    public class BillingController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly LoggerService _logger;

        public BillingController(AppDbContext context, LoggerService logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult CreateBill(BillingDto dto)
        {
            var stopwatch = Stopwatch.StartNew();
            var username = User.FindFirst(ClaimTypes.Name)?.Value ?? "Admin";

            var bill = new Billing
            {
                AppointmentId = dto.AppointmentId,
                Amount = dto.Amount,
                PaymentStatus = "Pending",
                CreatedBy = username,
                CreatedAt = DateTime.Now
            };

            _context.Billings.Add(bill);
            _context.SaveChanges();
            stopwatch.Stop();

            _logger.Log(
        username,
        "Created Bill",
        stopwatch.ElapsedMilliseconds
    );
            return Ok(bill);
        }

        [HttpPost("payment")]
        [Authorize(Roles = "Admin")]
        public IActionResult Pay(int billId)
        {
            var stopwatch = Stopwatch.StartNew();

            var username = User.FindFirst(ClaimTypes.Name)?.Value ?? "Admin";

            var bill = _context.Billings.Find(billId);

            if (bill == null)
                return NotFound("Bill not found");

            bill.PaymentStatus = "Paid";

            bill.UpdatedBy = username;
            bill.UpdatedAt = DateTime.Now;

            _context.SaveChanges();

            stopwatch.Stop();

             
            _logger.Log(
                username,
                "Bill Payment Completed",
                stopwatch.ElapsedMilliseconds
            );

            return Ok("Payment Successful");
        }

        [HttpGet("{patientId}")]
        [Authorize(Roles = "Admin,Patient")]
        public IActionResult GetBills(int patientId)
        {
            var stopwatch = Stopwatch.StartNew();

            var username = User.FindFirst(ClaimTypes.Name)?.Value ?? "Admin";

            // 🔥 ADMIN CAN VIEW ANY BILLS
            if (!User.IsInRole("Admin"))
            {
                var uIdClaim = User.FindFirst("UId")?.Value;

                if (uIdClaim == null)
                    return Unauthorized("UId not found in token");

                int uId = int.Parse(uIdClaim);

                // 🔥 Patient can view only own bills
                if (patientId != uId)
                {
                    return Unauthorized("You can view only your own bills");
                }
            }

            var bills = _context.Billings
                .Where(b => _context.Appointments
                    .Any(a =>
                        a.AppointmentId == b.AppointmentId &&
                        a.PatientId == patientId))
                .ToList();

            stopwatch.Stop();

            _logger.Log(
                username,
                "Viewed Patient Bills",
                stopwatch.ElapsedMilliseconds
            );

            return Ok(bills);
        }
    }
}
