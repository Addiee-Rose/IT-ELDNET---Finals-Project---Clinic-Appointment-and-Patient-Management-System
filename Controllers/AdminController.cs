using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicSystem.Data;
using ClinicSystem.Models;
using ClinicSystem.ViewModels;

namespace ClinicSystem.Controllers
{
    // Only the Administrator can open anything in this controller (ADM-1 to ADM-5).
    [Authorize(Roles = Roles.Admin)]
    public class AdminController : Controller
    {
        private readonly ClinicDbContext _context;
        private readonly IPasswordHasher<UserAccount> _hasher;

        public AdminController(ClinicDbContext context, IPasswordHasher<UserAccount> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        // ---------------- DASHBOARD (ADM-1, ADM-2) ----------------
        public IActionResult Dashboard()
        {
            var vm = new AdminDashboardViewModel
            {
                TotalPatients = _context.Patients.Count(),
                TotalDoctors = _context.Doctors.Count(),
                TotalStaff = _context.StaffMembers.Count(),
                PendingAppointments = _context.Appointments.Count(a => a.Status == AppointmentStatus.Pending),
                ApprovedAppointments = _context.Appointments.Count(a => a.Status == AppointmentStatus.Approved),
                CompletedAppointments = _context.Appointments.Count(a => a.Status == AppointmentStatus.Completed),
                CancelledAppointments = _context.Appointments.Count(a => a.Status == AppointmentStatus.Cancelled)
            };

            vm.AppointmentsPerDoctor = _context.Doctors
                .OrderBy(d => d.FullName)
                .Select(d => new DoctorAppointmentCount
                {
                    DoctorName = d.FullName,
                    Total = _context.Appointments.Count(a => a.DoctorId == d.DoctorId)
                })
                .ToList();

            return View(vm);
        }

        // ---------------- CLINIC STAFF (ADM-3) ----------------

        // READ (list)
        public IActionResult Staff()
        {
            List<ClinicStaff> staff = _context.StaffMembers
                .Include(s => s.User)
                .OrderBy(s => s.FullName)
                .ToList();

            return View(staff);
        }

        // CREATE (show the empty form)
        [HttpGet]
        public IActionResult CreateStaff()
        {
            return View(new StaffCreateViewModel());
        }

        // CREATE (save): creates the login account AND the staff record
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateStaff(StaffCreateViewModel vm)
        {
            if (_context.Users.Any(u => u.Email == vm.Email))
            {
                ModelState.AddModelError("Email", "This email is already used by another account.");
            }

            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            var account = new UserAccount { Email = vm.Email, Role = Roles.Staff };
            account.PasswordHash = _hasher.HashPassword(account, vm.Password);

            var staff = new ClinicStaff
            {
                User = account,
                FullName = vm.FullName,
                Position = vm.Position
            };

            _context.StaffMembers.Add(staff);
            _context.SaveChanges();

            TempData["Success"] = "Staff member added successfully.";
            return RedirectToAction(nameof(Staff));
        }

        // UPDATE (show the form)
        [HttpGet]
        public IActionResult EditStaff(int id)
        {
            ClinicStaff? staff = _context.StaffMembers.Find(id);
            if (staff == null) return NotFound();

            return View(staff);
        }

        // UPDATE (save)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditStaff(int id, ClinicStaff staff)
        {
            if (id != staff.StaffId) return NotFound();

            if (!ModelState.IsValid)
            {
                return View(staff);
            }

            ClinicStaff? existing = _context.StaffMembers.Find(id);
            if (existing == null) return NotFound();

            existing.FullName = staff.FullName;
            existing.Position = staff.Position;
            _context.SaveChanges();

            TempData["Success"] = "Staff member updated successfully.";
            return RedirectToAction(nameof(Staff));
        }

        // DELETE (confirmation page)
        [HttpGet]
        public IActionResult DeleteStaff(int id)
        {
            ClinicStaff? staff = _context.StaffMembers.Find(id);
            if (staff == null) return NotFound();

            return View(staff);
        }

        // DELETE (really delete: the staff record AND the login account)
        [HttpPost, ActionName("DeleteStaff")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteStaffConfirmed(int id)
        {
            ClinicStaff? staff = _context.StaffMembers.Find(id);
            if (staff == null) return NotFound();

            UserAccount? account = _context.Users.Find(staff.UserId);

            _context.StaffMembers.Remove(staff);
            if (account != null) _context.Users.Remove(account);
            _context.SaveChanges();

            TempData["Success"] = "Staff member deleted.";
            return RedirectToAction(nameof(Staff));
        }

        // ---------------- USER ACCOUNTS (ADM-4, ADM-5) ----------------

        // List of all accounts
        public IActionResult Accounts()
        {
            List<UserAccount> accounts = _context.Users
                .OrderBy(u => u.Role)
                .ThenBy(u => u.Email)
                .ToList();

            return View(accounts);
        }

        // Reset password (show the form)
        [HttpGet]
        public IActionResult ResetPassword(int id)
        {
            UserAccount? account = _context.Users.Find(id);
            if (account == null) return NotFound();

            return View(new ResetPasswordViewModel { UserId = account.UserId, Email = account.Email });
        }

        // Reset password (save). The new password is stored as a hash, never as plain text.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetPassword(ResetPasswordViewModel vm)
        {
            UserAccount? account = _context.Users.Find(vm.UserId);
            if (account == null) return NotFound();

            if (!ModelState.IsValid)
            {
                vm.Email = account.Email;
                return View(vm);
            }

            account.PasswordHash = _hasher.HashPassword(account, vm.NewPassword);
            _context.SaveChanges();

            TempData["Success"] = "Password reset for " + account.Email + ".";
            return RedirectToAction(nameof(Accounts));
        }
    }
}
