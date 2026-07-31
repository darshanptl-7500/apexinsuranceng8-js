using System.Web.Http;
using Apex.Business.Services;
using Apex.Infrastructure.Auth;
using Apex.Infrastructure.Caching;
using Apex.Repositories;
using Unity;
using Unity.Lifetime;
using Unity.WebApi;

namespace Apex.Api.App_Start
{
    public static class UnityConfig
    {
        private static IUnityContainer _container;

        public static void RegisterComponents()
        {
            _container = new UnityContainer();
            _container.AddExtension(new Diagnostic());

            // Uses connectionStrings name=ApexDb from Web.config (Azure SQL / LocalDB).
            _container.RegisterFactory<ApexDbContext>(_ => new ApexDbContext());
            _container.RegisterType<ICustomerRepository, CustomerRepository>();
            _container.RegisterType<IPolicyRepository, PolicyRepository>();
            _container.RegisterType<IClaimRepository, ClaimRepository>();

            _container.RegisterType<ICustomerService, CustomerService>();
            _container.RegisterType<IBrokerService, BrokerService>();
            _container.RegisterType<IPolicyService, PolicyService>();
            _container.RegisterType<IClaimService, ClaimService>();
            _container.RegisterType<IAuthService, AuthService>();
            _container.RegisterType<ISubmissionService, SubmissionService>();
            _container.RegisterType<IQuoteService, QuoteService>();
            _container.RegisterType<IBillingService, BillingService>();

            _container.RegisterType<IJwtTokenService, JwtTokenService>();
            _container.RegisterType<ICacheService, MemoryCacheService>();

            GlobalConfiguration.Configuration.DependencyResolver = new UnityDependencyResolver(_container);
        }
    }
}
