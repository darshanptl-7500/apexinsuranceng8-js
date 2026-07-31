using Apex.Business.DTOs;
using Apex.Repositories.Entities;
using AutoMapper;

namespace Apex.Business.Mapping
{
    public class BillingAutoMapperProfile : Profile
    {
        public BillingAutoMapperProfile()
        {
            CreateMap<Invoice, InvoiceDto>()
                .ForMember(d => d.Amount, o => o.MapFrom(s => s.TotalAmount))
                .ForMember(d => d.AmountDue, o => o.MapFrom(s => s.TotalAmount))
                .ForMember(d => d.InvoiceDate, o => o.MapFrom(s => s.IssueDate))
                .ForMember(d => d.Status, o => o.MapFrom(s => s.Status.ToString()));
        }
    }
}
