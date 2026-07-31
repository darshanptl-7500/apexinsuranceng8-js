using Apex.Business.DTOs;
using Apex.Repositories.Entities;
using AutoMapper;

namespace Apex.Business.Mapping
{
    public class BrokerAutoMapperProfile : Profile
    {
        public BrokerAutoMapperProfile()
        {
            CreateMap<Broker, BrokerDto>();
            CreateMap<BrokerDto, Broker>()
                .ForMember(d => d.Id, o => o.Ignore());
        }
    }
}
