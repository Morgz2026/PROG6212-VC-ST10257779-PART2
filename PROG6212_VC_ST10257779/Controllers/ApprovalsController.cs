using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PROG6212_VC_ST10257779.Models;
using PROG6212_VC_ST10257779.Services;

namespace PROG6212_VC_ST10257779.Controllers
{
    [Authorize(Roles = "ProgrammeCoordinator,AcademicManager")]
    public class ApprovalsController : Controller
    {
        private readonly IClaimRepository _repo;
        public ApprovalsController(IClaimRepository repo) => _repo = repo;

        [HttpGet]
        public IActionResult Index()
        {
            var view = from a in _repo.GetApprovals()
                       join c in _repo.GetClaims() on a.ClaimId equals c.Id
                       join l in _repo.GetLecturers() on c.LecturerId equals l.Id
                       orderby c.Id
                       select new { a.Id, a.ClaimId, Lecturer = l.FullName, a.Role, a.Status, c.Amount };
            return View(view.ToList());
        }

        [Authorize(Roles = "AcademicManager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Approve(int id, string? comment = null)
        {
            var approval = _repo.GetApprovals().FirstOrDefault(a => a.Id == id);
            if (approval == null) return NotFound();

            approval.Status = ApprovalStatus.Approved;
            approval.Comment = comment;
            approval.ActionedAt = DateTime.UtcNow;
            _repo.UpdateApproval(approval);

            var claim = _repo.FindClaim(approval.ClaimId)!;
            if (_repo.GetApprovalsForClaim(claim.Id).All(a => a.Status == ApprovalStatus.Approved))
                claim.Status = ClaimStatus.Approved;
            else
                claim.Status = ClaimStatus.Verified;
            _repo.UpdateClaim(claim);

            TempData["Message"] = $"Approval {id} set to APPROVED";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "AcademicManager")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reject(int id, string? comment = null)
        {
            var approval = _repo.GetApprovals().FirstOrDefault(a => a.Id == id);
            if (approval == null) return NotFound();

            approval.Status = ApprovalStatus.Rejected;
            approval.Comment = comment;
            approval.ActionedAt = DateTime.UtcNow;
            _repo.UpdateApproval(approval);

            var claim = _repo.FindClaim(approval.ClaimId)!;
            claim.Status = ClaimStatus.Rejected;
            _repo.UpdateClaim(claim);

            TempData["Message"] = $"Approval {id} set to REJECTED";
            return RedirectToAction(nameof(Index));
        }
    }
}
