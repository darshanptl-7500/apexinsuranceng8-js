using System;
using Apex.Common.DTOs;

namespace Apex.Business.DTOs
{
    public class CustomerDto : BaseDto
    {
        public string CustomerNumber { get; set; }
        public string CompanyName { get; set; }
        public string ContactName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string City { get; set; }
        public string State { get; set; }
    }
}
