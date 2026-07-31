using System;
using Apex.Common.DTOs;

namespace Apex.Business.DTOs
{
    public class BrokerDto : BaseDto
    {
        public string BrokerCode { get; set; }
        public string Name { get; set; }
        public string LicenseNumber { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public decimal CommissionRate { get; set; }
    }

    public class CommissionCalculationRequestDto
    {
        public decimal Premium { get; set; }
        public string TransactionType { get; set; }
        public string ProductCode { get; set; }
        public int YearsWithBroker { get; set; }
    }

    public class CommissionStatementDto
    {
        public Guid BrokerId { get; set; }
        public decimal GrossPremium { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal Rate { get; set; }
        public string ProductCode { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
    }

    public class CustomerExportDto
    {
        public string FileName { get; set; }
        public byte[] Content { get; set; }
        public string ContentType { get; set; }
    }

    public class CustomerReferenceDataDto
    {
        public object Brokers { get; set; }
        public object Naics { get; set; }
        public object States { get; set; }
    }
}
