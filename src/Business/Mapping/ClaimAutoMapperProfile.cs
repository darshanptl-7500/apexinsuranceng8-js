using Apex.Business.DTOs;
using Apex.Repositories.Entities;
using AutoMapper;

namespace Apex.Business.Mapping
{
    public class ClaimAutoMapperProfile : Profile
    {
        public ClaimAutoMapperProfile()
        {
            CreateMap<Claim, ClaimDto>();
        }
    }
}
