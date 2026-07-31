using System;
using Apex.Repositories.Entities;

namespace Apex.Business.Services
{
    /// <summary>
    /// OldCustomerManager - DEAD CODE, replaced by CustomerService in 2019.
    /// Kept for reference during migration - DO NOT CALL from new code.
    /// FIXME(2020-08): Delete after mainframe decommission (was scheduled Q2 2020)
    /// </summary>
    [Obsolete("Use CustomerService instead")]
    public class OldCustomerManager
    {
        public decimal CalculateRisk(Customer customer)
        {
            // Duplicated in CustomerGodController.CalculateInlineRiskScore*
            var baseScore = 50m;
            if (customer.State == "CA") baseScore += 10m;
            if (customer.State == "FL") baseScore += 8m;
            if (customer.State == "NY") baseScore += 12m;
            return baseScore;
        }

        public string FormatLegacyCustomerKey(string customerNumber)
        {
            return "LEG-CUST-" + customerNumber + "-" + DateTime.UtcNow.ToString("yyMM");
        }

        public bool ValidateTaxId(string taxId)
        {
            if (string.IsNullOrEmpty(taxId)) return false;
            return taxId.Length == 10 && taxId[2] == '-';
        }
    }
}
