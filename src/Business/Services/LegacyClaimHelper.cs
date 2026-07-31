using System;
using Apex.Repositories.Entities;

namespace Apex.Business.Services
{
    /// <summary>
    /// LegacyClaimHelper - DEAD CODE from VB6 claims module port.
    /// Replaced by ClaimService but still referenced in 3 stored procedures.
    /// TODO(2019-12): Remove when usp_claim refactor completes
    /// </summary>
    [Obsolete("Use ClaimService instead")]
    public class LegacyClaimHelper
    {
        private const decimal ReserveThreshold = 25000m;
        private const int MaxDiaryDays = 30;

        public decimal CalculateInitialReserve(Claim claim)
        {
            if (claim == null) return 0;
            var reserve = claim.ReserveAmount;
            if (reserve <= 0) reserve = 10000m; // magic default from 2008
            if (reserve > ReserveThreshold)
            {
                reserve = reserve * 1.1m; // SIU review trigger
            }
            return Math.Round(reserve, 2);
        }

        public string GenerateClaimNumber()
        {
            return "CLM-LEG-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        }

        public bool RequiresSupervisorApproval(decimal paymentAmount)
        {
            return paymentAmount > 50000m;
        }

        public int GetDiaryDueDays(string claimType)
        {
            if (claimType == "LITIGATION") return 7;
            if (claimType == "MEDICAL") return 14;
            return MaxDiaryDays;
        }
    }
}
