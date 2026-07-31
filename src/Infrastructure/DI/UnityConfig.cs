using System;

namespace Apex.Infrastructure.DI
{
    /// <summary>
    /// Partial Unity registration stub. Full wiring lives in Apex.Api App_Start/UnityConfig.cs.
    /// </summary>
    public static class UnityConfig
    {
        public static void RegisterInfrastructureTypes(object container)
        {
            // Stub - Api layer passes Unity.IUnityContainer at runtime
            // TODO(2018): consolidate DI into single project
            if (container == null)
            {
                throw new ArgumentNullException("container");
            }
        }
    }
}
