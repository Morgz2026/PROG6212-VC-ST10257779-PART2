using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PROG6212_VC_ST10257779.Models;
using PROG6212_VC_ST10257779.Services;
using PROG6212_VC_ST10257779.ViewModels;

namespace PROG6212_VC_ST10257779.Controllers
{
    [Authorize(Roles = "Lecturer")]
    public class ClaimsController : Controller
    {
        private readonly IClaimRepository _repo;
        public ClaimsController(IClaimRepository repo) => _repo = repo;

        [AllowAnonymous]
        public IActionResult Index()
        {
            var data =
                from c in _repo.GetClaims()
                join l in _repo.GetLecturers() on c.LecturerId equals l.Id
                orderby c.SubmittedAt descending
                select new { c.Id, Lecturer = l.FullName, c.Year, c.Month, c.HoursWorked, c.HourlyRate, c.Amount, c.Status };
            return View(data.ToList());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new ClaimForm
            {
                Year = DateTime.Now.Year,
                Month = DateTime.Now.Month
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ClaimForm vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var lecturer = _repo.FindLecturerByName(vm.LecturerName)
                         ?? _repo.UpsertLecturer(vm.LecturerName);

            var claim = new Claim
            {
                LecturerId = lecturer.Id,
                Year = vm.Year,
                Month = vm.Month,
                HoursWorked = vm.HoursWorked,
                HourlyRate = vm.HourlyRate,
                Status = ClaimStatus.Submitted
            };
            _repo.AddClaim(claim);

            TempData["Success"] = "Claim submitted and saved to JSON.";
            return RedirectToAction(nameof(Index));
        }

        [AllowAnonymous]
        public IActionResult Details(int id)
        {
            var claim = _repo.FindClaim(id);
            if (claim == null) return NotFound();

            var lecturer = _repo.GetLecturers().First(l => l.Id == claim.LecturerId);
            ViewBag.Lecturer = lecturer;
            ViewBag.Documents = _repo.GetDocuments().Where(d => d.ClaimId == id).ToList();
            ViewBag.Approvals = _repo.GetApprovalsForClaim(id);
            return View(claim);
        }
    }
}
