using System.Collections.Generic;
using Apex.Business.DTOs;
using Apex.Repositories.Entities;
using AutoMapper;

namespace Apex.Business.Mapping
{
    public class ApexAutoMapperProfile : Profile
    {
        public ApexAutoMapperProfile()
        {
            CreateMap<Customer, CustomerDto>();
            CreateMap<Policy, PolicyDto>();
            CreateMap<Claim, ClaimDto>();
            CreateMap<Broker, BrokerDto>();

            // TODO(2020): reverse maps for write operations
        }
    }

    public static class MapperConfig
    {
        private static IMapper _mapper;

        public static IMapper GetMapper()
        {
            if (_mapper == null)
            {
                var config = new MapperConfiguration(cfg =>
                {
                    cfg.AddProfile<ApexAutoMapperProfile>();
                    cfg.AddProfile<BrokerAutoMapperProfile>();
                    cfg.AddProfile<PolicyAutoMapperProfile>();
                    cfg.AddProfile<BillingAutoMapperProfile>();
                    cfg.AddProfile<ClaimAutoMapperProfile>();
                });
                _mapper = config.CreateMapper();
            }

            return _mapper;
        }
    }
}
