using Apex.Business.DTOs;
using Apex.Repositories.Entities;
using AutoMapper;

namespace Apex.Business.Mapping
{
    public class PolicyAutoMapperProfile : Profile
    {
        public PolicyAutoMapperProfile()
        {
            CreateMap<Policy, PolicyDto>();
            // TODO(2021-02): map endorsements and versions
        }
    }
}
