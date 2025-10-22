using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using PROG6212_VC_ST10257779.Models;

namespace PROG6212_VC_ST10257779.Services
{
    public class JsonClaimRepository : IClaimRepository
    {
        private readonly string _base;
        private readonly JsonSerializerOptions _opts = new JsonSerializerOptions { WriteIndented = true };
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1,1);

        private string L => Path.Combine(_base, "lecturers.json");
        private string C => Path.Combine(_base, "claims.json");
        private string A => Path.Combine(_base, "approvals.json");
        private string D => Path.Combine(_base, "documents.json");

        public JsonClaimRepository(string basePath)
        {
            _base = basePath;
            Directory.CreateDirectory(_base);
            if (!File.Exists(L))
            {
                var lecturers = new List<Lecturer>
                {
                    new Lecturer{ Id=1, StaffNo="L0001", FirstName="Ayesha", LastName="Pillay", Email="ayesha.pillay@example.edu", Department="Computer Science"},
                    new Lecturer{ Id=2, StaffNo="L0002", FirstName="Johan",  LastName="Steyn",  Email="johan.steyn@example.edu",  Department="Information Systems"},
                    new Lecturer{ Id=3, StaffNo="L0003", FirstName="Naledi", LastName="Mokoena",Email="naledi.mokoena@example.edu",Department="Mathematics"}
                };
                File.WriteAllText(L, JsonSerializer.Serialize(lecturers, _opts));
            }
            if (!File.Exists(C)) File.WriteAllText(C, "[]");
            if (!File.Exists(A)) File.WriteAllText(A, "[]");
            if (!File.Exists(D)) File.WriteAllText(D, "[]");
        }

        private static List<T> Read<T>(string path)
        {
            using var fs = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return JsonSerializer.Deserialize<List<T>>(fs) ?? new List<T>();
        }

        private static void Write<T>(string path, List<T> items, JsonSerializerOptions opts)
        {
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(items, opts));
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }

        public List<Lecturer> GetLecturers() => Read<Lecturer>(L);
        public List<Claim> GetClaims() => Read<Claim>(C);
        public List<Approval> GetApprovals() => Read<Approval>(A);
        public List<SupportDocument> GetDocuments() => Read<SupportDocument>(D);

        public Claim? FindClaim(int id) => GetClaims().FirstOrDefault(x => x.Id == id);

        public void AddClaim(Claim c)
        {
            _lock.Wait();
            try
            {
                var claims = GetClaims();
                c.Id = (claims.LastOrDefault()?.Id ?? 0) + 1;
                claims.Add(c);
                Write(C, claims, _opts);

                var approvals = GetApprovals();
                var nextA = (approvals.LastOrDefault()?.Id ?? 0) + 1;
                approvals.Add(new Approval{ Id = nextA++, ClaimId=c.Id, Role=ApproverRole.ProgrammeCoordinator });
                approvals.Add(new Approval{ Id = nextA++, ClaimId=c.Id, Role=ApproverRole.AcademicManager });
                Write(A, approvals, _opts);
            }
            finally { _lock.Release(); }
        }

        public void UpdateClaim(Claim c)
        {
            _lock.Wait();
            try
            {
                var claims = GetClaims();
                var idx = claims.FindIndex(x => x.Id == c.Id);
                if (idx >= 0) claims[idx] = c;
                Write(C, claims, _opts);
            }
            finally { _lock.Release(); }
        }

        public void UpdateApproval(Approval a)
        {
            _lock.Wait();
            try
            {
                var approvals = GetApprovals();
                var idx = approvals.FindIndex(x => x.Id == a.Id);
                if (idx >= 0) approvals[idx] = a;
                Write(A, approvals, _opts);
            }
            finally { _lock.Release(); }
        }

        public List<Approval> GetApprovalsForClaim(int claimId) =>
            GetApprovals().Where(x => x.ClaimId == claimId).ToList();

        // Lecturers
        private static string Norm(string s) => new string((s ?? "").Trim().ToLowerInvariant());

        public Lecturer? FindLecturerByName(string fullName)
        {
            var norm = Norm(fullName);
            return GetLecturers().FirstOrDefault(l => Norm(l.FullName) == norm);
        }

        public Lecturer UpsertLecturer(string fullName, string? email = null, string? staffNo = null)
        {
            _lock.Wait();
            try
            {
                var lecturers = GetLecturers();
                var existing = lecturers.FirstOrDefault(l => Norm(l.FullName) == Norm(fullName));
                if (existing != null) return existing;

                var parts = (fullName ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                var first = parts.Length > 0 ? parts[0] : fullName;
                var last  = parts.Length > 1 ? parts[1] : "";

                var nextId = (lecturers.LastOrDefault()?.Id ?? 0) + 1;
                var newLecturer = new Lecturer
                {
                    Id = nextId,
                    FirstName = first,
                    LastName = last,
                    Email = email ?? "",
                    StaffNo = staffNo ?? $"L{nextId:0000}",
                    Department = ""
                };
                lecturers.Add(newLecturer);
                Write(L, lecturers, _opts);
                return newLecturer;
            }
            finally { _lock.Release(); }
        }
    }
}
