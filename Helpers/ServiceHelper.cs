using System;

namespace zbeubarium_app.Helpers
{
    public static class ServiceHelper
    {
        public static IServiceProvider Services { get; private set; } = default!;

        public static void Init(IServiceProvider services)
            => Services = services;

        // Utilisée dans tout le projet
        public static T GetService<T>() where T : notnull
            => (T)Services.GetService(typeof(T))!;
    }
}