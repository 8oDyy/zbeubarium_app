using System;

namespace zbeubarium_app.Helpers
{
    public static class ServiceHelper
    {
        public static IServiceProvider Services { get; private set; } = default!;

        public static void Init(IServiceProvider services) => Services = services;

        public static T GetRequiredService<T>() where T : notnull
            => (T)Services.GetService(typeof(T))!;
    }
}