using System.Collections.Generic;
using PROG6212_VC_ST10257779.Models;

namespace PROG6212_VC_ST10257779.Services
{
    public interface IClaimRepository
    {
        List<Lecturer> GetLecturers();
        List<Claim> GetClaims();
        List<Approval> GetApprovals();
        List<SupportDocument> GetDocuments();

        Claim? FindClaim(int id);

        void AddClaim(Claim c);
        void UpdateClaim(Claim c);

        void UpdateApproval(Approval a);
        List<Approval> GetApprovalsForClaim(int claimId);

        Lecturer? FindLecturerByName(string fullName);
        Lecturer UpsertLecturer(string fullName, string? email = null, string? staffNo = null);
    }
}
